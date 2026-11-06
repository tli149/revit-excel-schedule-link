using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using ExcelScheduleLink.Revit2024.Probing;

namespace ExcelScheduleLink.Revit2024.Commands
{
    /// <summary>
    /// Arms a one-shot rolled-back style scan result that is reported as Affected
    /// without changing the model.
    /// </summary>
    [Transaction(TransactionMode.Manual)]
    public class ProbeReportAffectedScanCommand : IExternalCommand
    {
        private const string Title = "ESL Probe - Report Scan as Affected";

        public Result Execute(
            ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            TaskDialog dialog = new TaskDialog(Title);
            dialog.MainInstruction = "Which rolled-back style scan should report Affected?";
            dialog.MainContent =
                "The chosen scan reads the table normally, but its result is reported as "
                + "Affected. The model is not changed. The schedule is listed as unsafe "
                + "until its next check. Close the model without saving. Arm this probe "
                + "only after the model has finished opening, including any open-time "
                + "check or warning, and Revit has been idle for a few seconds. Then run "
                + "the target action at once, with no other model or scanning action in "
                + "between.";
            dialog.AddCommandLink(
                TaskDialogCommandLinkId.CommandLink1,
                "The next scan",
                "Link Excel's Open existing check, or Reload Link's final check, when nothing else scans first.");
            dialog.AddCommandLink(
                TaskDialogCommandLinkId.CommandLink2,
                "The second scan (one scan passes first)",
                "One rolled-back style scan passes before the selected scan.");
            dialog.CommonButtons = TaskDialogCommonButtons.Cancel;
            dialog.DefaultButton = TaskDialogResult.Cancel;
            dialog.AllowCancellation = true;

            int scansToPass;
            switch (dialog.Show())
            {
                case TaskDialogResult.CommandLink1:
                    scansToPass = 0;
                    break;
                case TaskDialogResult.CommandLink2:
                    scansToPass = 1;
                    break;
                default:
                    return Result.Cancelled;
            }

            DebugStyleIntegrityFailureInjector.ArmAffectedScan(scansToPass);
            return Result.Succeeded;
        }
    }
}
