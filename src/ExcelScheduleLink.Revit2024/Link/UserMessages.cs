using System;
using System.Collections.Generic;
using System.Globalization;
using ExcelScheduleLink.Layout;

namespace ExcelScheduleLink.Revit2024.Link
{
    /// <summary>
    /// Centralized user-facing strings for the production add-in UI
    /// (English-only by requirement). Data values such as file paths and
    /// worksheet names are interpolated verbatim and keep full Unicode.
    /// </summary>
    internal static class UserMessages
    {
        public const string DialogTitle = "Excel Schedule Link";

        public const string NoActiveDocument =
            "No document is open. Open a Revit project and run the command again.";

        public const string FileDialogTitle = "Select an Excel workbook";
        public const string FileDialogFilter = "Excel Workbook (*.xlsx)|*.xlsx";

        // ---- Stored workbook path policy ----
        public static string NetworkPathApprovalInstruction(string server)
        {
            return "Allow access to \\\\" + (server ?? string.Empty) + "?";
        }

        public static string NetworkPathApprovalContent(string fullPath)
        {
            return "This model links to a workbook on this server:\n"
                + (fullPath ?? string.Empty) + "\n\n"
                + "Allow access only if you trust this server. Contacting an unknown server can send it "
                + "information about your Windows sign-in.\n\n"
                + "If you cancel, the workbook will not be opened.";
        }

        public const string NetworkPathApprovalAllow = "Allow access";
        public const string NetworkPathApprovalAllowHint =
            "Continues, and does not ask about this server again on this computer.";

        public static string NetworkAccessCancelled(string fullPath)
        {
            return "The workbook was not opened, because access to its server was not allowed.\n"
                + (fullPath ?? string.Empty) + "\n\n" + NothingChanged;
        }

        public static string NetworkAccessNotApproved(string server, string fullPath)
        {
            return "The workbook was not opened, because access to "
                + @"\\" + (server ?? string.Empty)
                + " has not been allowed. To allow it, try again "
                + "and choose " + NetworkPathApprovalAllow + ".\n"
                + (fullPath ?? string.Empty) + "\n\n" + NothingChanged;
        }

        public static string StoredWorkbookPathRejected(
            string path, ExcelScheduleLink.Contracts.StoredWorkbookPathIssue issue)
        {
            return ExcelScheduleLink.Contracts.StoredWorkbookPathDisplay.Format(path, issue)
                + "\n\n" + NothingChanged;
        }

        // ---- Link dialog ----
        public const string LinkDialogTitle = "Link Excel Worksheet";
        public const string LinkDialogSourceLabel = "Workbook:";
        public const string LinkDialogWorksheetLabel = "Worksheet:";
        public const string LinkDialogRangeLabel = "Cell range (optional):";
        public const string LinkDialogRangeHint =
            "Example: A1:F30. Leave empty to link the whole worksheet.";
        public const string LinkDialogOk = "Link Worksheet";
        public const string LinkDialogCancel = "Cancel";

        public const string NothingChanged = "Nothing was changed.";
        public const string ChangesMayRemain =
            "Some changes may remain in the model. Close the model without saving, then open it again.";

        public static string ReadFailed(string detail)
        {
            return "The Excel workbook could not be read. " + NothingChanged
                + "\n\n" + (detail ?? string.Empty);
        }

        public const string RegenerationFailure =
            "Revit could not finish updating the model (regeneration failure).\n"
            + "Close the model without saving, then open it again before you continue.";

        public const string BodyColumnWidthSyncCause =
            "Revit could not match the schedule's body column to the table width.";

        public const string UnsafeStyleValidationCause =
            "The rebuilt table did not pass the safety check.";

        public const string SnapshotReadOnlyDetail = "The model is read-only.";

        public const string RowFitCalibrationFailed =
            "The calibration transaction did not complete.";

        private static string ChangeOutcome(bool nothingChanged)
        {
            return nothingChanged ? NothingChanged : ChangesMayRemain;
        }

        public static string MutationHeader(
            ModelMutationOperation operation, string failureHeader)
        {
            switch (operation)
            {
                case ModelMutationOperation.Link:
                    return "The linked schedule could not be created.";
                case ModelMutationOperation.Reload:
                    return "The schedule could not be reloaded.";
                case ModelMutationOperation.Repair:
                    return FallbackSnapshotFailedInstruction;
                case ModelMutationOperation.Layout:
                    return string.IsNullOrEmpty(failureHeader)
                        ? "The column widths could not be changed."
                        : failureHeader;
                default:
                    throw new ArgumentOutOfRangeException("operation");
            }
        }

        public static string LayoutColumnWidthFailed(string columnKey)
        {
            return "The width of column " + columnKey + " could not be changed.";
        }

        public const string LayoutSettingsSaveFailed =
            "The reload settings could not be saved.";

        public static string MutationRolledBackFailure(
            ModelMutationOperation operation, string cause,
            bool nothingChanged, string failureHeader)
        {
            return WithDetails(
                MutationHeader(operation, failureHeader) + " "
                    + ChangeOutcome(nothingChanged), cause);
        }

        public static string MutationStartFailure(
            ModelMutationOperation operation, string status,
            string cause, bool nothingChanged)
        {
            string details = string.IsNullOrEmpty(cause)
                ? (string.IsNullOrEmpty(status) ? null : "start status " + status)
                : cause;
            if (!nothingChanged)
            {
                return MutationRolledBackFailure(operation, details, false, null);
            }
            return WithDetails(
                "Revit is not accepting changes to this model right now. Check that the model "
                    + "is not read-only, then try again. " + NothingChanged,
                details);
        }

        public static string MutationCommitNotCompleted(
            ModelMutationOperation operation, string status,
            bool nothingChanged, string failureHeader)
        {
            return WithDetails(
                MutationHeader(operation, failureHeader) + " "
                    + ChangeOutcome(nothingChanged),
                "Revit did not accept the change (status: " + status + ").");
        }

        public static string MutationUnsafeStyles(
            ModelMutationOperation operation, string scheduleName,
            bool rollbackVerified)
        {
            switch (operation)
            {
                case ModelMutationOperation.Link:
                    return "The linked schedule could not be created, because opening it might have "
                        + "closed Revit unexpectedly. "
                        + ChangeOutcome(rollbackVerified) + " Try again. If it keeps happening, "
                        + "report it on the project's GitHub page.";
                case ModelMutationOperation.Reload:
                    return "\"" + (scheduleName ?? string.Empty)
                        + "\" could not be reloaded safely. "
                        + ChangeOutcome(rollbackVerified)
                        + " Opening this schedule may still close Revit "
                        + "unexpectedly. In Link Manager, click Check and repair.";
                case ModelMutationOperation.Repair:
                    return MutationRolledBackFailure(
                        operation, UnsafeStyleValidationCause, rollbackVerified, null);
                case ModelMutationOperation.Layout:
                    return UnsafeStylesLayout(rollbackVerified);
                default:
                    throw new ArgumentOutOfRangeException("operation");
            }
        }

