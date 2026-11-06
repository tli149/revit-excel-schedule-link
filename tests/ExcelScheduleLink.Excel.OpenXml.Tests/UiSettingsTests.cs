using System;
using System.IO;
using System.Runtime.Versioning;
using System.Text;
using ExcelScheduleLink.Revit2024.UI;
using Xunit;

namespace ExcelScheduleLink.Excel.OpenXml.Tests
{
    [Collection("WorkbookFileSystem")]
    public class UiSettingsTests
    {
        [Fact]
        public void StaleInstanceKeepsAnothersKey()
        {
            string path = CreateSettingsPath();
            try
            {
                WriteSettings(path, "X=1\n");
                UiSettings first = UiSettings.Load(path);
                UiSettings second = UiSettings.Load(path);

                second.SetString("ApprovedNetworkServers", "srv");
                second.Save();
                first.SetString("LinkWorksheet", "S1");
                first.Save();

                UiSettings result = UiSettings.Load(path);
                Assert.Equal("1", result.GetString("X", string.Empty));
                Assert.Equal("srv", result.GetString(
                    "ApprovedNetworkServers", string.Empty));
                Assert.Equal("S1", result.GetString("LinkWorksheet", string.Empty));
            }
            finally
            {
                DeleteSettingsFile(path);
            }
        }

        [Fact]
        public void UnchangedKeyIsNotReverted()
        {
            string path = CreateSettingsPath();
            try
            {
                WriteSettings(path, "K=1\n");
                UiSettings first = UiSettings.Load(path);
                UiSettings second = UiSettings.Load(path);

                second.SetString("K", "2");
                second.Save();
                first.SetString("Other", "x");
                first.Save();

                UiSettings result = UiSettings.Load(path);
                Assert.Equal("2", result.GetString("K", string.Empty));
                Assert.Equal("x", result.GetString("Other", string.Empty));
            }
            finally
            {
                DeleteSettingsFile(path);
            }
        }

        [Fact]
        public void SameKeyLaterSaveWins()
        {
            string path = CreateSettingsPath();
            try
            {
                UiSettings first = UiSettings.Load(path);
                UiSettings second = UiSettings.Load(path);

                second.SetString("K", "b");
                second.Save();
                first.SetString("K", "a");
                first.Save();

                UiSettings result = UiSettings.Load(path);
                Assert.Equal("a", result.GetString("K", string.Empty));
            }
            finally
            {
                DeleteSettingsFile(path);
            }
        }

        [Fact]
        public void InstanceAdoptsTheMergedFile()
        {
            string path = CreateSettingsPath();
            try
            {
                WriteSettings(path, "X=1\n");
                UiSettings first = UiSettings.Load(path);
                UiSettings second = UiSettings.Load(path);

                second.SetString("ApprovedNetworkServers", "srv");
                second.Save();
                first.SetString("LinkWorksheet", "S1");
                first.Save();

                Assert.Equal("srv", first.GetString(
                    "ApprovedNetworkServers", string.Empty));
            }
            finally
            {
                DeleteSettingsFile(path);
            }
        }

        [Fact]
        public void MissingFileIsCreatedOnSave()
        {
            string path = CreateSettingsPath();
            try
            {
                UiSettings settings = UiSettings.Load(path);
                settings.SetString("K", "value");
                settings.Save();

                Assert.True(File.Exists(path));
                UiSettings result = UiSettings.Load(path);
                Assert.Equal("value", result.GetString("K", string.Empty));
            }
            finally
            {
                DeleteSettingsFile(path);
            }
        }

        [SupportedOSPlatform("windows")]
        [Fact]
        public void UnreadableFileAtSaveIsLeftUnchangedThenCanRetry()
        {
            string path = CreateSettingsPath();
            try
            {
                WriteSettings(path, "Existing=kept\n");
                byte[] before = File.ReadAllBytes(path);
                UiSettings settings = UiSettings.Load(path);
                settings.SetString("New", "value");

                using (FileStream heldOpen = new FileStream(
                    path, FileMode.Open, FileAccess.Read, FileShare.Write))
                {
                    settings.Save();
                }

                Assert.Equal(before, File.ReadAllBytes(path));
                settings.Save();

                UiSettings result = UiSettings.Load(path);
                Assert.Equal("kept", result.GetString("Existing", string.Empty));
                Assert.Equal("value", result.GetString("New", string.Empty));
            }
            finally
            {
                DeleteSettingsFile(path);
            }
        }

        [Fact]
        public void ValuesRoundTrip()
        {
            string path = CreateSettingsPath();
            try
            {
                UiSettings settings = UiSettings.Load(path);
                settings.SetString("Equals", "left=right");
                settings.SetString("LineBreak", "first\r\nsecond\nthird\r");
                settings.SetIntList("Widths", new[] { 1, -2, 3 });
                settings.Save();

                UiSettings result = UiSettings.Load(path);
                Assert.Equal("left=right", result.GetString("Equals", string.Empty));
                Assert.Equal(
                    "firstsecondthird",
                    result.GetString("LineBreak", string.Empty));
                Assert.Equal(new[] { 1, -2, 3 }, result.GetIntList("Widths", 3));
            }
            finally
            {
                DeleteSettingsFile(path);
            }
        }

        private static string CreateSettingsPath()
        {
            return Path.Combine(
                Path.GetTempPath(),
                "ExcelScheduleLink.UiSettingsTests_"
                    + Guid.NewGuid().ToString("N") + ".txt");
        }

        private static void WriteSettings(string path, string contents)
        {
            File.WriteAllText(path, contents, Encoding.UTF8);
        }

        private static void DeleteSettingsFile(string path)
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }
}
