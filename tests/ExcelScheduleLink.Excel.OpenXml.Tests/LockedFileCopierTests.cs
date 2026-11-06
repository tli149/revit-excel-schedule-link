using System;
using System.Collections.Generic;
using System.IO;
using ExcelScheduleLink.Revit2024.Probing;
using Xunit;

namespace ExcelScheduleLink.Excel.OpenXml.Tests
{
    [Collection("WorkbookFileSystem")]
    public class LockedFileCopierTests
    {
        private const int SourceSize = 256 * 1024;
        private const int LockedOffset = 128 * 1024;

        [System.Runtime.Versioning.SupportedOSPlatform("windows")]
        [Fact]
        public void CopyToTemp_MidCopyFailure_RemovesNewPartialCopies()
        {
            string workspace = CreateWorkspace();
            string tempDir = Path.Combine(Path.GetTempPath(), "ExcelScheduleLink");
            string[] filesBefore = GetCopyFiles(tempDir);
            try
            {
                string sourcePath = Path.Combine(workspace, "source.xlsx");
                File.WriteAllBytes(sourcePath, CreateSourceBytes());

                using (FileStream source = new FileStream(
                    sourcePath, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite))
                {
                    source.Lock(LockedOffset, SourceSize - LockedOffset);
                    Assert.Throws<IOException>(() => LockedFileCopier.CopyToTemp(
                        sourcePath, 2, 0, null));
                }

                HashSet<string> baseline = new HashSet<string>(
                    filesBefore, StringComparer.OrdinalIgnoreCase);
                List<string> newFiles = new List<string>();
                foreach (string path in GetCopyFiles(tempDir))
                {
                    if (!baseline.Contains(path))
                    {
                        newFiles.Add(path);
                    }
                }
                Assert.Empty(newFiles);
            }
            finally
            {
                DeleteNewCopyFiles(tempDir, filesBefore);
                DeleteWorkspace(workspace);
            }
        }

        [System.Runtime.Versioning.SupportedOSPlatform("windows")]
        [Fact]
        public void CopyToTemp_MidCopyFailure_IgnoresCleanupLoggerFailure()
        {
            string workspace = CreateWorkspace();
            string tempDir = Path.Combine(Path.GetTempPath(), "ExcelScheduleLink");
            string[] filesBefore = GetCopyFiles(tempDir);
            try
            {
                string sourcePath = Path.Combine(workspace, "source.xlsx");
                File.WriteAllBytes(sourcePath, CreateSourceBytes());
                Action<string> logger = message =>
                {
                    if (message.StartsWith("Deleted temporary copy", StringComparison.Ordinal)
                        || message.StartsWith("Could not delete", StringComparison.Ordinal))
                    {
                        throw new InvalidOperationException("Cleanup logging must not run on failure.");
                    }
                };

                IOException error;
                using (FileStream source = new FileStream(
                    sourcePath, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite))
                {
                    source.Lock(LockedOffset, SourceSize - LockedOffset);
                    error = Assert.Throws<IOException>(() => LockedFileCopier.CopyToTemp(
                        sourcePath, 2, 0, logger));
                }

                Assert.StartsWith(
                    "The temporary copy failed 2 times:",
                    error.Message,
                    StringComparison.Ordinal);
                Assert.IsType<IOException>(error.InnerException);
                HashSet<string> baseline = new HashSet<string>(
                    filesBefore, StringComparer.OrdinalIgnoreCase);
                List<string> newFiles = new List<string>();
                foreach (string path in GetCopyFiles(tempDir))
                {
                    if (!baseline.Contains(path))
                    {
                        newFiles.Add(path);
                    }
                }
                Assert.Empty(newFiles);
            }
            finally
            {
                DeleteNewCopyFiles(tempDir, filesBefore);
                DeleteWorkspace(workspace);
            }
        }

        [Fact]
        public void CopyToTemp_Success_CopiesSourceAndTryDeleteRemovesCopy()
        {
            string workspace = CreateWorkspace();
            string copyPath = null;
            try
            {
                string sourcePath = Path.Combine(workspace, "source.xlsx");
                byte[] sourceBytes = CreateSourceBytes();
                File.WriteAllBytes(sourcePath, sourceBytes);

                copyPath = LockedFileCopier.CopyToTemp(sourcePath, 2, 0, null);
                Assert.Equal(sourceBytes, File.ReadAllBytes(copyPath));
            }
            finally
            {
                LockedFileCopier.TryDelete(copyPath, null);
                DeleteWorkspace(workspace);
            }

            Assert.False(File.Exists(copyPath));
        }

        private static byte[] CreateSourceBytes()
        {
            byte[] bytes = new byte[SourceSize];
            for (int i = 0; i < bytes.Length; i++)
            {
                bytes[i] = (byte)(i % 251);
            }
            return bytes;
        }

        private static string CreateWorkspace()
        {
            string workspace = Path.Combine(
                Path.GetTempPath(), "ExcelScheduleLink.LockedFileCopierTests_"
                    + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(workspace);
            return workspace;
        }

        private static string[] GetCopyFiles(string tempDir)
        {
            if (!Directory.Exists(tempDir))
            {
                return new string[0];
            }
            return Directory.GetFiles(tempDir, "copy_*");
        }

        private static void DeleteNewCopyFiles(string tempDir, string[] filesBefore)
        {
            HashSet<string> baseline = new HashSet<string>(
                filesBefore, StringComparer.OrdinalIgnoreCase);
            foreach (string path in GetCopyFiles(tempDir))
            {
                if (!baseline.Contains(path))
                {
                    LockedFileCopier.TryDelete(path, null);
                }
            }
        }

        private static void DeleteWorkspace(string workspace)
        {
            if (Directory.Exists(workspace))
            {
                Directory.Delete(workspace, true);
            }
        }
    }
}