        private static string UnsafeStylesLayout(bool nothingChanged)
        {
            return "The column widths could not be changed, because this schedule may not be safe to open. "
                + ChangeOutcome(nothingChanged)
                + " In Link Manager, click Check and repair, then try again.";
        }

        private static string WithDetails(string text, string cause)
        {
            return string.IsNullOrEmpty(cause)
                ? text : text + "\n\nDetails: " + cause;
        }

        public static string LinkSucceeded(string scheduleName, int rows, int columns)
        {
            return "\"" + scheduleName + "\" was created from Excel (" + rows + " rows x "
                + columns + " columns).";
        }

        public static string AppendRenderNotes(
            string summary,
            int totalRows,
            int totalColumns,
            bool truncated,
            bool viewWidthProblem,
            int rejectedColumns,
            int rejectedRows = 0,
            string scheduleName = null,
            int? rowsMayHideText = 0)
        {
            string result = summary ?? string.Empty;
            if (truncated)
            {
                result += "\n\n" + TruncationNote(totalRows, totalColumns);
            }
            if (viewWidthProblem)
            {
                result += "\n\n" + ViewWidthNote(rejectedColumns);
            }
            string rowNote = RowHeightsNotKept(rejectedRows, scheduleName);
            if (!string.IsNullOrEmpty(rowNote))
            {
                result += string.IsNullOrEmpty(result) ? rowNote : "\n\n" + rowNote;
            }
            string fitNote = RowsMayHideTextNote(rowsMayHideText, scheduleName);
            if (!string.IsNullOrEmpty(fitNote))
            {
                result += string.IsNullOrEmpty(result) ? fitNote : "\n\n" + fitNote;
            }
            return result;
        }

        public const string LayoutDimensionsReadFailed =
            "The current column widths could not be read. " + NothingChanged + " "
            + "Reload the schedule, then try again.";

        public static string RowHeightsNotKept(int rejectedRows, string scheduleName = null)
        {
            if (rejectedRows <= 0) return string.Empty;
            string prefix = string.IsNullOrEmpty(scheduleName)
                ? string.Empty : "\"" + scheduleName + "\": ";
            return prefix + "The saved height could not be used for "
                + rejectedRows + " row(s). Check them on the sheet.";
        }

        public static string RowsMayHideTextNote(int? rowsMayHideText,
            string scheduleName = null)
        {
            if (rowsMayHideText.HasValue && rowsMayHideText.Value <= 0)
                return string.Empty;
            string prefix = string.IsNullOrEmpty(scheduleName)
                ? string.Empty : "\"" + scheduleName + "\": ";
            return prefix + (rowsMayHideText.HasValue
                ? "Text may be hidden in " + rowsMayHideText.Value
                    + " row(s). Check them on the sheet, and make the rows taller if needed."
                : "Row heights could not be adjusted to the text. Check the sheet for hidden text.");
        }

        public static string TruncationNote(int totalRows, int totalColumns)
        {
            return "Only the first part of the Excel data is shown. It has "
                + totalRows + " rows x " + totalColumns + " columns, and the limit is "
                + ExcelScheduleLink.Contracts.StyleIntegrityLimits.MaxRowsPerSchedule + " rows x "
                + ExcelScheduleLink.Contracts.StyleIntegrityLimits.MaxColumnsPerSchedule
                + " columns. To show another part, link a smaller cell range.";
        }

        /// <summary>
        /// Shown when the schedule view could not be widened to the full table
        /// width. Sheet output is not affected, so the note says so explicitly:
        /// a squeezed view otherwise reads as a failed load.
        /// </summary>
        public static string ViewWidthNote(int rejectedColumns)
        {
            string note = "This view may show the table narrower than it really is. "
                + "This does not happen on a sheet. To see the full width here, drag the \"A\" column strip "
                + "below the table wider.";
            if (rejectedColumns > 0)
            {
                note += "\n\n" + rejectedColumns
                    + " column(s) could not be made as wide as requested. Make them narrower "
                    + "in Column Widths.";
            }
            return note;
        }

        // ---- Duplicate link guard ----
        public static string DuplicateLinkInstruction(string scheduleName)
        {
            return "This worksheet is already linked to \"" + scheduleName + "\".";
        }

        public const string DuplicateLinkContent =
            "This model already has a schedule for the same workbook, worksheet and cell range.";

        public const string DuplicateLinkOpenExisting = "Open the existing schedule";
        public const string DuplicateLinkOpenExistingHint =
            "No new schedule is created. To update it from Excel, click Reload Link after it opens.";
        public const string DuplicateLinkCreateAnother = "Create a second linked schedule";
        public const string DuplicateLinkCreateAnotherHint =
            "Reloading one schedule does not update the other.";

        public const string NoSchedulableField =
            "Revit offered no field to build the schedule with.";

        // ---- Reload ----
        public const string ReloadNoTarget =
            "Open an Excel-linked schedule, or select one in the Project Browser, then click "
            + "Reload Link again.";

        public static string ReloadSourceNotFound(ExcelLinkInfo info)
        {
            string rel = string.IsNullOrEmpty(info.RelativePath) ? "(none)" : info.RelativePath;
            return "The linked workbook could not be found. Check that it was not moved or renamed, "
                + "and that its drive is connected.\nSaved location: " + info.AbsolutePath
                + "\nRelative to the model: " + rel + "\n\n" + NothingChanged;
        }

        public const string ReloadSourceIdentityUnavailable =
            "The workbook could not be read completely. Try again.";

        public const string ReloadCancelSentence =
            "If you cancel, this schedule will not be changed.";
        private const string IndividualCellFormattingMayBeLost =
            "Formatting set on individual cells may be lost.";
        private const string ReloadFormattingHint =
            "Column widths and row heights follow the settings in Column Widths. "
            + IndividualCellFormattingMayBeLost;
        private const string ReloadNoRecordSentence =
            "There is no record of which workbook this schedule used before, so check the file.";
        private const string ReloadUpgradeSentence =
            "After the upgrade, older versions of Excel Schedule Link can no longer reload this schedule "
            + "or change its column widths. The table itself stays visible.";
        private const string ReloadWidthRiskSentence =
            "Reloading also replaces the column widths, because this link is set to "
            + "\"" + LayoutPolicyRecalculate + "\".";
        private const string ReloadKeepWidthsSentence =
            "To keep the current widths, cancel and open Column Widths. Choose "
            + "\"" + LayoutPolicyKeep + "\", click " + LayoutApply + ", then reload.";
        private const string ReloadCheckFileSentence =
            "If you are not sure, cancel and check the file first.";
        private const string ReloadCreatorLocationSentence =
            "This location may lead to a different file on your computer. "
            + ReloadCheckFileSentence;
        private const string UnsafeScheduleHint =
            "It may still close Revit if you open it.";
        private const string ReloadFromThisWorkbook = "Reload from this workbook";
        private const string LayoutSourceInstruction =
            "Use the column widths from this workbook?";

        private static void AppendParagraph(ref string text, string paragraph)
        {
            if (string.IsNullOrEmpty(paragraph)) return;
            text = string.IsNullOrEmpty(text) ? paragraph : text + "\n\n" + paragraph;
        }

