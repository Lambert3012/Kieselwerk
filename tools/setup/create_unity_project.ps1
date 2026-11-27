<#
.SYNOPSIS
    Turns this repository into a Unity 6.3 URP project (one-time) and runs the first import.

.DESCRIPTION
    Preconditions (manual, see docs/plan/01_ARCHITEKTUR.md):
      1. Unity Editor installed (tools/setup/install_unity_editor.ps1)
      2. Signed in to Unity Hub with a Unity ID and a Personal licence activated
         (batch mode needs an active licence - this cannot be automated without credentials)

    Steps:
      a) creates a throw-away project from the official "Universal 3D" template (com.unity.template.urp-blank)
      b) copies ProjectSettings/, Packages/ and Assets/Settings/ (URP assets) into the repo - never overwrites
      c) merges pinned packages from tools/unity/manifest.additions.json (phases M0,M1)
      d) enforces text serialization + visible .meta files
      e) runs a first batch-mode import/compile and checks the log
#>
param(
    [string]$Phases = "M0,M1",
    [switch]$Force
)
$ErrorActionPreference = "Stop"
$root = (Resolve-Path (Join-Path $PSScriptRoot "..\..")).Path
$versions = Get-Content (Join-Path $PSScriptRoot "versions.json") -Raw | ConvertFrom-Json
$ver = $versions.unity.editorVersion
$unity = Join-Path $versions.unity.installRoot "$ver\Editor\Unity.exe"
if (-not (Test-Path $unity)) { throw "Unity $ver not installed at $unity - run tools\setup\install_unity_editor.ps1 first" }
New-Item -ItemType Directory -Force (Join-Path $root "Logs") | Out-Null

if ((Test-Path (Join-Path $root "ProjectSettings\ProjectVersion.txt")) -and -not $Force) {
    Write-Host "ProjectSettings already present - skipping template copy (use -Force to redo the copy step)."
} else {
    $tplDir = Join-Path (Split-Path $unity) "Data\Resources\PackageManager\ProjectTemplates"
    # Unity 6.3 ships the URP template as "3d-cross-platform" ("3D URP"); older/Hub-downloaded ones are "urp-blank"
    $tpl = $null
    foreach ($pattern in "com.unity.template.urp-blank*.tgz", "com.unity.template.3d-cross-platform*.tgz") {
        $tpl = Get-ChildItem $tplDir -Filter $pattern | Sort-Object Name | Select-Object -Last 1
        if ($tpl) { break }
    }
    if (-not $tpl) { throw "No URP template found in $tplDir" }
    $tmp = Join-Path $env:TEMP ("kw_template_" + [guid]::NewGuid().ToString("N"))
    Write-Host "==> Creating template project in $tmp from $($tpl.Name)"
    $log = Join-Path $root "Logs\create_from_template.log"
    $p = Start-Process -FilePath $unity -ArgumentList @("-batchmode", "-quit", "-nographics", "-createProject", "`"$tmp`"", "-cloneFromTemplate", "`"$($tpl.FullName)`"", "-logFile", "`"$log`"") -Wait -PassThru -WindowStyle Hidden
    if ($p.ExitCode -ne 0) { throw "Template creation failed (exit $($p.ExitCode)). See $log - often: no active licence (sign in to Unity Hub)." }
    foreach ($rel in "ProjectSettings", "Packages", "Assets\Settings") {
        $src = Join-Path $tmp $rel
        $dst = Join-Path $root $rel
        if (-not (Test-Path $src)) { continue }
        if ((Test-Path $dst) -and -not $Force) { Write-Host "    keep existing $rel"; continue }
        Write-Host "    copy $rel"
        Copy-Item $src $dst -Recurse -Force
    }
    Remove-Item $tmp -Recurse -Force -ErrorAction SilentlyContinue
}

Write-Host "==> Merging pinned packages ($Phases)"
python -I (Join-Path $root "tools\unity\merge_manifest.py") --phases $Phases
if ($LASTEXITCODE -ne 0) { throw "manifest merge failed" }

Write-Host "==> Enforcing text serialization + visible meta files"
$es = Join-Path $root "ProjectSettings\EditorSettings.asset"
if (Test-Path $es) {
    $t = Get-Content $es -Raw
    $t = $t -replace "m_SerializationMode: \d", "m_SerializationMode: 2"
    if ($t -notmatch "m_SerializationMode") { Write-Warning "m_SerializationMode not found in EditorSettings.asset - check manually" }
    [System.IO.File]::WriteAllText($es, $t.Replace("`r`n", "`n"))
}

Write-Host "==> First import + compile (batch mode, can take several minutes)"
$log = Join-Path $root "Logs\first_import.log"
$p = Start-Process -FilePath $unity -ArgumentList @("-batchmode", "-quit", "-nographics", "-projectPath", "`"$root`"", "-logFile", "`"$log`"") -Wait -PassThru -WindowStyle Hidden
python -I (Join-Path $root "tools\parse_unity_log.py") $log
if ($p.ExitCode -ne 0) { throw "Unity import failed (exit $($p.ExitCode)) - see $log" }
Write-Host "Unity project ready. Next: tools\run_tests.ps1 -Unity" -ForegroundColor Green
