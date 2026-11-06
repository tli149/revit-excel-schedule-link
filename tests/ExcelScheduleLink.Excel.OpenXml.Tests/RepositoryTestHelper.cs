using System;
using System.IO;

namespace ExcelScheduleLink.Excel.OpenXml.Tests
{
    internal static class RepositoryTestHelper
    {
        public static string Root
        {
            get
            {
                DirectoryInfo directory = new DirectoryInfo(AppContext.BaseDirectory);
                for (int level = 0; level < 5; level++)
                {
                    if (directory.Parent == null)
                    {
                        throw new InvalidOperationException(
                            "The test output directory is shallower than expected.");
                    }
                    directory = directory.Parent;
                }
                return directory.FullName;
            }
        }

        public static string ReadText(params string[] parts)
        {
            string path = Root;
            foreach (string part in parts)
            {
                path = Path.Combine(path, part);
            }
            return File.ReadAllText(path);
        }
    }
}