        private static string CreatorSentence(string creator)
        {
            return string.IsNullOrWhiteSpace(creator)
                ? "Another user may have created this link."
                : "\"" + creator + "\" created this link.";
        }

        public const string ReloadChangedInstruction =
            "The workbook has changed. Reload the schedule?";
        public static string ReloadChangedContent(string resolvedPath, string scheduleName)
        {
            string text = string.Empty;
            AppendParagraph(ref text, resolvedPath ?? string.Empty);
            AppendParagraph(ref text,
                "Reloading replaces the table in \"" + (scheduleName ?? string.Empty)
                + "\" with the workbook's current contents. If this is not the workbook you expect, cancel.");
            AppendParagraph(ref text, ReloadCancelSentence);
            return text;
        }
        public const string ReloadContinue = "Reload the schedule";
        public const string ReloadContinueHint = ReloadFormattingHint;

        public const string ReloadStrongInstruction =
            "This may be a different workbook. Reload the schedule?";
        public static string ReloadStrongContent(
            string resolvedPath, string scheduleName, string creator,
            bool widthWarning, bool knownUnsafeBeforeReload)
        {
            string text = string.Empty;
            AppendParagraph(ref text, resolvedPath ?? string.Empty);
            AppendParagraph(ref text, CreatorSentence(creator)
                + " The workbook is not the same as when it was last loaded. Someone may have edited it, "
                + "or this location may lead to a different file on your computer.");
            AppendParagraph(ref text,
                "Reloading replaces the table in \"" + (scheduleName ?? string.Empty)
                + "\" with this workbook's contents. " + ReloadCheckFileSentence);
            if (widthWarning)
            {
                AppendParagraph(ref text, ReloadWidthRiskSentence);
                if (!knownUnsafeBeforeReload)
                {
                    AppendParagraph(ref text, ReloadKeepWidthsSentence);
                }
            }
            AppendParagraph(ref text, ReloadCancelSentence);
            return text;
        }
        public const string ReloadStrongContinue = ReloadFromThisWorkbook;
        public const string ReloadStrongContinueHint = ReloadFormattingHint;

        public const string ReloadUnknownInstruction =
            "Is this the right workbook for this schedule?";
        public static string ReloadUnknownContent(
            string resolvedPath, string scheduleName, string creator, bool isLegacy,
            bool strong, bool widthWarning, bool knownUnsafeBeforeReload)
        {
            string text = string.Empty;
            AppendParagraph(ref text, resolvedPath ?? string.Empty);
            AppendParagraph(ref text, "This link was made with an older version of Excel Schedule Link. "
                + ReloadNoRecordSentence);
            AppendParagraph(ref text,
                "Reloading replaces the table in \"" + (scheduleName ?? string.Empty)
                + "\" with this workbook's contents. After that, a confirmation will appear if the workbook changes.");
            if (isLegacy)
            {
                AppendParagraph(ref text, "Reloading also upgrades the link. " + ReloadUpgradeSentence);
            }
            if (strong)
            {
                AppendParagraph(ref text,
                    CreatorSentence(creator) + " " + ReloadCreatorLocationSentence);
            }
            if (widthWarning)
            {
                AppendParagraph(ref text, ReloadWidthRiskSentence);
                if (!knownUnsafeBeforeReload)
                {
                    AppendParagraph(ref text, ReloadKeepWidthsSentence);
                }
            }
            AppendParagraph(ref text, ReloadCancelSentence);
            return text;
        }
        public const string ReloadUnknownContinue = ReloadFromThisWorkbook;
        public const string ReloadUnknownContinueHint = ReloadFormattingHint;

        public const string ReloadWidthWarningInstruction =
            "Reload and replace the column widths?";
        public static string ReloadWidthWarningContent(
            string creator, string scheduleName, bool knownUnsafeBeforeReload)
        {
            string text = string.Empty;
            AppendParagraph(ref text, CreatorSentence(creator) + " It is set to \""
                + LayoutPolicyRecalculate + "\", so reloading replaces the column widths in \""
                + (scheduleName ?? string.Empty)
                + "\", including any that another user set by hand.");
            if (!knownUnsafeBeforeReload)
            {
                AppendParagraph(ref text, ReloadKeepWidthsSentence);
            }
            AppendParagraph(ref text, ReloadCancelSentence);
            return text;
        }
        public const string ReloadWidthWarningContinue = "Reload and replace the widths";
        public const string ReloadWidthWarningContinueHint =
            "Column widths are calculated again from Excel.";

        public static string ReloadSucceeded(ReloadOutcome outcome)
        {
            string decision;
            if (outcome.Identity == ExcelScheduleLink.Contracts.SourceIdentityState.Match)
            {
                decision = "The workbook has not changed since it was last loaded.";
            }
            else if (outcome.Identity == ExcelScheduleLink.Contracts.SourceIdentityState.Differs)
            {
                decision = "The table was updated from the changed workbook.";
            }
            else
            {
                decision = "From now on, a confirmation will appear before reloading if the workbook has changed.";
            }
            string text = "\"" + outcome.ScheduleName + "\" was reloaded (" + outcome.Rows + " rows x "
                + outcome.Columns + " columns).\n" + decision;
            if (outcome.UnsafeStylesRepaired)
            {
                text += "\n" + UnsafeCellStylesRepaired;
            }
            string columnCountNote = ReloadColumnCountNote(outcome);
            if (!string.IsNullOrEmpty(columnCountNote))
            {
                text += "\n" + columnCountNote;
            }
            return text;
        }

        public static string ReloadColumnCountNote(ReloadOutcome outcome)
        {
            if (outcome == null || !outcome.ColumnCountChanged) return string.Empty;
            return "\"" + outcome.ScheduleName + "\" now has " + outcome.Columns
                + " columns instead of " + outcome.PreviousColumns.Value
                + ". Check the column widths. If needed, use " + LayoutFitContent
                + " or " + LayoutRestoreExcel + ".";
        }

        public static string ReloadOutcomeMessage(ReloadOutcome outcome)
        {
            if (outcome == null || outcome.Kind == ReloadResultKind.Cancelled)
            {
                return string.Empty;
            }
            if (outcome.IsSuccess)
            {
                return AppendRenderNotes(
                    ReloadSucceeded(outcome),
                    outcome.SourceRows, outcome.SourceColumns,
                    outcome.Truncated, outcome.ViewWidthProblem,
                    outcome.ColumnWidthsRejected,
                    outcome.RowHeightsRejected, outcome.ScheduleName,
                    rowsMayHideText: outcome.RowsMayHideText);
            }
            return outcome.Detail ?? string.Empty;
        }

        public const string UnsafeCellStylesRepaired = "The schedule was repaired and is now safe to open.";

