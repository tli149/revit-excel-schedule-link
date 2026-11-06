using System;
using Xunit;

namespace ExcelScheduleLink.Excel.OpenXml.Tests
{
    public class DeploymentScriptTests
    {
        [Fact]
        public void InstallScriptUsesAnExactCopiedFileListForUnblocking()
        {
            string script = ReadScript("scripts", "install-revit2024.ps1");

            Assert.Contains("$copiedRelativePaths", script);
            Assert.Contains("Unblock-File -LiteralPath $path", script);
            Assert.Contains("$receiptName", script);
            Assert.DoesNotContain("Get-ChildItem -Path $deployDir -Recurse", script);
        }

        [Fact]
        public void InstallScriptPreparesAssemblyManifestBeforeCopyingPackage()
        {
            string script = ReadScript("scripts", "install-revit2024.ps1");

            Assert.Contains(
                "Join-Path $sourceRoot \"ExcelScheduleLink.addin.template\"",
                script);
            Assert.Contains("<Assembly>__ESL_DEPLOY_DIR__\\", script);
            Assert.Contains("$content.Replace($assemblyPlaceholder", script);
            Assert.Contains("SecurityElement]::Escape", script);
            Assert.Contains("[xml]$content", script);
            Assert.Contains("SelectNodes(\"//Assembly\")", script);
            Assert.Contains("StartsWith($expectedAssemblyPrefix", script);
            Assert.DoesNotContain(
                "$content.Replace(\"__ESL_DEPLOY_DIR__\",", script);
            Assert.DoesNotContain("[regex]::Match", script);
            Assert.DoesNotContain("$unresolvedPlaceholder", script);

            int escapeIndex = script.IndexOf(
                "SecurityElement]::Escape", StringComparison.Ordinal);
            int xmlIndex = script.IndexOf(
                "$manifestXml = [xml]$content", StringComparison.Ordinal);
            int assemblyCheckIndex = script.IndexOf(
                "StartsWith($expectedAssemblyPrefix", StringComparison.Ordinal);
            int deployDirectoryIndex = script.IndexOf(
                "New-Item -ItemType Directory -Force -Path $deployDir",
                StringComparison.Ordinal);
            int copyIndex = script.IndexOf("[IO.File]::Copy", StringComparison.Ordinal);
            Assert.True(
                escapeIndex >= 0
                    && xmlIndex > escapeIndex
                    && assemblyCheckIndex > xmlIndex
                    && deployDirectoryIndex > assemblyCheckIndex
                    && copyIndex > assemblyCheckIndex,
                "The Assembly manifest must be validated before deployment or copying.");
        }

        [Fact]
        public void ProbeDeploymentUsesCheckoutTemplateAndInstalledAssembly()
        {
            string script = ReadScript("scripts", "deploy-probe-manifest.ps1");

            Assert.Contains("[string]$AddinsRoot", script);
            Assert.Contains("$PSScriptRoot", script);
            Assert.Contains(
                "src\\ExcelScheduleLink.Revit2024\\ExcelScheduleLink.Probe.addin.template",
                script);
            Assert.Contains("ExcelScheduleLink.Revit2024.dll", script);
            Assert.Contains(
                "Test-Path -LiteralPath $installedAssembly -PathType Leaf", script);
            Assert.Contains("GetUnresolvedProviderPathFromPSPath", script);
            Assert.Contains("<Assembly>__ESL_DEPLOY_DIR__\\", script);
            Assert.Contains("$content.Replace($assemblyPlaceholder", script);
            Assert.Contains("SecurityElement]::Escape", script);
            Assert.Contains("[xml]$content", script);
            Assert.Contains("SelectNodes(\"//Assembly\")", script);
            Assert.Contains("StartsWith($expectedAssemblyPrefix", script);
            Assert.DoesNotContain(
                "$content.Replace(\"__ESL_DEPLOY_DIR__\",", script);
            Assert.DoesNotContain("[regex]::Match", script);
            Assert.DoesNotContain("$unresolvedPlaceholder", script);
            Assert.DoesNotContain(
                "Join-Path $deployDir \"ExcelScheduleLink.Probe.addin.template\"", script);
            Assert.DoesNotContain("N-Dummy", script);
        }

        [Fact]
        public void UninstallScriptUsesReceiptOrAllowlistAndNeverRecursivelyDeletesDeployment()
        {
            string script = ReadScript("scripts", "uninstall-revit2024.ps1");

            Assert.Contains("$receiptName", script);
            Assert.Contains("$knownPackageFiles", script);
            Assert.Contains("Get-RemainingTreeItems", script);
            Assert.Contains("[IO.Directory]::Delete($deployDir, $false)", script);
            Assert.DoesNotContain("Remove-Item", script);
            Assert.DoesNotContain("-Recurse -Force", script);
        }

        [Fact]
        public void BuildCleanupRestrictsTheDeletionHelperAndRejectsReparsePoints()
        {
            string script = ReadScript("scripts", "build.ps1");
            int start = script.IndexOf("function Remove-GeneratedTree", StringComparison.Ordinal);
            int end = script.IndexOf("function Test-ByteSequence", start, StringComparison.Ordinal);
            Assert.True(start >= 0 && end > start);

            string helper = script.Substring(start, end - start);
            Assert.Contains("$script:generatedTreeAllowedRoots", script);
            Assert.Contains("not an exact generated distribution or staging root", helper);
            Assert.Contains("ReparsePoint", helper);
            Assert.DoesNotContain("-Recurse", helper);
        }

        private static string ReadScript(params string[] parts)
        {
            return RepositoryTestHelper.ReadText(parts);
        }
    }
}
