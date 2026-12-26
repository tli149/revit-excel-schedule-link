using Autodesk.Revit.UI;

namespace ExcelScheduleLink.Revit2024.Link
{
    /// <summary>
    /// The only place production code creates a TaskDialog. Revit prefixes the
    /// add-in name to the title by default; callers already pass a full title,
    /// so the prefix is turned off here.
    /// </summary>
    internal static class ProductDialog
    {
        internal static TaskDialog Create(string title)
        {
            return new TaskDialog(title) { TitleAutoPrefix = false };
        }

        internal static TaskDialogResult Show(string title, string text)
        {
            TaskDialog dialog = Create(title);
            dialog.MainInstruction = text;
            return dialog.Show();
        }
    }
}
