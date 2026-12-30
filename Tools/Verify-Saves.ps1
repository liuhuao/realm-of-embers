[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Player,
    [Parameter(Mandatory)][string]$Snapshots
)

$ErrorActionPreference = 'Stop'
$exe = (Resolve-Path -LiteralPath $Player).Path
$source = (Resolve-Path -LiteralPath $Snapshots).Path
$root = Join-Path $PSScriptRoot "..\Logs\reload-$(Get-Date -Format 'yyyyMMdd-HHmmss-fffffff')"
Write-Output "Logs: $root"

function Test-AdventureReload([string]$Case, [string]$Stage, [string]$Fault) {
    $work = Join-Path $root $Case
    $folder = (New-Item -ItemType Directory -Path "$work\PlayChecks\Resume").FullName
    $file = Join-Path $folder 'journey.json'
    $log = Join-Path $work 'player.log'
    $snapshot = if ($Case -eq 'Ground') { $Case } else { $Stage }
    $expected = [IO.File]::ReadAllText((Join-Path $source "$snapshot.json"))
    $content = $expected
    $flags = '-batchmode -emberCheck -resumeCheck'
    if ($Fault -eq 'blocked') {
        New-Item -ItemType Directory -Path "$file.tmp" | Out-Null
        $flags += ' -blockedSave'
    } elseif ($Fault -eq 'backup') {
        [IO.File]::WriteAllText("$file.bak",$expected)
        $content = '{'
        $flags += ' -backup'
    } elseif ($Fault) {
        $flags += ' -invalidSave'
        if ($Fault -eq 'future') {
            $content = $expected.Replace('"version": 1','"version": 99')
            [IO.File]::WriteAllText("$file.bak",$expected)
        } elseif ($Fault -eq 'spent') {
            $content = $expected.Replace('"ember": "spent"','"ember": "held"')
        } elseif ($Fault -eq 'duplicate') {
            $content = $expected.Replace('"Starblade"','"Starblade", "Starblade"')
        } else {
            $content = '{'
            [IO.File]::WriteAllText("$file.bak",'{')
        }
        if ($content -eq $expected) { throw "Fault injection failed: $Case" }
    }
    [IO.File]::WriteAllText($file,$content)
    $job = Start-Process -FilePath $exe -WindowStyle Hidden -WorkingDirectory $work -PassThru -Wait `
        -ArgumentList "$flags -logFile `"$log`""
    if ($job.ExitCode -ne 0 -or !(Select-String -LiteralPath $log -Pattern '^TRIAL EXIT 0 errors=0 ' -Quiet)) {
        throw "Reload failed ($($job.ExitCode)). See $log"
    }
    if ($Fault -and $Fault -ne 'backup') {
        if ([IO.File]::ReadAllText($file) -cne $content) { throw "Invalid save overwritten: $Case" }
    } else {
        if (!(Select-String -LiteralPath $log -Pattern "^RESUME $Stage " -Quiet)) { throw "Wrong stage: $Case" }
        # The complete case also refreshes the woods after checking the restored loadout.
        $copy = if ($Stage -eq 'Complete') { "$file.bak" } else { $file }
        if ([IO.File]::ReadAllText($copy) -cne $expected) { throw "Round trip changed: $Case" }
        if ($Fault -eq 'backup' -and [IO.File]::ReadAllText("$file.bak") -cne $expected) {
            throw 'Recovery replaced the valid backup'
        }
    }
    Write-Output "RELOAD OK $Case"
}

Test-AdventureReload 'Ground' 'Seeking'
foreach ($stage in 'Seeking','Carrying','Returned','Repaired','Forged','Complete') {
    Test-AdventureReload $stage $stage
}
foreach ($fault in 'backup','future','spent','duplicate','broken','blocked') {
    Test-AdventureReload $fault 'Repaired' $fault
}
