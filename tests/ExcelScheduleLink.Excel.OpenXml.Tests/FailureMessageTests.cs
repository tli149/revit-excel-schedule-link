using System;
using ExcelScheduleLink.Contracts;
using ExcelScheduleLink.Excel.OpenXml.Internal;
using Xunit;

namespace ExcelScheduleLink.Excel.OpenXml.Tests
{
    public sealed class FailureMessageTests
    {
        [Fact]
        public void UserRangeErrorsUseTheWholeRequestedRange()
        {
            ExcelReadException invalid = Assert.Throws<ExcelReadException>(
                () => ParseRequestedRange("A1:bad"));
            Assert.Equal(
                "\"A1:bad\" is not a valid cell range. Enter it like this: A1:F30",
                invalid.Message);

            ExcelReadException outside = Assert.Throws<ExcelReadException>(
                () => ParseRequestedRange("A1:XFE1"));
            Assert.Equal(
                "\"A1:XFE1\" is outside the worksheet. Excel's maximum column is 16384.",
                outside.Message);
        }

        [Fact]
        public void WorkbookReferenceErrorsAreReportedAsDamagedWorkbookDetails()
        {
            ExcelReadException invalid = Assert.Throws<ExcelReadException>(
                () => CellReference.Parse("bad", out _, out _));

            Assert.StartsWith("The workbook may be damaged.", invalid.Message);
            Assert.Contains(
                "Details: Cell reference \"bad\" has an invalid format.",
                invalid.Message);
        }

        [Fact]
        public void SourceFileSizeMessageRoundsUpAndUsesTheConfiguredLimit()
        {
            long limit = WorkbookReadLimits.MaxSourceBytes;
            string message = Messages.SourceFileTooLarge("workbook.xlsx", limit + 1);

            Assert.Contains("128.1 MB; the limit is 128 MB", message);
            Assert.EndsWith("\nworkbook.xlsx", message, StringComparison.Ordinal);
        }

        [Fact]
        public void StoredWorkbookPathReasonsUseTheApprovedDisplayText()
        {
            Assert.Equal("It is not a normal file location.",
                StoredWorkbookPathDisplay.Reason(StoredWorkbookPathIssue.DeviceNamespace));
            Assert.Equal("Only .xlsx workbooks can be linked.",
                StoredWorkbookPathDisplay.Reason(StoredWorkbookPathIssue.WrongExtension));
            Assert.Equal("It is too long.",
                StoredWorkbookPathDisplay.Reason(StoredWorkbookPathIssue.TooLong));
            Assert.Equal("It is empty.",
                StoredWorkbookPathDisplay.Reason(StoredWorkbookPathIssue.Empty));
            Assert.Equal("It is not a valid location.",
                StoredWorkbookPathDisplay.Reason(StoredWorkbookPathIssue.InvalidSyntax));
            Assert.Equal("Access to its server has not been allowed.",
                StoredWorkbookPathDisplay.Reason(StoredWorkbookPathIssue.NetworkNotApproved));
        }

        [Fact]
        public void StoredWorkbookPathDisplayOmitsOutcomeTextAndEmptyPathLine()
        {
            const string path = @"C:\workbook.xlsx";
            string withPath = StoredWorkbookPathDisplay.Format(
                path, StoredWorkbookPathIssue.InvalidSyntax);

            Assert.DoesNotContain("Nothing was changed.", withPath);
            Assert.EndsWith("\n" + path, withPath, StringComparison.Ordinal);

            string withoutPath = StoredWorkbookPathDisplay.Format(
                string.Empty, StoredWorkbookPathIssue.Empty);
            Assert.DoesNotContain("Nothing was changed.", withoutPath);
            Assert.DoesNotContain("\n", withoutPath);
        }

        [Fact]
        public void DamagedWorkbookDetailsAppearOnceAndLast()
        {
            string message = Messages.ZipPreScanFailed;

            Assert.Equal(1, Count(message, "Details:"));
            Assert.EndsWith(
                "Details: The file could not be read as an .xlsx package. "
                    + "A password-protected workbook also causes this.",
                message,
                StringComparison.Ordinal);
        }

        private static void ParseRequestedRange(string range)
        {
            int firstRow;
            int firstColumn;
            int lastRow;
            int lastColumn;
            CellReference.ParseRequestedRange(
                range, out firstRow, out firstColumn, out lastRow, out lastColumn);
        }

        private static int Count(string text, string value)
        {
            int count = 0;
            int index = 0;
            while ((index = text.IndexOf(value, index, StringComparison.Ordinal)) >= 0)
            {
                count++;
                index += value.Length;
            }
            return count;
        }
    }
}