        // ---- Schedule style integrity lifecycle / activation ----
        public const string AutomaticUnsafeStylesInstruction =
            "Some Excel-linked schedules may close Revit if you open them.";
        public static string AutomaticUnsafeStylesContent(
            System.Collections.Generic.IEnumerable<string> names)
        {
            return AutomaticUnsafeStylesContent(names, false);
        }
        public static string AutomaticUnsafeStylesContent(
            System.Collections.Generic.IEnumerable<string> names,
            bool offersReviewRepairs)
        {
            string text = "Do not open these schedules until they are repaired:\n"
                + string.Join("\n", names ?? new string[0]);
            return offersReviewRepairs
                ? text + "\nTo repair them one at a time, choose "
                    + AutomaticReviewRepairsNow + "."
                : text + "\nTo repair them, open Link Manager and click Check and repair.";
        }
        public const string AutomaticReviewRepairsNow = "Review repairs now";
        public const string RepairReviewHint = "A confirmation will appear before each repair.";
        public const string AutomaticNotNow = "Not now";
        public const string AutomaticNotNowHint =
            "Nothing will be changed. To repair them later, open Link Manager and click Check and repair.";
        public const string AutomaticRepairFlowFailedInstruction =
            "The repair did not finish.";
        public static string AutomaticRepairFlowFailed(System.Exception exception)
        {
            string detail = exception == null
                ? "The repair flow stopped without a diagnostic."
                : exception.GetType().Name + ": " + exception.Message;
            return WithDetails(
                AutomaticRepairFlowFailedInstruction + "\n\n"
                    + "Some schedules may still close Revit if you open them. In Link Manager, "
                    + "click Check and repair.",
                detail);
        }
        public const string AutomaticUnverifiedInstruction =
            "Some Excel-linked schedules could not be checked.";
        public const string AutomaticUnverifiedContent =
            "In Link Manager, click Check and repair before you open any schedule marked \"Not checked\".";
        public const string AutomaticReadOnlyMessage =
            "This model is read-only, so its Excel-linked schedules cannot be checked or repaired. "
            + "Opening one may close Revit unexpectedly. Save an editable copy, then in Link Manager "
            + "click Check and repair.";

        public static string ActivationUnsafe(string scheduleName)
        {
            return "\"" + (scheduleName ?? string.Empty)
                + "\" was not opened, because it may close Revit unexpectedly.\n"
                + "To repair it, reload it from its workbook.";
        }
        public static string ActivationUnverified(string scheduleName)
        {
            return "\"" + (scheduleName ?? string.Empty)
                + "\" was not opened, because it could not be checked and may close Revit unexpectedly.\n"
                + "In Link Manager, click Check and repair first. If the model is read-only, save an editable copy before that.";
        }
        public const string ActivationReloadFromWorkbook = "Reload from workbook";
        public const string ActivationReloadFromWorkbookHint =
            "Replaces the table with the workbook's current contents. If the repair works, the schedule opens.";

        public const string FallbackInstruction =
            "The workbook was not read. Repair the schedule without it?";
        public const string FallbackContent =
            "The table can be rebuilt from the text and layout it has in Revit now. "
            + "It will not be updated from Excel. " + IndividualCellFormattingMayBeLost + "\n\n"
            + "The schedule keeps its name, its places on sheets and its link to Excel. "
            + "If you can make the workbook available, cancel and reload instead.\n\n"
            + ReloadCancelSentence + " " + UnsafeScheduleHint;
        public const string FallbackRebuild = "Rebuild from current table";
        public const string FallbackRebuildHint = "The schedule can still be reloaded from Excel later.";
        public const string DetachedRepairSentence = "This repair changes the detached copy only.";
        public const string ReadOnlyFileRepairMessage =
            "This model was opened from a read-only file, so it cannot be repaired. "
            + "Save an editable copy and repair that one. " + NothingChanged;
        public static string RepairOwnershipMessage(
            string scheduleName, string owner)
        {
            string currentOwner = HasReliableOwner(owner) ? owner.Trim() : "another user";
            return "\"" + (scheduleName ?? string.Empty)
                + "\" cannot be changed because " + currentOwner + " is using it. "
                + "Ask them to synchronize with central and relinquish it. Then use Reload Latest "
                + "and try again. " + NothingChanged;
        }

        private static bool HasReliableOwner(string owner)
        {
            if (string.IsNullOrWhiteSpace(owner))
            {
                return false;
            }
            string value = owner.Trim();
            return !string.Equals(value, "unknown", System.StringComparison.OrdinalIgnoreCase)
                && !string.Equals(value, "unavailable", System.StringComparison.OrdinalIgnoreCase)
                && !string.Equals(value, "n/a", System.StringComparison.OrdinalIgnoreCase)
                && !string.Equals(value, "<unknown>", System.StringComparison.OrdinalIgnoreCase);
        }
        public const string FallbackSnapshotFailedInstruction =
            "The schedule could not be rebuilt from its current table.";
        public static string FallbackSnapshotFailureContent(
            bool nothingChanged, string cause)
        {
            string text = nothingChanged
                ? "Some of its text or layout could not be read. " + NothingChanged
                    + " Do not open this schedule. It may close Revit unexpectedly."
                : ChangesMayRemain
                    + " Do not open this schedule. It may close Revit unexpectedly.";
            return WithDetails(text, cause);
        }
        public const string PostChangeStyleCheckNotHealthy =
            "The change was applied, but this schedule may close Revit unexpectedly if you open it. "
            + "In Link Manager, click Check and repair.";

        public static string RepairDeclined(string scheduleName)
        {
            return "Skipped: " + (scheduleName ?? string.Empty);
        }

        public static string RepairFailed(string scheduleName)
        {
            return "Repair failed: " + (scheduleName ?? string.Empty);
        }

        public static string RepairFailedPostRepairScan(string scheduleName)
        {
            return RepairFailed(scheduleName)
                + " (it may still close Revit if you open it)";
        }

        public static string RepairNotChecked(string scheduleName)
        {
            return "Not checked: " + (scheduleName ?? string.Empty);
        }

        public static string RepairUnsafe(string scheduleName)
        {
            return "Unsafe: " + (scheduleName ?? string.Empty);
        }

        public const string ManagerIntegrityColumn = "Safety";
        public const string ManagerCheckAndRepair = "Check and repair...";
        public const string ManagerCheckAndRepairTooltip =
            "Check whether linked schedules are safe to open. A confirmation appears before each repair.";
        public const string ManagerReloadSelectedRepairTooltip =
            "This schedule may close Revit if you open it. Reload it from its workbook to repair it.";

