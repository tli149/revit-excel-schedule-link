using System;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using ExcelScheduleLink.Revit2024.Link;
using ExcelScheduleLink.Revit2024.UI;

namespace ExcelScheduleLink.Revit2024.Commands
{
    /// <summary>
    /// Opens the Column Widths dialog for the linked schedule. The command owns
    /// every Revit side effect and re-verifies at the apply boundary; the dialog
    /// never touches Revit.
    /// </summary>
    [Transaction(TransactionMode.Manual)]
    public class LayoutDialogCommand : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            return FatalRegenerationBoundary.RunCommand(ref message,
                delegate { return Run(commandData); });
        }

        private static Result Run(ExternalCommandData commandData)
        {
            UIApplication uiapp = commandData.Application;
            UIDocument uidoc = uiapp.ActiveUIDocument;
            if (uidoc == null)
            {
                ProductDialog.Show(UserMessages.DialogTitle, UserMessages.NoActiveDocument);
                return Result.Cancelled;
            }
            Document doc = uidoc.Document;

            LayoutTarget target = LayoutService.ResolveTarget(uidoc);
            if (target.Kind != LayoutTargetKind.Resolved)
            {
                ProductDialog.Show(UserMessages.DialogTitle, target.Message);
                return Result.Cancelled;
            }

            ViewSchedule schedule = target.Schedule;
            ElementId scheduleId = schedule.Id; // re-fetched after the dialog closes
            string scheduleName = schedule.Name;

            double[] currentFeet;
            if (!LayoutService.TryGetCurrentWidths(schedule, out currentFeet))
            {
                ProductDialog.Show(
                    UserMessages.DialogTitle, UserMessages.LayoutDimensionsReadFailed);
                return Result.Cancelled;
            }
            if (currentFeet.Length == 0)
            {
                ProductDialog.Show(UserMessages.DialogTitle, UserMessages.LayoutNoColumns);
                return Result.Cancelled;
            }

            ColumnWidthMode currentMode = LayoutService.GetColumnWidthMode(schedule);
            RowHeightMode currentRowMode = LayoutService.GetRowHeightMode(schedule);
            LengthUnitChoice unit = LayoutService.ResolveLengthUnit(doc);
            int columnCount = currentFeet.Length;
            string[] columnHeadings = LayoutService.ReadColumnHeadings(
                doc, schedule, columnCount);

            // The modal dialog invokes this callback for every Apply action while
            // still inside the command's Revit API context. FatalRegenerationBoundary.RunCommand
            // keeps an Apply that has already committed.
            Func<double[], ColumnWidthMode, RowHeightMode, LayoutSourceSnapshot, LayoutApplyResult> applyNow =
                delegate (double[] feet, ColumnWidthMode policy, RowHeightMode rowPolicy,
                    LayoutSourceSnapshot sourceSnapshot)
                {
                    return FatalRegenerationBoundary.Guard<LayoutApplyResult>(
                        delegate
                        {
                            ViewSchedule live = doc.GetElement(scheduleId) as ViewSchedule;
                            string issue = ReVerify(doc, live, feet);
                            if (issue != null)
                            {
                                return LayoutApplyResult.Failed(issue, null);
                            }
                            if (!LayoutMutationAuthorization.Authorize(doc, live, sourceSnapshot))
                            {
                                // LayoutDialog treats null as a declined confirmation: nothing changed
                                // and nothing is shown, so the dialog stays open for another Apply.
                                return null;
                            }
                            LayoutApplyResult inDialog = LayoutService.Apply(
                                doc, live, feet, policy, rowPolicy, null, true,
                                columnHeadings: columnHeadings);
                            return inDialog;
                        },
                        LayoutApplyResult.RegenerationFailed);
                };

            // ShowDialog() without an explicit Revit owner, and no thread DPI
            // switching anywhere: verified on a 4K machine that this is what keeps
            // the text crisp. Making the thread Per-Monitor-aware and parenting the
            // dialog to Revit's System-aware main window produced a bitmap-scaled
            // (blurry) dialog instead.
            LayoutDialogOutcome outcome;
            using (LayoutDialog dialog = new LayoutDialog(
                scheduleName,
                currentFeet,
                currentMode,
                currentRowMode,
                unit,
                columnHeadings,
                delegate (double[] feet)
                {
                    return FatalRegenerationBoundary.Guard<FitContentResult>(
                        delegate
                        {
                            return LayoutService.ComputeFitContent(doc,
                                doc.GetElement(scheduleId) as ViewSchedule, feet);
                        },
                        FitContentResult.RegenerationFailed);
                },
                delegate
                {
                    return FatalRegenerationBoundary.Guard<ExcelWidthResult>(
                        delegate { return ExcelWidthReader.ReadColumnWidths(doc, schedule, columnCount); },
                        ExcelWidthResult.RegenerationFailed);
                },
                applyNow))
            {
                dialog.ShowDialog();
                outcome = dialog.Outcome;
            }

            // After a regeneration failure, the document is no longer legal to read and the command must return too.
            if (outcome == null || outcome.Action == LayoutDialogAction.Cancelled)
            {
                return Result.Cancelled;
            }

            bool wantsApply = outcome.Action == LayoutDialogAction.ApplyAndClose
                              || outcome.Action == LayoutDialogAction.ApplyAndOpenSchedule;
            bool wantsOpenView = outcome.Action == LayoutDialogAction.ApplyAndOpenSchedule
                                 || outcome.Action == LayoutDialogAction.DiscardAndOpenSchedule;

            if (wantsApply)
            {
                ProductDialog.Show(UserMessages.DialogTitle, outcome.AppliedMessage);
            }

            if (wantsOpenView)
            {
                // Re-fetch by id: the dialog was modal, but never assume the model stood still.
                ViewSchedule fresh = doc.GetElement(scheduleId) as ViewSchedule;
                if (fresh != null && fresh.IsValidObject
                    && ScheduleActivationGuard.CheckAndOfferRepair(uidoc, fresh))
                {
                    try { uidoc.ActiveView = fresh; }
                    catch (Exception ex) when (!ModelMutation.IsFatalRegeneration(ex)) { /* best effort */ }
                }
            }

            return Result.Succeeded;
        }

        /// <summary>
        /// Apply-boundary re-verification: valid schedule, same document, still an
        /// Excel link, and a header column count that still matches the candidates.
        /// Returns null when everything is fine, otherwise the message to show.
        /// </summary>
        private static string ReVerify(Document doc, ViewSchedule schedule, double[] candidateFeet)
        {
            if (schedule == null || !schedule.IsValidObject)
            {
                return UserMessages.LayoutInvalidTarget;
            }
            try
            {
                if (schedule.Document == null || !schedule.Document.Equals(doc))
                {
                    return UserMessages.LayoutInvalidTarget;
                }
            }
            catch (Exception ex) when (!ModelMutation.IsFatalRegeneration(ex))
            {
                return UserMessages.LayoutInvalidTarget;
            }
            ExcelLinkStorage storage = ExcelLinkSchema.LoadAny(schedule);
            if (storage == null || storage.Info == null)
            {
                return UserMessages.LayoutNotLinked;
            }
            if (candidateFeet == null)
            {
                return UserMessages.LayoutNoCandidates;
            }

            int headerColumns;
            try
            {
                headerColumns = schedule.GetTableData().GetSectionData(SectionType.Header).NumberOfColumns;
            }
            catch (Exception ex) when (!ModelMutation.IsFatalRegeneration(ex))
            {
                return UserMessages.LayoutInvalidTarget;
            }
            if (headerColumns <= 0)
            {
                return UserMessages.LayoutNoColumns;
            }
            if (headerColumns != candidateFeet.Length)
            {
                return UserMessages.LayoutColumnCountMismatch(candidateFeet.Length, headerColumns);
            }
            return null;
        }
    }
}
