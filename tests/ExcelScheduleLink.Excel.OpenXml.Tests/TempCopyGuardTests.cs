using System;
using System.IO;
using ExcelScheduleLink.Contracts;
using ExcelScheduleLink.Excel.OpenXml.Internal;
using Xunit;

namespace ExcelScheduleLink.Excel.OpenXml.Tests
{
    [Collection("WorkbookFileSystem")]
    public class TempCopyGuardTests
    {
        private const int SourceSize = 256 * 1024;
        private const int LockedOffset = 128 * 1024;

        [Fact]
        public void Create_Success_CopiesSourceAndDisposeRemovesCopyAndDirectory()
        {
            string workspace = CreateWorkspace();
            try
            {
                string sourcePath = Path.Combine(workspace, "source.xlsx");
                string tempDir = Path.Combine(workspace, "copy-folder");
                byte[] sourceBytes = CreateSourceBytes();
                File.WriteAllBytes(sourcePath, sourceBytes);
                long sourceLastWriteUtcTicks = File.GetLastWriteTimeUtc(sourcePath).Ticks;

                string copyPath;
                using (TempCopyGuard guard = TempCopyGuard.Create(
                    sourcePath, 2, 0, tempDir))
                {
                    copyPath = guard.CopyPath;
                    string tempDirPrefix = Path.GetFullPath(tempDir).TrimEnd(
                        Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                        + Path.DirectorySeparatorChar;
                    Assert.StartsWith(
                        tempDirPrefix, copyPath, StringComparison.OrdinalIgnoreCase);
                    Assert.Equal(sourceBytes, File.ReadAllBytes(copyPath));
                    Assert.Equal(sourceLastWriteUtcTicks, guard.SourceLastWriteUtcTicks);
                }

                Assert.False(File.Exists(copyPath));
                Assert.False(Directory.Exists(tempDir));
            }
            finally
            {
                DeleteWorkspace(workspace);
            }
        }

        [System.Runtime.Versioning.SupportedOSPlatform("windows")]
        [Fact]
        public void Create_MidCopyFailure_RemovesPartialCopyAndDirectory()
        {
            string workspace = CreateWorkspace();
            try
            {
                string sourcePath = Path.Combine(workspace, "source.xlsx");
                string tempDir = Path.Combine(workspace, "copy-folder");
                File.WriteAllBytes(sourcePath, CreateSourceBytes());

                ExcelReadException error;
                // FileStream.Lock blocks reads by another handle on Windows, the
                // only platform this solution builds for.
                using (FileStream source = new FileStream(
                    sourcePath, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite))
                {
                    source.Lock(LockedOffset, SourceSize - LockedOffset);
                    error = Assert.Throws<ExcelReadException>(() => TempCopyGuard.Create(
                        sourcePath, 2, 0, tempDir));
                }

                Assert.IsType<IOException>(error.InnerException);
                Assert.False(Directory.Exists(tempDir));
            }
            finally
            {
                DeleteWorkspace(workspace);
            }
        }

        [System.Runtime.Versioning.SupportedOSPlatform("windows")]
        [Fact]
        public void Create_MidCopyFailure_LeavesUnrelatedFileAndDirectory()
        {
            string workspace = CreateWorkspace();
            try
            {
                string sourcePath = Path.Combine(workspace, "source.xlsx");
                string tempDir = Path.Combine(workspace, "copy-folder");
                string unrelatedPath = Path.Combine(tempDir, "unrelated.bin");
                byte[] unrelatedBytes = new byte[] { 11, 22, 33, 44 };
                File.WriteAllBytes(sourcePath, CreateSourceBytes());
                Directory.CreateDirectory(tempDir);
                File.WriteAllBytes(unrelatedPath, unrelatedBytes);

                ExcelReadException error;
                // FileStream.Lock blocks reads by another handle on Windows, the
                // only platform this solution builds for.
                using (FileStream source = new FileStream(
                    sourcePath, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite))
                {
                    source.Lock(LockedOffset, SourceSize - LockedOffset);
                    error = Assert.Throws<ExcelReadException>(() => TempCopyGuard.Create(
                        sourcePath, 2, 0, tempDir));
                }

                Assert.IsType<IOException>(error.InnerException);
                Assert.True(Directory.Exists(tempDir));
                Assert.Equal(unrelatedBytes, File.ReadAllBytes(unrelatedPath));
                string[] remainingFiles = Directory.GetFiles(tempDir);
                Assert.Single(remainingFiles);
                Assert.Equal(unrelatedPath, remainingFiles[0]);
            }
            finally
            {
                DeleteWorkspace(workspace);
            }
        }

        [Fact]
        public void Create_ValidationFailure_DoesNotCreateTempDirectory()
        {
            string workspace = CreateWorkspace();
            try
            {
                string missingSourcePath = Path.Combine(workspace, "missing.xlsx");
                string tempDir = Path.Combine(workspace, "copy-folder");

                Assert.Throws<ExcelReadException>(() => TempCopyGuard.Create(
                    missingSourcePath, 2, 0, tempDir));

                Assert.False(Directory.Exists(tempDir));
            }
            finally
            {
                DeleteWorkspace(workspace);
            }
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
                Path.GetTempPath(), "ExcelScheduleLink.TempCopyGuardTests_"
                    + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(workspace);
            return workspace;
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
