[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [string]$UnityEditor,
    [string]$ProjectPath = (Get-Location).Path
)

$ErrorActionPreference = 'Stop'
$project = (Resolve-Path -LiteralPath $ProjectPath).Path
$editor = Get-Item -LiteralPath $UnityEditor
$versionFile = Join-Path $project 'ProjectSettings/ProjectVersion.txt'
$versionLine = Select-String -LiteralPath $versionFile -Pattern '^m_EditorVersion: (\S+)$'
if (-not $versionLine) { throw "Missing m_EditorVersion in $versionFile" }
$expectedVersion = $versionLine.Matches[0].Groups[1].Value
if ($editor.VersionInfo.ProductVersion.Split('_')[0] -ne $expectedVersion) {
    throw "This project requires Unity $expectedVersion. Check the editor at $($editor.FullName)."
}

$runDirectory = Join-Path $project "Logs/embercheck-$(Get-Date -Format 'yyyyMMdd-HHmmss-fffffff')"
New-Item -ItemType Directory -Path $runDirectory | Out-Null
$buildLog = Join-Path $runDirectory 'build.log'
$playerLog = Join-Path $runDirectory 'player.log'
Write-Output "Logs: $runDirectory"

$buildArgs = @('-batchmode', '-nographics', '-quit', '-projectPath', "`"$project`"",
    '-executeMethod', 'Ember.Editor.Outpost.Package', '-logFile', "`"$buildLog`"")
$build = Start-Process -FilePath $editor.FullName -ArgumentList $buildArgs -WindowStyle Hidden -PassThru -Wait
if ($build.ExitCode -ne 0 -or
    -not (Select-String -LiteralPath $buildLog -Pattern '^OUTPOST VERIFIED\b' -Quiet) -or
    -not (Select-String -LiteralPath $buildLog -Pattern '^WINDOWS BUILD PASSED\b' -Quiet)) {
    throw "Unity build failed or did not complete (exit $($build.ExitCode)). See $buildLog"
}
Select-String -LiteralPath $buildLog -Pattern '^OUTPOST VERIFIED\b', '^WINDOWS BUILD PASSED\b' | ForEach-Object Line

$player = Join-Path $project 'Builds/EmberRealm/EmberRealm.exe'
$playerArgs = @('-batchmode', '-emberCheck', '-logFile', "`"$playerLog`"")
$trial = Start-Process -FilePath $player -WorkingDirectory (Split-Path -Parent $player) `
    -ArgumentList $playerArgs -WindowStyle Hidden -PassThru
if (-not $trial.WaitForExit(100000)) {
    Stop-Process -InputObject $trial
    throw "EmberRealm did not exit after 100 seconds. See $playerLog"
}
if ($trial.ExitCode -ne 0 -or
    -not (Select-String -LiteralPath $playerLog -Pattern '^TRIAL EXIT 0 errors=0 frames=[1-9][0-9]*\b' -Quiet)) {
    throw "EmberRealm playtest failed or did not complete (exit $($trial.ExitCode)). See $playerLog"
}
Select-String -LiteralPath $playerLog -Pattern '^TRIAL (OK|EXIT) ' | ForEach-Object Line
Write-Output "Windows player: $player"
