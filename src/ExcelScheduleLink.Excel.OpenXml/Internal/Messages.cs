using System;
using System.Globalization;

namespace ExcelScheduleLink.Excel.OpenXml.Internal
{
    /// <summary>
    /// Centralized user-facing strings for the Excel reading layer.
    /// Data values such as sheet names and paths are interpolated as-is and
    /// keep full Unicode.
    /// </summary>
    internal static class Messages
    {
        // ---- Cell / range references ----

        public static string CellReferenceEmpty
        {
            get { return DamagedWorkbook("The cell reference is empty."); }
        }

        public static string CellReferenceInvalid(string reference)
        {
            return DamagedWorkbook(
                "Cell reference \"" + reference + "\" has an invalid format.");
        }

        public static string CellReferenceInvalidRow(string reference)
        {
            return DamagedWorkbook(
                "Cell reference \"" + reference + "\" has an invalid row number.");
        }

        public static string CellReferenceOutOfBounds(
            string reference, string coordinateKind, int maximum)
        {
            return DamagedWorkbook(
                "Cell reference \"" + reference + "\" exceeds the maximum "
                + coordinateKind + " (" + maximum + ").");
        }

        public static string RangeEmpty
        {
            get { return DamagedWorkbook("The range reference is empty."); }
        }

        public static string RangeInvalid(string rangeAddress)
        {
            return DamagedWorkbook(
                "Range reference \"" + rangeAddress + "\" has an invalid format.");
        }

        public static string RangeReversed(string rangeAddress)
        {
            return DamagedWorkbook(
                "Range reference \"" + rangeAddress + "\" is in the wrong order.");
        }

        public static string RequestedRangeInvalid(string rangeAddress)
        {
            return "\"" + (rangeAddress ?? string.Empty)
                + "\" is not a valid cell range. Enter it like this: A1:F30";
        }

        public static string RequestedRangeReversed(string rangeAddress)
        {
            return "\"" + (rangeAddress ?? string.Empty)
                + "\" is in the wrong order. Enter the top-left cell first, like this: A1:F30";
        }

        public static string RequestedRangeOutOfBounds(
            string rangeAddress, string coordinateKind, int maximum)
        {
            return "\"" + (rangeAddress ?? string.Empty)
                + "\" is outside the worksheet. Excel's maximum " + coordinateKind
                + " is " + maximum + ".";
        }

        // ---- Workbook / worksheet ----

        public static string WorkbookPartMissing
        {
            get { return DamagedWorkbook("The workbook part is missing."); }
        }

        public static string SheetNotFound(string sheetName)
        {
            return "The workbook has no worksheet named \"" + sheetName
                + "\". If it was renamed, change the name back, or link the worksheet again.";
        }

        public const string SheetNameNotSpecified =
            "This link has no worksheet name. Link the worksheet again.";

        public static string WorkbookOpenFailed(string xlsxPath)
        {
            return "The workbook could not be opened. Check that it opens in Excel, then try again.\n"
                + xlsxPath;
        }

        public const string ReadSheetFingerprintFailed =
            "The workbook could not be read completely. Try again.";

        // ---- Workbook safety limits ----

        public static string WorkbookLimitExceeded(string limit, long actual, long maximum)
        {
            return WorkbookTooLargeOrComplex(
                limit + ": " + actual + " (limit " + maximum + ")");
        }

        public static string ExcelDimensionExceeded(
            string subject, int rows, int columns, int maximumRows, int maximumColumns)
        {
            return DamagedWorkbook(
                "The dimensions in " + subject + " are " + rows + " rows x " + columns
                + " columns; the maximum row is " + maximumRows
                + " and the maximum column is " + maximumColumns + ".");
        }

        public static string ExcelCoordinateExceeded(
            string coordinateKind, long value, int maximum, string sheetName)
        {
            return DamagedWorkbook(
                "The workbook contains an invalid " + coordinateKind + " coordinate ("
                + value + ") in worksheet \"" + sheetName + "\"; the maximum "
                + coordinateKind + " is " + maximum + ".");
        }

        public static string InvalidColumnSpan(uint min, uint max, int maximum)
        {
            return DamagedWorkbook(
                "The workbook contains an invalid column span (min=" + min + ", max="
                + max + "); column spans must stay between 1 and " + maximum + ".");
        }

        public static string ZipCompressionRatioExceeded(string entryName, double maximum)
        {
            return DamagedWorkbook(
                "ZIP entry \"" + entryName + "\" exceeds the allowed compression ratio ("
                + maximum + ":1).");
        }

        public static string ZipPreScanFailed
        {
            get
            {
                return DamagedWorkbook(
                    "The file could not be read as an .xlsx package. "
                    + "A password-protected workbook also causes this.");
            }
        }

        public static string OpenXmlCharacterLimitExceeded(string subject, long maximum)
        {
            return WorkbookTooLargeOrComplex(
                "The " + subject + " exceeds the Open XML character limit ("
                + maximum + " per part).");
        }

        public static string ZipEntryMetadataInvalid(string entryName)
        {
            return DamagedWorkbook(
                "ZIP entry uncompressed size metadata is invalid for \"" + entryName + "\".");
        }

        public static string WorksheetRelationshipMissing(string sheetName)
        {
            return DamagedWorkbook(
                "The worksheet relationship is missing for \"" + sheetName + "\".");
        }

        public static string WorksheetPartMissing(string sheetName)
        {
            return DamagedWorkbook(
                "Worksheet content is missing for \"" + sheetName + "\".");
        }

        // ---- Temp copy / stored workbook path ----

        public static string SourcePathNotSpecified
        {
            get
            {
                return ExcelScheduleLink.Contracts.StoredWorkbookPathDisplay.Format(
                    string.Empty,
                    ExcelScheduleLink.Contracts.StoredWorkbookPathIssue.Empty);
            }
        }

        public static string SourceFileNotFound(string path)
        {
            return "The workbook was not found. Check that it was not moved or renamed, "
                + "and that its drive is connected.\n" + path;
        }

        public static string TempCopyFailed(string path)
        {
            return "The workbook could not be opened. Another program may be using it. "
                + "Close it there, then try again.\n" + path;
        }

        public static string SourceFileTooLarge(string path, long actual)
        {
            const double bytesPerMegabyte = 1024d * 1024d;
            double actualMegabytes = Math.Ceiling(actual / bytesPerMegabyte * 10d) / 10d;
            double limitMegabytes =
                ExcelScheduleLink.Excel.OpenXml.Internal.WorkbookReadLimits.MaxSourceBytes
                / bytesPerMegabyte;
            return "The workbook is too large (" + actualMegabytes.ToString(
                    "F1", CultureInfo.InvariantCulture) + " MB; the limit is "
                + limitMegabytes.ToString("0.#", CultureInfo.InvariantCulture)
                + " MB). Use a smaller workbook, or split it into smaller files.\n"
                + path;
        }

        public static string InvalidSourcePath(
            string path, ExcelScheduleLink.Contracts.StoredWorkbookPathIssue issue)
        {
            return ExcelScheduleLink.Contracts.StoredWorkbookPathDisplay.Format(path, issue);
        }

        private static string WorkbookTooLargeOrComplex(string details)
        {
            return "The workbook is too large or too complex for Excel Schedule Link. "
                + "Use a smaller workbook.\nDetails: "
                + details;
        }

        private static string DamagedWorkbook(string details)
        {
            return "The workbook may be damaged. If you trust this file, open it in Excel "
                + "and save it again, then try again.\nDetails: " + details;
        }
    }
}
