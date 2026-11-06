<#
.SYNOPSIS
    Deploys the DEBUG probe manifest so the "ESL Probe" commands appear in
    Revit 2024 (Add-Ins > External Tools).

.DESCRIPTION
    Run this from a repository checkout AFTER install-revit2024.ps1, while
    Revit is closed. It reads the probe template from the checkout, substitutes
    the installed deploy directory, and writes
    %AppData%\Autodesk\Revit\Addins\2024\ExcelScheduleLink.Probe.addin.
    Restart Revit before using the probe commands.

    This is DEBUG tooling only (not part of the production add-in). To hide the
    probe commands again, delete that .addin file.

.PARAMETER AddinsRoot
    Root directory for the Revit 2024 Addins folder. Defaults to
    %APPDATA%\Autodesk\Revit\Addins\2024.

.EXAMPLE
    powershell -ExecutionPolicy Bypass -File .\scripts\deploy-probe-manifest.ps1

.EXAMPLE
    powershell -ExecutionPolicy Bypass -File .\scripts\deploy-probe-manifest.ps1 `
        -AddinsRoot C:\Scratch\Revit\Addins\2024
#>
[CmdletBinding()]
param(
    [string]$AddinsRoot = ""
)

$ErrorActionPreference = "Stop"

if ([string]::IsNullOrWhiteSpace($AddinsRoot)) {
    $appData = [Environment]::GetEnvironmentVariable("APPDATA")
    if ([string]::IsNullOrWhiteSpace($appData)) {
        throw "APPDATA is not available. Supply -AddinsRoot explicitly."
    }
    $AddinsRoot = Join-Path $appData "Autodesk\Revit\Addins\2024"
}

$addins = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($AddinsRoot)
$deployDir = Join-Path $addins "ExcelScheduleLink"
$template = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot `
    "..\src\ExcelScheduleLink.Revit2024\ExcelScheduleLink.Probe.addin.template"))
$installedAssembly = Join-Path $deployDir "ExcelScheduleLink.Revit2024.dll"

if (-not (Test-Path -LiteralPath $template -PathType Leaf)) {
    throw "Probe template not found. Run this script from a repository checkout. Expected: $template"
}
if (-not (Test-Path -LiteralPath $installedAssembly -PathType Leaf)) {
    throw "Installed add-in not found. Run install-revit2024.ps1 first. Expected: $installedAssembly"
}

$content = [IO.File]::ReadAllText($template, [Text.Encoding]::UTF8)
$assemblyPlaceholder = '<Assembly>__ESL_DEPLOY_DIR__\'
if (-not $content.Contains($assemblyPlaceholder)) {
    throw "Probe manifest template does not contain the required Assembly placeholder: $assemblyPlaceholder"
}
$escapedDeployDir = [System.Security.SecurityElement]::Escape($deployDir)
$content = $content.Replace($assemblyPlaceholder, ('<Assembly>' + $escapedDeployDir + '\'))
try {
    $manifestXml = [xml]$content
}
catch {
    throw "Probe manifest XML is invalid; no manifest was written. $($_.Exception.Message)"
}
$expectedAssemblyPrefix = $deployDir + '\'
$assemblyElements = @($manifestXml.SelectNodes("//Assembly"))
if ($assemblyElements.Count -eq 0) {
    throw "Probe manifest contains no Assembly elements."
}
foreach ($assemblyElement in $assemblyElements) {
    if (-not $assemblyElement.InnerText.StartsWith($expectedAssemblyPrefix, [StringComparison]::OrdinalIgnoreCase)) {
        throw "Probe manifest Assembly path is outside the deployment folder: $($assemblyElement.InnerText)"
    }
}

$out = Join-Path $addins "ExcelScheduleLink.Probe.addin"
[IO.File]::WriteAllText($out, $content, (New-Object Text.UTF8Encoding($true)))

Write-Host "[probe] Deployed debug manifest: $out" -ForegroundColor Green
Write-Host "[probe] After Revit restarts, probe commands appear under Add-Ins > External Tools with names starting 'ESL Probe:'." -ForegroundColor Green
Write-Host "[probe] To remove the probe manifest, delete: $out" -ForegroundColor DarkGray
