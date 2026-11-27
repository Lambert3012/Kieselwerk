<#
.SYNOPSIS
    Inventory of the development environment for ROAD TO VACATION. Read-only - installs nothing.
.DESCRIPTION
    Prints one row per tool: required/recommended/optional, found version, status.
    Status: OK | MISSING | MANUAL (needs a human step, e.g. licence) | OUTDATED
    Exit code 1 if a REQUIRED tool is missing.
#>
$ErrorActionPreference = "SilentlyContinue"
$root = (Resolve-Path (Join-Path $PSScriptRoot "..\..")).Path
$versions = Get-Content (Join-Path $PSScriptRoot "versions.json") -Raw | ConvertFrom-Json
$rows = New-Object System.Collections.Generic.List[object]

function Add-Row($tool, $need, $found, $status, $note) {
    $rows.Add([pscustomobject]@{ Tool = $tool; Need = $need; Found = $found; Status = $status; Note = $note })
}
function Get-Ver($cmd, $argList) {
    $c = Get-Command $cmd -ErrorAction SilentlyContinue | Select-Object -First 1
    if (-not $c) { return $null }
    try { return ((& $c.Source @argList 2>&1) | Select-Object -First 1).ToString().Trim() } catch { return "present" }
}

$v = Get-Ver git @("--version");            Add-Row "Git" "required" $v $(if ($v) { "OK" } else { "MISSING" }) "winget install Git.Git"
$v = Get-Ver git-lfs @("version");          Add-Row "Git LFS" "required" $v $(if ($v) { "OK" } else { "MISSING" }) "bundled with Git for Windows"
$v = Get-Ver python @("--version");         Add-Row "Python 3.11+" "required" $v $(if ($v -match "3\.(1[1-9]|[2-9]\d)") { "OK" } elseif ($v) { "OUTDATED" } else { "MISSING" }) "balancing + validation scripts"
$v = Get-Ver dotnet @("--version");         Add-Row ".NET SDK 8+" "required" $v $(if ($v -match "^(8|9|1\d)\.") { "OK" } else { "MISSING" }) "Core tests without Unity"
$v = Get-Ver code @("--version");           Add-Row "VS Code" "required" $v $(if ($v) { "OK" } else { "MISSING" }) "winget install Microsoft.VisualStudioCode"
$ext = (& code --list-extensions 2>$null) -join ","
foreach ($e in "visualstudiotoolsforunity.vstuc", "ms-dotnettools.csdevkit", "ms-dotnettools.csharp") {
    Add-Row "  ext $e" "required" $(if ($ext -match [regex]::Escape($e)) { "installed" } else { "" }) $(if ($ext -match [regex]::Escape($e)) { "OK" } else { "MISSING" }) "code --install-extension $e"
}
$hub = Get-AppxPackage *UnityHub* | Select-Object -First 1
if (-not $hub) { $hubExe = Test-Path "C:\Program Files\Unity Hub\Unity Hub.exe" }
Add-Row "Unity Hub" "required" $(if ($hub) { $hub.Version } elseif ($hubExe) { "installed" } else { "" }) $(if ($hub -or $hubExe) { "OK" } else { "MISSING" }) "winget install Unity.UnityHub (needs admin)"
$editor = Join-Path $versions.unity.installRoot "$($versions.unity.editorVersion)\Editor\Unity.exe"
Add-Row "Unity $($versions.unity.editorVersion)" "required" $(if (Test-Path $editor) { (Get-Item $editor).VersionInfo.ProductVersion } else { "" }) $(if (Test-Path $editor) { "OK" } else { "MISSING" }) "tools\setup\install_unity_editor.ps1"
$il2cpp = Join-Path $versions.unity.installRoot "$($versions.unity.editorVersion)\Editor\Data\PlaybackEngines\windowsstandalonesupport\Variations"
Add-Row "  Windows Mono build" "required" "" $(if (Test-Path $il2cpp) { "OK" } else { "MISSING" }) "part of the editor installer"
Add-Row "  Windows IL2CPP build" "recommended" "" $(if (Get-ChildItem $il2cpp -Filter "*il2cpp*" -ErrorAction SilentlyContinue) { "OK" } else { "MISSING" }) "release builds; needs VS C++ workload"
$lic = Test-Path "C:\ProgramData\Unity\Unity_lic.ulf"
$licUser = Get-ChildItem "$env:LOCALAPPDATA\Unity\licenses" -ErrorAction SilentlyContinue
Add-Row "Unity licence" "required" $(if ($lic -or $licUser) { "found" } else { "" }) $(if ($lic -or $licUser) { "OK" } else { "MANUAL" }) "Unity Hub > sign in > Licences > Add > Personal"
$vs = & "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe" -latest -property displayName 2>$null
$cpp = & "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe" -latest -requires Microsoft.VisualStudio.Workload.NativeDesktop -property installationVersion 2>$null
Add-Row "VS C++ workload" "recommended" $vs $(if ($cpp) { "OK" } else { "MISSING" }) "only for IL2CPP builds"
$v = Get-Ver blender @("--version")
if (-not $v -and (Test-Path "C:\Program Files\Blender Foundation")) { $v = (Get-ChildItem "C:\Program Files\Blender Foundation" | Select-Object -First 1).Name }
Add-Row "Blender" "recommended" $v $(if ($v) { "OK" } else { "MISSING" }) "winget install BlenderFoundation.Blender"
$aud = Test-Path "C:\Program Files\Audacity\Audacity.exe"
Add-Row "Audacity" "recommended" $(if ($aud) { "installed" } else { "" }) $(if ($aud) { "OK" } else { "MISSING" }) "winget install Audacity.Audacity"
$ghd = Test-Path "$env:LOCALAPPDATA\GitHubDesktop\GitHubDesktop.exe"
Add-Row "GitHub Desktop" "optional" $(if ($ghd) { "installed" } else { "" }) $(if ($ghd) { "OK" } else { "MISSING" }) "winget install GitHub.GitHubDesktop"
$v = Get-Ver gh @("--version");             Add-Row "GitHub CLI" "optional" $v $(if ($v) { "OK" } else { "MISSING" }) "winget install GitHub.cli"
$v = Get-Ver codex @("--version");          Add-Row "Codex CLI" "required (team)" $v $(if ($v) { "OK" } else { "MISSING" }) "npm i -g @openai/codex"
$v = Get-Ver claude @("--version");         Add-Row "Claude Code" "optional" $v $(if ($v) { "OK" } else { "MISSING" }) "claude.ai/code"
$v = Get-Ver unity @("--version");          Add-Row "Unity CLI" "recommended" $v $(if ($v) { "OK" } else { "MANUAL" }) "irm https://unity.com/install.ps1 | iex  (agent MCP bridge)"

$rows | Format-Table -AutoSize | Out-String -Width 200 | Write-Host
$disk = Get-CimInstance Win32_LogicalDisk -Filter "DeviceID='C:'"
Write-Host ("Free disk C: {0:N0} GB (Unity + Library need ~25 GB)" -f ($disk.FreeSpace / 1GB))
if ($rows | Where-Object { $_.Need -eq "required" -and $_.Status -eq "MISSING" }) { exit 1 } else { exit 0 }