        public static string BulkRepairInstruction(int affectedCount)
        {
            return affectedCount + " schedule(s) may close Revit if you open them. Repair them?";
        }
        public static string BulkRepairContent()
        {
            return "Repairing replaces each table with its workbook's current contents. "
                + "The schedules keep their names and their places on sheets.";
        }
        public const string BulkRepairClose = "Close without repairing";
        public const string ReviewRepairsOneAtATime = "Review repairs one at a time";
        public const string BulkRepairCloseHint =
            "Nothing will be changed. Do not open these schedules until they are repaired.";
        public static string ReviewRepairInstruction(string scheduleName)
        {
            return "Repair \"" + (scheduleName ?? string.Empty) + "\"?";
        }
        public static string ReviewRepairContent(bool detached)
        {
            string content = "Repairing replaces the table with the workbook's current contents. "
                + "The schedule keeps its name and its places on sheets. "
                + "More confirmations may appear before it is changed.\n\n"
                + "If you skip or cancel, this schedule will not be changed, and the review will continue.";
            return detached
                ? content + "\n\n" + DetachedRepairSentence
                : content;
        }
        public const string ReviewRepairReload = "Reload from workbook";
        public const string ReviewRepairReloadHint =
            "If the workbook cannot be read, a repair without it will be offered.";
        public const string ReviewRepairSkip = "Skip this schedule";
        public const string ReviewRepairSkipHint = UnsafeScheduleHint;

        private static string FormatScheduleListEntry(string prefix, string message)
        {
            prefix = prefix ?? string.Empty;
            string[] sourceLines = (message ?? string.Empty).Split(
                new[] { '\r', '\n' }, System.StringSplitOptions.RemoveEmptyEntries);
            List<string> lines = new List<string>();
            foreach (string sourceLine in sourceLines)
            {
                if (!string.IsNullOrWhiteSpace(sourceLine))
                {
                    lines.Add(sourceLine);
                }
            }
            if (lines.Count == 0)
            {
                return string.Empty;
            }

            string continuationIndent = string.IsNullOrEmpty(prefix)
                ? "  " : new string(' ', prefix.Length);
            lines[0] = prefix + lines[0];
            for (int i = 1; i < lines.Count; i++)
            {
                lines[i] = continuationIndent + lines[i];
            }
            return string.Join("\n", lines.ToArray());
        }

        public static string CheckAndRepairSummary(
            ExcelScheduleLink.Contracts.StyleIntegrityBulkSummary summary,
            System.Collections.Generic.IEnumerable<string> details)
        {
            string text = summary == null
                ? string.Empty
                : summary.HasRepairCounters
                    ? summary.Format()
                    : "Check finished.\n\n" + summary.FormatStateLines();
            if (details != null)
            {
                foreach (string detail in details)
                {
                    string entry = FormatScheduleListEntry(string.Empty, detail);
                    if (!string.IsNullOrEmpty(entry))
                    {
                        text += "\n" + entry;
                    }
                }
            }
            return text;
        }

        public static string CheckAndRepairScanSummary(
            ExcelScheduleLink.Contracts.StyleIntegrityBulkSummary summary)
        {
            return summary == null ? string.Empty : summary.FormatStateLines();
        }

        public const string LegacyMigrationInstruction =
            "Upgrade this link to continue?";
        public static string LegacyMigrationContent(string scheduleName)
        {
            return "The link on \"" + (scheduleName ?? string.Empty)
                + "\" was made with an older version of Excel Schedule Link.\n\n"
                + ReloadUpgradeSentence + "\n\n" + ReloadCancelSentence;
        }
        public const string LegacyMigrationContinue = "Upgrade this link and continue";
        public const string LegacyMigrationContinueHint =
            "The upgrade and your change are made together.";
        public const string LegacyLinkUpgradeFailed =
            "The legacy link could not be upgraded.";
        public const string LegacyLinkUpgradeFailedToSchemaV2 =
            "The legacy link could not be upgraded to schema v2.";
        public const string SchemaV2UnavailableAfterMigration =
            "Schema v2 was not available after legacy-link migration.";
        public const string LinkStorageUnavailable =
            "The link storage was unavailable.";
        public const string RepairDocumentNotModifiableAfterStart =
            "The document was not modifiable after the repair transaction started.";

        public const string LayoutSourceUnknownInstruction =
            LayoutSourceInstruction;
        public static string LayoutSourceUnknownContent(
            string resolvedPath, string creator, bool isLegacy, bool strong)
        {
            string text = string.Empty;
            AppendParagraph(ref text, resolvedPath ?? string.Empty);
            AppendParagraph(ref text, ReloadNoRecordSentence
                + " Another confirmation will appear on reload.");
            if (isLegacy)
            {
                AppendParagraph(ref text, "This also upgrades the link. " + ReloadUpgradeSentence);
            }
            if (strong)
            {
                AppendParagraph(ref text,
                    CreatorSentence(creator) + " " + ReloadCreatorLocationSentence);
            }
            AppendParagraph(ref text, ReloadCancelSentence);
            return text;
        }
        public const string LayoutSourceChangedInstruction =
            LayoutSourceInstruction;
        public static string LayoutSourceChangedContent(
            string resolvedPath, string creator, bool crossUser)
        {
            string text = string.Empty;
            AppendParagraph(ref text, resolvedPath ?? string.Empty);
            AppendParagraph(ref text, "The workbook has changed since it was last loaded. "
                + "Only the layout will be updated. To update the text, reload the schedule.");
            if (crossUser)
            {
                AppendParagraph(ref text,
                    CreatorSentence(creator) + " " + ReloadCreatorLocationSentence);
            }
            AppendParagraph(ref text, ReloadCancelSentence);
            return text;
        }
        public const string LayoutSourceContinue = "Use these column widths";
        public const string LayoutSourceContinueHint =
            "The text in the table will not be changed.";

        public const string WorksharingAdvisoryInstruction =
            "Other users get your changes to Excel-linked schedules when you synchronize.";
        public const string WorksharingAdvisorySharedLocationParagraph =
            "Keep linked workbooks in a shared location that has the same path on every computer. "
            + "Otherwise, a link can lead to a different file for another user.";
        public const string WorksharingAdvisoryContent =
            WorksharingAdvisorySharedLocationParagraph + "\n\n"
            + "If a workbook has changed, a confirmation appears before a schedule is reloaded. "
            + "Reload all skips that schedule instead.\n\n"
            + "Your action continues when you close this message.";

        public static string ReloadSkippedConfirmationRequired(
            string scheduleName,
            ExcelScheduleLink.Contracts.SourceIdentityState identity,
            ExcelScheduleLink.Contracts.CreatorRelation creator)
        {
            string text;
            if (identity == ExcelScheduleLink.Contracts.SourceIdentityState.Unknown)
            {
                text = "was not reloaded, because there is no record of which workbook it used before.";
            }
            else if (identity == ExcelScheduleLink.Contracts.SourceIdentityState.Differs)
            {
                text = creator == ExcelScheduleLink.Contracts.CreatorRelation.Different
                    || creator == ExcelScheduleLink.Contracts.CreatorRelation.Unavailable
                    ? "was not reloaded, because its workbook has changed and another user may have created the link."
                    : "was not reloaded, because its workbook has changed.";
            }
            else
            {
                text = "was not reloaded, because that could replace another user's column widths.";
            }
            return "\"" + (scheduleName ?? string.Empty) + "\" " + text
                + " To reload it, select it and click " + ManagerReloadSelected + ".";
        }

