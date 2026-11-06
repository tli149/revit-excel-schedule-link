using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using Xunit;

namespace ExcelScheduleLink.Excel.OpenXml.Tests
{
    public class MutationFailureSourceTests
    {
        // These checks are intentionally line-based and lexical: multi-line
        // splits, block comments, and string literals are not parsed.
        private static readonly Regex StatusMemberPattern =
            new Regex(
                @"\bModelMutationStatus\s*\??\s*\.\s*(?<member>[A-Za-z_][A-Za-z0-9_]*)",
                RegexOptions.CultureInvariant);

        private static readonly Regex ExceptionToStringPattern =
            new Regex(
                @"\b(?:ex|exception)\s*\??\s*\.\s*ToString\s*\(",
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
            const string sentence = "nothing was changed in the Revit model";

            Assert.Equal(1, CountOccurrences(source, sentence));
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
