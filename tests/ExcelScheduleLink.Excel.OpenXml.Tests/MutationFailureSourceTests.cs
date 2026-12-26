using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using Xunit;

namespace ExcelScheduleLink.Excel.OpenXml.Tests
{
    public class MutationFailureSourceTests
    {
        // These checks are intentionally lexical: block comments and string
        // literals are not parsed. All but the TaskDialog check are line-based.
        private static readonly Regex StatusMemberPattern =
            new Regex(
                @"\bModelMutationStatus\s*\??\s*\.\s*(?<member>[A-Za-z_][A-Za-z0-9_]*)",
                RegexOptions.CultureInvariant);

        private static readonly Regex ExceptionToStringPattern =
            new Regex(
                @"\b(?:ex|exception)\s*\??\s*\.\s*ToString\s*\(",
                RegexOptions.CultureInvariant);

        private static readonly Regex DirectTaskDialogPattern =
            new Regex(
                @"\bTaskDialog\s*\.\s*Show\b"
                    + @"|\bnew\s+(?:\w+\s*(?:\.|::)\s*)*TaskDialog\s*[({]"
                    + @"|\bTaskDialog\s+\w+\s*=\s*new\s*\(",
                RegexOptions.CultureInvariant);

        [Fact]
        public void OnlyMutationOwnersMentionNonCommittedMutationStatuses()
        {
            HashSet<string> owners = new HashSet<string>(
                StringComparer.OrdinalIgnoreCase)
            {
                "Link/ModelMutation.cs",
                "Link/ModelMutationFailure.cs"
            };

            foreach (SourceLine line in ProductionLines())
            {
                if (IsComment(line.Text))
                {
                    continue;
                }
                MatchCollection matches = StatusMemberPattern.Matches(line.Text);
                foreach (Match match in matches)
                {
                    string member = match.Groups["member"].Value;
                    if (string.Equals(member, "Committed", StringComparison.Ordinal))
                    {
                        continue;
                    }
                    string relativePath = Path.GetRelativePath(
                        Path.Combine(
                            RepositoryTestHelper.Root,
                            "src", "ExcelScheduleLink.Revit2024"),
                        line.Path).Replace('\\', '/');
                    Assert.True(
                        owners.Contains(relativePath),
                        "Non-committed status " + member + " is mentioned at "
                            + line.Path + ":" + line.Number + ".");
                }
            }
        }

        [Fact]
        public void ProductionMutationFailuresNeverExposeExceptionToString()
        {
            foreach (SourceLine line in ProductionLines())
            {
                if (IsComment(line.Text))
                {
                    continue;
                }
                Assert.False(
                    ExceptionToStringPattern.IsMatch(line.Text),
                    "Exception.ToString() is exposed at "
                        + line.Path + ":" + line.Number + ".");
            }
        }

        [Fact]
        public void UserMessagesOwnsTheVerifiedNoChangeSentenceOnce()
        {
            string source = RepositoryTestHelper.ReadText(
                "src", "ExcelScheduleLink.Revit2024", "Link", "UserMessages.cs");
            const string sentence = "Nothing was changed.";

            Assert.Equal(1, CountOccurrences(source, sentence));
        }

        [Fact]
        public void ProductionTaskDialogsAreCreatedAndShownOnlyByProductDialog()
        {
            string root = Path.Combine(
                RepositoryTestHelper.Root, "src", "ExcelScheduleLink.Revit2024");
            // Whole files, so that a call split over lines is found too.
            Dictionary<string, string> sources = new Dictionary<string, string>();
            foreach (SourceLine line in ProductionLines())
            {
                if (IsComment(line.Text)) continue;
                string relativePath =
                    Path.GetRelativePath(root, line.Path).Replace('\\', '/');
                sources.TryGetValue(relativePath, out string source);
                sources[relativePath] = source + line.Text + "\n";
            }

            List<string> users = new List<string>();
            foreach (KeyValuePair<string, string> source in sources)
            {
                if (DirectTaskDialogPattern.IsMatch(source.Value))
                {
                    users.Add(source.Key);
                }
            }
            Assert.Equal(new[] { "Link/ProductDialog.cs" }, users);
        }

        [Theory]
        [InlineData("TaskDialog.Show(title, text);", true)]
        [InlineData("TaskDialog.Show\n    (title, text);", true)]
        [InlineData("Autodesk.Revit.UI.TaskDialog\n    .Show(title, text);", true)]
        [InlineData("new TaskDialog(title);", true)]
        [InlineData("new\n    TaskDialog(title);", true)]
        [InlineData("new Autodesk.Revit.UI.TaskDialog(title);", true)]
        [InlineData("TaskDialog dialog = new(title);", true)]
        [InlineData("ProductDialog.Show(title, text);", false)]
        [InlineData("TaskDialog dialog = ProductDialog.Create(title);", false)]
        [InlineData("dialog.CommonButtons = TaskDialogCommonButtons.Cancel;", false)]
        public void DirectTaskDialogPatternFindsEveryDirectUse(string source, bool expected)
        {
            Assert.Equal(expected, DirectTaskDialogPattern.IsMatch(source));
        }

        private static IEnumerable<SourceLine> ProductionLines()
        {
            string root = Path.Combine(
                RepositoryTestHelper.Root, "src", "ExcelScheduleLink.Revit2024");
            foreach (string path in Directory.EnumerateFiles(
                root, "*.cs", SearchOption.AllDirectories))
            {
                string relative = Path.GetRelativePath(root, path);
                string[] parts = relative.Split(
                    new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar },
                    StringSplitOptions.RemoveEmptyEntries);
                bool excludedPath = false;
                foreach (string part in parts)
                {
                    if (string.Equals(part, "Probing", StringComparison.OrdinalIgnoreCase)
                        || string.Equals(part, "bin", StringComparison.OrdinalIgnoreCase)
                        || string.Equals(part, "obj", StringComparison.OrdinalIgnoreCase))
                    {
                        excludedPath = true;
                        break;
                    }
                }
                if (excludedPath
                    || Path.GetFileName(path).StartsWith(
                        "Probe", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                int number = 0;
                foreach (string text in File.ReadLines(path))
                {
                    number++;
                    yield return new SourceLine(path, number, text);
                }
            }
        }

        private static bool IsComment(string text)
        {
            return text.TrimStart().StartsWith("//", StringComparison.Ordinal);
        }

        private static int CountOccurrences(string text, string value)
        {
            int count = 0;
            int start = 0;
            while (true)
            {
                int index = text.IndexOf(value, start, StringComparison.Ordinal);
                if (index < 0)
                {
                    return count;
                }
                count++;
                start = index + value.Length;
            }
        }

        private sealed class SourceLine
        {
            public SourceLine(string path, int number, string text)
            {
                Path = path;
                Number = number;
                Text = text;
            }

            public string Path { get; private set; }
            public int Number { get; private set; }
            public string Text { get; private set; }
        }
    }
}