        // ---- Link Manager ----
        public const string ManagerTitle = "Excel Schedule Link - Link Manager";
        public const string ManagerNoLinks =
            "This model has no Excel-linked schedules yet. To add one, click Link Excel on the ribbon.";
        public const string ManagerColSchedule = "Schedule";
        public const string ManagerColWorksheet = "Worksheet";
        public const string ManagerColRange = "Range";
        public const string ManagerColSource = "Workbook";
        public const string ManagerColStatus = "Status";
        public const string ManagerStatusMissing = "Workbook not found";
        public const string ManagerStatusNetworkNotApproved = "Server not allowed yet";
        public const string ManagerStatusInvalidPath = "Location cannot be used";
        public const string ManagerStatusConfirmOnReload = "Confirm on reload";
        public const string ManagerStatusFound = "Workbook found";
        public const string ManagerAllCells = "(all cells)";
        public const string ManagerReloadAllTooltip =
            "Update all linked schedules from their workbooks. Schedules that need confirmation are skipped.";
        public const string ManagerReloadSelected = "Reload selected";
        public const string ManagerReloadAll = "Reload all";
        public const string ManagerClose = "Close";
        public const string ManagerSelectFirst = "Select a link in the list first.";
        public const string ManagerLinkNoLongerAvailable =
            "This schedule is no longer in the model. The list will be updated.";
        public const string ManagerReloadSelectedTooltip =
            "Update the selected schedule from its workbook. Column widths and row heights follow the settings in Column Widths.";
        public const string RowModeFitToText = "Fit rows to text on reload";
        public const string RowModeKeepManual = "Keep current row heights on reload";

        public static string ManagerReloadSummary(
            int success, int unchanged, int missing, int failed, int repaired,
            int confirmationRequired,
            System.Collections.Generic.IEnumerable<string> truncatedSchedules,
            System.Collections.Generic.IEnumerable<string> details)
        {
            string text = "Reload finished.\n\n"
                + "Reloaded: " + success + "\n"
                + "  (no changes in Excel): " + unchanged + "\n"
                + "Repaired: " + repaired + "\n"
                + "Workbook not found (see the Status column): " + missing + "\n"
                + "Skipped, needs your confirmation: " + confirmationRequired + "\n"
                + "Failed: " + failed;
            if (truncatedSchedules != null)
            {
                System.Collections.Generic.List<string> names =
                    new System.Collections.Generic.List<string>();
                foreach (string name in truncatedSchedules)
                {
                    if (!string.IsNullOrEmpty(name))
                    {
                        names.Add(name);
                    }
                }
                if (names.Count > 0)
                {
                    text += "\nOnly partly shown: " + string.Join(", ", names);
                }
            }
            if (details != null)
            {
                foreach (string detail in details)
                {
                    string entry = FormatScheduleListEntry("  - ", detail);
                    if (!string.IsNullOrEmpty(entry))
                    {
                        text += "\n" + entry;
                    }
                }
            }
            return text;
        }

        public static string ManagerReloadAllUnavailable(string scheduleName)
        {
            return (scheduleName ?? string.Empty)
                + ": This schedule is no longer in the model.";
        }

        public static string ManagerReloadAllPostChangeStyleCheckNotHealthy(string scheduleName)
        {
            return (scheduleName ?? string.Empty)
                + ": " + PostChangeStyleCheckNotHealthy;
        }

        public static string ManagerReloadAllFailure(string scheduleName, string detail)
        {
            return (scheduleName ?? string.Empty) + ": "
                + (string.IsNullOrEmpty(detail)
                    ? "The schedule could not be reloaded." : detail);
        }

        // ---- Ribbon (provisional labels; finalized after on-device 32px review) ----
        public const string RibbonTab = "Excel Schedule Link";
        public const string RibbonPanel = "Excel Links";

        public const string RibbonLinkText = "Link\nExcel";
        public const string RibbonLinkTooltip = "Create a schedule from an Excel worksheet.";
        public const string RibbonLinkLong =
            "Choose an .xlsx workbook and a worksheet. To show only part of the worksheet, enter a cell range. "
            + "When the workbook changes, click Reload Link to update the schedule.";

        public const string RibbonReloadText = "Reload\nLink";
        public const string RibbonReloadTooltip = "Update an Excel-linked schedule from its workbook.";
        public const string RibbonReloadLong =
            "Save the workbook in Excel first. Then open the schedule, or select it in the Project Browser, "
            + "and click this button. Column widths and row heights follow the settings in Column Widths.";

        public const string RibbonManageText = "Link\nManager";
        public const string RibbonManageTooltip = "See all Excel-linked schedules in this model.";
        public const string RibbonManageLong =
            "Shows the workbook of each schedule and whether the schedule is safe to open. Includes buttons "
            + "to reload schedules and to repair unsafe ones.";

        // ---- Layout ribbon panel ----
        public const string RibbonLayoutPanel = "Layout";

        public const string RibbonColumnWidthsText = "Column\nWidths...";
        public const string RibbonColumnWidthsTooltip = "Set the column widths of an Excel-linked schedule.";
        public const string RibbonColumnWidthsLong =
            "Open the schedule, or select it in the Project Browser or on a sheet, then click this button. "
            + "Includes settings to keep or update column widths and row heights on reload.";

        public const string RibbonQuickLayoutText = "Quick\nLayout";
        public const string RibbonQuickLayoutTooltip = "Change all column widths in one click.";
        public const string RibbonQuickLayoutLong =
            "Changes the schedule right away, without opening Column Widths. Row heights also change if they are set to fit the text.";

        public const string RibbonFitContentText = "Fit Content";
        public const string RibbonFitContentTooltip =
            "Adjust the column widths to suit the text.";
        public const string RibbonFitContentLong =
            "The table keeps its total width where possible, so some text may wrap. The new widths are kept on reload.";

        public const string RibbonDistributeText = "Distribute Evenly";
        public const string RibbonDistributeTooltip = "Make all columns the same width.";
        public const string RibbonDistributeLong =
            "The table keeps its total width where possible. The new widths are kept on reload.";

        public const string RibbonRestoreWidthsText = "Restore Excel Widths";
        public const string RestoreExcelWidthsTooltip = "Use the column widths from the Excel worksheet.";
        public const string RibbonRestoreWidthsLong =
            "Reads the workbook again. The text in the table does not change. The reload settings stay the same.";

        // ---- Layout (column widths) ----
        public const string LayoutNoTarget =
            "Open an Excel-linked schedule, or select one in the Project Browser or on a sheet, "
            + "then try again.";

        public static string LayoutAmbiguous(int count)
        {
            return count + " Excel-linked schedules are selected. Select only one, then try again.";
        }

        public const string LayoutNotLinked = "This schedule is not linked to Excel.";
        public const string LayoutLegacyMigrationRequired =
            "This link was created by an older version of Excel Schedule Link. Reload it first, "
            + "then change the column widths.";

        public const string LayoutInvalidTarget =
            "This schedule is no longer available in the open model. " + NothingChanged;

        public const string LayoutNoCandidates =
            "There are no column widths to apply. " + NothingChanged;

        public const string LayoutNoColumns =
            "This schedule has no columns to resize. " + NothingChanged;

