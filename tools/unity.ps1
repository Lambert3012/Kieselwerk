<#
.SYNOPSIS
    All Unity batch jobs for Kieselwerk in one place. Runs without a window (no focus steal). The editor must be CLOSED.

.EXAMPLE
    powershell -ExecutionPolicy Bypass -File tools\unity.ps1 test            # dotnet core tests + Unity EditMode + PlayMode
    powershell -ExecutionPolicy Bypass -File tools\unity.ps1 scene           # rebuild Assets/_Game/Scenes/Kieselwerk.unity
    powershell -ExecutionPolicy Bypass -File tools\unity.ps1 evidence        # screenshots -> docs/screenshots/unity-*.png (uses the GPU)
    powershell -ExecutionPolicy Bypass -File tools\unity.ps1 build           # Windows build -> Builds/Windows + copy to C:\Projekte\Kieselwerk-Spiel
    powershell -ExecutionPolicy Bypass -File tools\unity.ps1 all             # scene, test, evidence, build
#>
param([Parameter(Mandatory = $true)][ValidateSet("test", "scene", "evidence", "build", "compile", "all")] [string]$Job,
      [string]$Filter = "")   # evidence only: one test, e.g. -Filter CaptureTreeAndBelts
$ErrorActionPreference = "Continue"
$root = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path
$versions = Get-Content (Join-Path $root "tools\setup\versions.json") -Raw | ConvertFrom-Json
$exe = Join-Path $versions.unity.installRoot "$($versions.unity.editorVersion)\Editor\Unity.exe"
New-Item -ItemType Directory -Force (Join-Path $root "Logs"), (Join-Path $root "TestResults") | Out-Null
$failed = $false
$env:KW_MUTE = "1"   # child Unity processes: never play sound (BatchMute.cs)

function Invoke-Unity([string]$name, [string[]]$extra, [switch]$Gpu) {
    $log = Join-Path $root "Logs\$name.log"
    $uargs = @("-batchmode", "-projectPath", "`"$root`"", "-logFile", "`"$log`"")
    if (-not $Gpu) { $uargs += "-nographics" }
    $uargs += $extra
    Write-Host "==> unity $name" -ForegroundColor Cyan
    $p = Start-Process -FilePath $exe -ArgumentList $uargs -Wait -PassThru -WindowStyle Hidden
    python -I (Join-Path $root "tools\parse_unity_log.py") $log | Out-Host
    return $p.ExitCode
}

function Run-Tests {
    Write-Host "==> dotnet core tests" -ForegroundColor Cyan
    dotnet test (Join-Path $root "dotnet\KW.Core.Tests") --nologo -v q | Out-Host
    if ($LASTEXITCODE -ne 0) { $script:failed = $true }
    foreach ($mode in "EditMode", "PlayMode") {
        $xml = Join-Path $root "TestResults\unity_$mode.xml"
        $code = Invoke-Unity "tests_$mode" @("-runTests", "-testPlatform", $mode, "-testCategory", "!Evidence", "-testResults", "`"$xml`"")
        if (Test-Path $xml) { Select-String -Path $xml -Pattern '<test-run[^>]*' | ForEach-Object { $_.Matches[0].Value } | Out-Host }
        if ($code -ne 0) { $script:failed = $true }
    }
}

if ($Job -in "compile") {
    if ((Invoke-Unity "compile" @("-quit")) -ne 0) { $failed = $true }
}
if ($Job -in "scene", "all") {
    if ((Invoke-Unity "build_scene" @("-executeMethod", "KW.EditorTools.SliceBuilder.BuildBatch")) -ne 0) { $failed = $true }
}
if ($Job -in "test", "all") { Run-Tests }
if ($Job -in "evidence", "all") {
    $xml = Join-Path $root "TestResults\unity_evidence.xml"
    $eargs = @("-runTests", "-testPlatform", "PlayMode", "-testCategory", "Evidence", "-testResults", "`"$xml`"")
    if ($Filter) { $eargs += @("-testFilter", $Filter) }
    $code = Invoke-Unity "evidence" $eargs -Gpu
    Select-String -Path (Join-Path $root "Logs\evidence.log") -Pattern "\[KW Evidence\]" | ForEach-Object { $_.Line } | Out-Host
    if ($code -ne 0) { $failed = $true }
}
if ($Job -in "build", "all") {
    if ((Invoke-Unity "build_windows" @("-executeMethod", "KW.EditorTools.BuildScript.BuildWindows")) -ne 0) { $failed = $true }
    else {
        $dst = "C:\Projekte\Kieselwerk-Spiel\Unity-VerticalSlice"
        if (Test-Path $dst) { Remove-Item $dst -Recurse -Force }
        Copy-Item (Join-Path $root "Builds\Windows") $dst -Recurse
        Write-Host "copied build to $dst"
    }
}
if ($failed) { Write-Host "FAILED" -ForegroundColor Red; exit 1 } else { Write-Host "OK" -ForegroundColor Green; exit 0 }