        public static string LayoutFitContentReadFailed(bool nothingChanged)
        {
            return nothingChanged
                ? LayoutFitContent + " could not read the whole table, so the widths were not changed. "
                    + "Reload the schedule, then try again."
                : LayoutFitContent + " did not finish, so the widths were not changed. "
                    + ChangesMayRemain;
        }

        public const string LayoutFitContentInvalidTotal =
            LayoutFitContent + " needs a valid width in every column. Check the widths, then try again.";

        public static string LayoutUnsafeStyles
        {
            get { return UnsafeStylesLayout(true); }
        }

        public static string LayoutStyleScanRollbackFailed(string detail)
        {
            return WithDetails(
                "The column widths were not changed, because the safety check before the change "
                    + "did not finish properly. " + ChangesMayRemain,
                detail);
        }

        public static string LayoutColumnCountMismatch(int widthCount, int scheduleCount)
        {
            return LayoutColumnCountMismatchCause(widthCount, scheduleCount)
                + " " + NothingChanged
                + " If Column Widths is open, close it and open it again.";
        }

        public static string LayoutColumnCountMismatchCause(
            int widthCount, int scheduleCount)
        {
            return "The schedule now has " + scheduleCount
                + " columns, but these widths are for " + widthCount + ".";
        }

        // ---- Column Widths dialog ----
        public const string LayoutDialogTitle = "Excel Schedule Link - Column Widths";
        public const string LayoutDialogScheduleLabel = "Schedule:";
        public const string LayoutGridColumnHeader = "Column";
        public const string LayoutGridWidthHeader = "Width";
        public const string LayoutQuickGroup = "Quick layout";
        public const string LayoutQuickNote =
            "These buttons change the widths listed above. The table does not change until the new widths are applied.";
        public const string LayoutFitContent = "Fit Content";
        public const string LayoutDistributeEvenly = "Distribute Evenly";
        public const string LayoutRestoreExcel = "Restore Excel Widths";
        public const string LayoutFitToTotal = "Fit to Total";
        public const string LayoutTargetTotalLabel = "Table width:";
        public const string LayoutFitContentTip =
            "Adjust the widths to suit the text. The total stays the same where possible, so some text may wrap.";
        public const string LayoutFitContentWrapNote =
            "Some text may wrap onto a second line at this width. Check on the sheet that all text is visible.";
        public const string LayoutFitContentEstimateLimited =
            "This is a rough estimate, because some text is very long or some columns are already at their maximum width.";
        public const string LayoutDistributeTip = "Make all widths the same. The total stays the same where possible.";
        public const string LayoutFitToTotalTip = "Make the columns wider or narrower together, so that their total matches Table width.";
        public const string LayoutPolicyGroup = "Column widths on reload";
        public const string LayoutRowPolicyGroup = "Row heights on reload";
        public const string LayoutRowPolicyHint =
            "With \"" + RowModeFitToText + "\", clicking " + LayoutApply + " also fits the rows. Row heights set by hand are replaced.";
        public const string LayoutKeepRowHeightsNote =
            "Row heights were not changed, so wrapped text may be hidden. To fit the rows, choose \""
            + RowModeFitToText + "\" in Column Widths and click " + LayoutApply + ".";
        public static string AppendLayoutRowPolicyNote(string summary, RowHeightMode mode)
        {
            string text = summary ?? string.Empty;
            if (mode != RowHeightMode.KeepManualHeights) return text;
            return string.IsNullOrEmpty(text) ? LayoutKeepRowHeightsNote
                : text + "\n\n" + LayoutKeepRowHeightsNote;
        }
        public const string LayoutPolicyKeep = "Keep these widths on reload";
        public const string LayoutPolicyRecalculate = "Recalculate from Excel on reload";
        public const string LayoutApply = "Apply";
        public const string LayoutApplyTip =
            "Change the table and save the settings for reloading. This window stays open.";
        public const string LayoutApplyAndClose = "Apply && Close";
        public const string LayoutOpenScheduleView = "Open Schedule View";
        public const string LayoutClose = "Close";
        public const string LayoutTotalPrefix = "Total: ";

        public static string LayoutInvalidTarget2
        {
            get
            {
                return "Enter a number greater than 0 for "
                    + LayoutTargetTotalLabel.TrimEnd(':') + ".";
            }
        }

        public static string LayoutFitToTotalNotReached(double reachableDisplay, string unit)
        {
            return "The table cannot be that wide or that narrow. The closest possible width is about "
                + reachableDisplay.ToString("F1", CultureInfo.CurrentCulture)
                + " " + unit + ".";
        }

        private static string LayoutFitContentWidthLimit(
            bool belowMinimum, double actualDisplay, string unit)
        {
            return belowMinimum
                ? "The table is too narrow for its columns. The narrowest possible width is about "
                    + actualDisplay.ToString("F1", CultureInfo.CurrentCulture)
                    + " " + unit + ", so that is used."
                : "The table is too wide for its columns. The widest possible width is about "
                    + actualDisplay.ToString("F1", CultureInfo.CurrentCulture)
                    + " " + unit + ", so that is used.";
        }

        public static string LayoutFitContentComfort(double displayed,
            string unit, int decimals, bool limited)
        {
            return "Suggested table width: about "
                + displayed.ToString("F" + decimals, CultureInfo.CurrentCulture)
                + " " + unit + (limited ? " (rough estimate)." : ".");
        }

        public static string LayoutFitContentProtectionFailed(
            IReadOnlyList<int> columns, IReadOnlyList<string> columnHeadings)
        {
            return "Text in these columns may wrap onto a second line: "
                + LayoutColumnNames(columns, columnHeadings)
                + ". Check them on the sheet.";
        }

        public static string LayoutFitContentMerges(
            IReadOnlyList<FitContentMergeDeficit> merges,
            IReadOnlyList<string> columnHeadings)
        {
            if (merges == null || merges.Count == 0) return string.Empty;
            FitContentMergeDeficit first = merges[0];
            string span = LayoutColumnName(first.Column, columnHeadings);
            if (first.ColumnSpan > 1)
            {
                span += " to " + LayoutColumnName(
                    first.Column + first.ColumnSpan - 1, columnHeadings);
            }
            string location = first.ColumnSpan > 1
                ? "for example in columns " + span
                : "for example in column " + span;
            return "Text in " + merges.Count + " merged cell(s) may wrap, " + location
                + ", row " + (first.Row + 1) + ". Make those columns wider if needed.";
        }

        public static string LayoutFitContentNotes(
            FixedTotalFitResult fit, double actualDisplay,
            double comfortableDisplay, string unit, int decimals,
            IReadOnlyList<string> columnHeadings)
        {
            if (fit == null || !fit.CanApply) return string.Empty;
            List<string> notes = new List<string>();
            if (fit.Stage == FitContentStage.OutOfRange)
            {
                notes.Add(LayoutFitContentWidthLimit(
                    fit.LimitReason == FitContentLimitReason.BelowMinimum,
                    actualDisplay, unit));
            }
            else if (fit.Stage == FitContentStage.Constrained)
            {
                notes.Add(LayoutFitContentWrapNote);
            }
            if (fit.ProtectionFailedColumns.Count > 0)
            {
                notes.Add(LayoutFitContentProtectionFailed(
                    fit.ProtectionFailedColumns, columnHeadings));
            }
            if (fit.UnmetMerges.Count > 0)
            {
                notes.Add(LayoutFitContentMerges(
                    fit.UnmetMerges, columnHeadings));
            }
            if (fit.Stage != FitContentStage.Comfortable)
            {
                notes.Add("Total: "
                    + actualDisplay.ToString("F" + decimals,
                        CultureInfo.CurrentCulture)
                    + " " + unit + ". "
                    + LayoutFitContentComfort(comfortableDisplay, unit,
                        decimals, fit.ComfortableEstimateLimited));
                if (fit.ComfortableEstimateLimited)
                {
                    notes.Add(LayoutFitContentEstimateLimited);
                }
                if (fit.ComfortableTotalFeet > fit.ActualTotalFeet
                    + LayoutOps.Tolerance
                    && fit.LimitReason != FitContentLimitReason.AboveMaximum)
                {
                    notes.Add("To make the table wider, enter a larger "
                        + LayoutTargetTotalLabel.TrimEnd(':') + " in Column Widths and click "
                        + LayoutFitToTotal + ".");
                }
                else
                {
                    notes.Add("If the table is still hard to read, shorten the text or split the table.");
                }
            }
            return string.Join("\n", notes.ToArray());
        }

        public static string LayoutColumnKey(int zeroBased)
        {
            if (zeroBased < 0)
            {
                throw new ArgumentOutOfRangeException("zeroBased");
            }
            string key = string.Empty;
            int value = zeroBased;
            do
            {
                key = (char)('A' + (value % 26)) + key;
                value = value / 26 - 1;
            } while (value >= 0);
            return key;
        }

        public static string LayoutColumnName(int zeroBased,
            IReadOnlyList<string> columnHeadings)
        {
            string key = LayoutColumnKey(zeroBased);
            string heading = columnHeadings != null
                && zeroBased < columnHeadings.Count
                ? columnHeadings[zeroBased] : null;
            return string.IsNullOrEmpty(heading) ? key : key + "  " + heading;
        }

        private static string LayoutColumnNames(IReadOnlyList<int> columns,
            IReadOnlyList<string> columnHeadings)
        {
            List<string> names = new List<string>();
            if (columns != null)
            {
                foreach (int column in columns)
                {
                    names.Add(LayoutColumnName(column, columnHeadings));
                }
            }
            return string.Join("; ", names.ToArray());
        }

        private static string LayoutWidthInputMessage(
            IReadOnlyList<int> columns, double minimumDisplay,
            double maximumDisplay, string unit, int decimals,
            IReadOnlyList<string> columnHeadings)
        {
            string format = "F" + decimals;
            return "Enter a width from "
                + minimumDisplay.ToString(format, CultureInfo.CurrentCulture)
                + " to " + maximumDisplay.ToString(format, CultureInfo.CurrentCulture)
                + " " + unit + " for these columns: "
                + LayoutColumnNames(columns, columnHeadings) + ".";
        }

        public static string LayoutInvalidInput(ValidationResult validation,
            double minimumDisplay, double maximumDisplay, double totalDisplay,
            double? totalLimitDisplay, string unit, int decimals,
            IReadOnlyList<string> columnHeadings)
        {
            if (validation == null) throw new ArgumentNullException("validation");
            if (validation.IsValid) return string.Empty;
            List<string> notes = new List<string>();
            List<int> invalidColumns = new List<int>();
            AddUniqueColumns(invalidColumns, validation.InvalidColumns);
            AddUniqueColumns(invalidColumns, validation.NonFiniteColumns);
            AddUniqueColumns(invalidColumns, validation.OutOfRangeColumns);
            if (invalidColumns.Count > 0)
            {
                notes.Add(LayoutWidthInputMessage(
                    invalidColumns, minimumDisplay, maximumDisplay,
                    unit, decimals, columnHeadings));
            }
            if (validation.ExceedsTotalLimit)
            {
                notes.Add("The table would be "
                    + totalDisplay.ToString("F" + decimals, CultureInfo.CurrentCulture)
                    + " " + unit + " wide. The limit is "
                    + totalLimitDisplay.Value.ToString("F" + decimals,
                        CultureInfo.CurrentCulture) + " " + unit
                    + ". Make some columns narrower.");
            }
            return string.Join("\n", notes.ToArray());
        }

        public static string LayoutInvalidNumbers(
            IReadOnlyList<int> columns, double minimumDisplay,
            double maximumDisplay, string unit, int decimals,
            IReadOnlyList<string> columnHeadings)
        {
            return LayoutWidthInputMessage(
                columns, minimumDisplay, maximumDisplay,
                unit, decimals, columnHeadings);
        }

        private static void AddUniqueColumns(List<int> destination, int[] columns)
        {
            if (columns == null) return;
            foreach (int column in columns)
            {
                if (!destination.Contains(column)) destination.Add(column);
            }
        }

        public const string LayoutUnsavedMain =
            "Some changes are not applied. Apply them before closing Column Widths?\n\n"
            + "If you do not apply them, they will be lost.";

        // ---- Restore Excel widths (re-reads the current linked worksheet) ----
        public static string LayoutRestoreReadFailed(
            string detail, bool isUnexpectedException)
        {
            string text = "The linked Excel worksheet could not be read, so the column widths "
                + "were not changed.";
            return isUnexpectedException
                ? WithDetails(text, detail)
                : text + "\n" + (detail ?? string.Empty);
        }

        public static string LayoutRestoreColumnMismatch(int worksheetColumns, int scheduleColumns)
        {
            return "The worksheet now has " + worksheetColumns + " columns, but this schedule has "
                + scheduleColumns + ". Click Reload Link first, then restore the widths. "
                + NothingChanged;
        }

        public static string LayoutApplied(string scheduleName)
        {
            return "The layout of \"" + scheduleName + "\" was updated.";
        }

        public static string RebuiltScheduleSafe(string scheduleName)
        {
            return "\"" + (scheduleName ?? string.Empty)
                + "\" was rebuilt and is now safe to open. It was not updated from Excel.";
        }

        public const string UndoSetColumnWidths = "Set Column Widths";
        public const string UndoRebuildExcelSchedule = "Rebuild Excel Schedule";
        public const string UndoLinkExcelWorksheet = "Link Excel Worksheet";
        public const string UndoReloadExcelWorksheet = "Reload Excel Worksheet";

        public const string RowFitCalibrationTitle = "Row Text Fit Calibration";
        public static string RowFitCalibrationCreated(string name, string reportPath)
        {
            return "Created calibration table '" + name + "'. Inspect the Latin and Japanese END markers "
                + "using the check card. Close this disposable model without saving afterwards.\n\nReport: "
                + reportPath;
        }
        public const string RowFitCalibrationReportFailed =
            "The calibration report could not be saved. The report text was copied to the clipboard.";
    }
}
