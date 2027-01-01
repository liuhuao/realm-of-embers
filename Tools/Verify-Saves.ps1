[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Player,
    [Parameter(Mandatory)][string]$Snapshots,
    [string]$LegacySnapshots,
    [string]$TradeSnapshots,
    [string]$ExpeditionSnapshots,
    [string]$MerchantSnapshots,
    [string]$MerchantFocusSnapshots,
    [string]$GatherSnapshots,
    [ValidateSet('hunter','miner','woodcutter','fisher','farmer','cook','alchemist','tailor','jeweler','architect','trainer')][string]$GatherCareer = 'hunter'
)

$ErrorActionPreference = 'Stop'
$exe = (Resolve-Path -LiteralPath $Player).Path
$source = (Resolve-Path -LiteralPath $Snapshots).Path
$root = Join-Path $PSScriptRoot "..\Logs\reload-$(Get-Date -Format 'yyyyMMdd-HHmmss-fffffff')"
Write-Output "Logs: $root"

function Remove-MerchantFields($Trades) {
    foreach ($added in 'merchant','leather','marketCost') { $Trades.PSObject.Properties.Remove($added) }
    $Trades.smith.PSObject.Properties.Remove('toolsOrder')
    $Trades.adventurer.PSObject.Properties.Remove('toolsOrder')
}

function Remove-NewTradeFields($Trades, [int]$Version) {
    if ($Version -lt 11) {
        $Trades.PSObject.Properties.Remove('activeSecond')
        foreach ($career in @($Trades.adventurer,$Trades.smith,$Trades.merchant)+@($Trades.gathering)) {
            if ($career) {
                foreach ($field in 'contracts','waivedPreparations','contract','waivedPreparation') {
                    $career.PSObject.Properties.Remove($field)
                }
            }
        }
    }
    if ($Version -lt 9) { $Trades.PSObject.Properties.Remove('haulReadyMs') }
    if ($Version -eq 8) { $Trades.gathering = @($Trades.gathering | Select-Object -First 9) }
    if ($Version -eq 7) { $Trades.gathering = @($Trades.gathering | Select-Object -First 7) }
    if ($Version -lt 8) {
        foreach ($career in @($Trades.adventurer,$Trades.smith,$Trades.merchant)+@($Trades.gathering)) {
            if ($career) { $career.PSObject.Properties.Remove('operation') }
        }
    }
    if ($Version -lt 6) { $Trades.PSObject.Properties.Remove('gathering') }
    if ($Version -lt 5) { Remove-MerchantFields $Trades }
    if ($Version -lt 7) {
        $Trades.PSObject.Properties.Remove('cropReadyMs')
        if ($Version -eq 6) { $Trades.gathering = @($Trades.gathering | Select-Object -First 4) }
    }
}

function Test-AdventureReload([string]$Case, [string]$Stage, [string]$Fault, [string]$Snapshot = $Stage) {
    $work = Join-Path $root $Case
    $folder = (New-Item -ItemType Directory -Path "$work\PlayChecks\Resume").FullName
    $file = Join-Path $folder 'journey.json'
    $log = Join-Path $work 'player.log'
    $legacy = $Case.StartsWith('Legacy')
    $folderIn = if ($legacy) { (Resolve-Path -LiteralPath $LegacySnapshots).Path }
        elseif ($Case.StartsWith('Mission')) { (Resolve-Path -LiteralPath $ExpeditionSnapshots).Path }
        elseif ($Case.StartsWith('MerchantFocus')) { (Resolve-Path -LiteralPath $MerchantFocusSnapshots).Path }
        elseif ($Case.StartsWith('Merchant')) { (Resolve-Path -LiteralPath $MerchantSnapshots).Path }
        elseif ($Case.StartsWith('Gather')) { (Resolve-Path -LiteralPath $GatherSnapshots).Path }
        elseif ($Stage -eq 'Offer') { (Resolve-Path -LiteralPath $TradeSnapshots).Path }
        else { $source }
    $expected = [IO.File]::ReadAllText((Join-Path $folderIn "$Snapshot.json"))
    $original = $expected | ConvertFrom-Json
    $content = $expected
    $flags = '-batchmode -emberCheck -resumeCheck'
    if ($Case -eq 'TradeRedeem') { $flags += ' -tradeRedeem' }
    if ($Case -eq 'MissionRedeem') { $flags += ' -missionRedeem' }
    if ($Case -eq 'MerchantRedeem') { $flags += ' -merchantRedeem' }
    if ($Case -eq 'MerchantFocusRedeem') { $flags += ' -merchantFocusRedeem' }
    if ($Case -eq 'GatherRedeem') { $flags += " -gatherRedeem -$GatherCareer" }
    if ($Case -eq 'GatherOperationResume') { $flags += " -workshopResume -$GatherCareer" }
    if ($Case -in 'GatherHaulAway','GatherHaulReady') {
        $flags += ' -haulResume -trainer'
        if ($Case -eq 'GatherHaulReady') { $flags += ' -haulReady' }
    }
    if ($Case -in 'GatherCropGrowing','GatherCropRipe') {
        $flags += ' -cropResume -farmer'
        if ($Case -eq 'GatherCropRipe') { $flags += ' -cropRipe' }
    }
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
            $content = $expected.Replace('"version": '+$original.version,'"version": 99')
            [IO.File]::WriteAllText("$file.bak",$expected)
        } elseif ($Fault -eq 'spent') {
            $content = $expected.Replace('"ember": "spent"','"ember": "held"')
        } elseif ($Fault -eq 'duplicate') {
            $content = $expected.Replace('"Starblade"','"Starblade", "Starblade"')
        } elseif ($Fault -eq 'early') {
            $content = $expected.Replace('"activeBounty": "None"','"activeBounty": "Road"')
        } elseif ($Fault -eq 'forgedRank') {
            $content = $expected.Replace('"delivered": []','"delivered": ["Throne"]')
        } elseif ($Fault -eq 'repeatMark') {
            $content = $expected.Replace('"marked": [','"marked": ["' + $original.marked[0] + '",')
        } elseif ($Fault -eq 'unknown') {
            $content = $expected.Replace('"activeBounty": "Road"','"activeBounty": "Unknown"')
        } elseif ($Fault -eq 'paidActive') {
            $content = $expected.Replace('"activeBounty": "None"','"activeBounty": "Road"')
        } elseif ($Fault -eq 'badFocus') {
            $content = $expected.Replace('"active": 1','"active": 9')
        } elseif ($Fault -eq 'badClaim') {
            $content = $expected.Replace('"used": 2','"used": 1')
        } elseif ($Fault -eq 'badProgress') {
            $content = $expected.Replace('"steps": 1','"steps": 9')
        } elseif ($Fault -eq 'earlyArrival') {
            $content = $expected.Replace('"state": 1','"state": 2')
        } elseif ($Fault -eq 'falseSupport') {
            $content = $expected.Replace('"supported": false','"supported": true')
        } elseif ($Fault -eq 'doubleEmber') {
            $content = $expected.Replace('"ember": "guild"','"ember": "held"')
        } elseif ($Fault -eq 'badHeat') {
            $content = $expected.Replace('"inspection": 1','"inspection": 4')
        } elseif ($Fault -eq 'prematureEnd') {
            $content = $expected.Replace('"smithEnding": false','"smithEnding": true')
        } elseif ($Fault -eq 'freeStock') {
            $content = $expected.Replace('"marketCost": 8','"marketCost": 0')
        } elseif ($Fault -eq 'wrongCareer') {
            $content = $expected.Replace('"trade": 4','"trade": 5')
        } elseif ($Fault -eq 'futurePlanting') {
            $original.trades.cropReadyMs += 20000
            $content = $original | ConvertTo-Json -Depth 8
        } elseif ($Fault -eq 'cropAfterPacking') {
            $original.trades.cropReadyMs = 20000
            $content = $original | ConvertTo-Json -Depth 8
        } elseif ($Fault -eq 'missingGathering') {
            $original.trades.PSObject.Properties.Remove('gathering')
            $content = $original | ConvertTo-Json -Depth 8
        } elseif ($Fault -eq 'badOperation') {
            $content = $expected.Replace('"operation": 1','"operation": 2')
        } elseif ($Fault -eq 'badHaul') {
            $original.trades.haulReadyMs += 18000
            $content = $original | ConvertTo-Json -Depth 8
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
        # A refresh or payment writes another snapshot after the first round trip.
        $payment = $Case.StartsWith('Ready')
        $copy = if ($payment -or $Case -in 'TradeRedeem','MissionRedeem','MerchantRedeem','GatherRedeem','GatherCropGrowing',
            'GatherCropRipe','GatherOperationResume','GatherHaulAway','GatherHaulReady' -or ($Stage -eq 'Complete' -and $original.area -ne 'Village')) {
            "$file.bak"
        } else { $file }
        if ($Case -eq 'TradeRedeem') {
            $reference = [IO.File]::ReadAllText((Join-Path $folderIn 'HandedIn.json')) | ConvertFrom-Json
            $paid = [IO.File]::ReadAllText($file) | ConvertFrom-Json
            Remove-NewTradeFields $paid.trades $reference.version
            if (!(Select-String -LiteralPath $log -Pattern '^TRIAL OK trade payment after reload' -Quiet) -or
                ($paid.trades | ConvertTo-Json -Depth 8) -cne ($reference.trades | ConvertTo-Json -Depth 8)) {
                throw 'Trade payout differs across restart'
            }
        }
        if ($Case -eq 'MissionRedeem') {
            $paid = [IO.File]::ReadAllText($file) | ConvertFrom-Json
            if (!(Select-String -LiteralPath $log -Pattern '^TRIAL OK support paid once after reload' -Quiet) -or
                $paid.stage -ne 'Returned' -or $paid.ember -ne 'held' -or $paid.mission.state -ne 2 -or
                !$paid.mission.supported -or $paid.mission.kingSlain) { throw 'Bad expedition settlement' }
        }
        if ($payment -and !(Select-String -LiteralPath $log -Pattern '^TRIAL OK payment after reload' -Quiet)) {
            throw "Missing payment after reload: $Case"
        }
        if ($Case -eq 'MerchantRedeem') {
            $reference = [IO.File]::ReadAllText((Join-Path $folderIn 'MerchantPaid.json')) | ConvertFrom-Json
            $paid = [IO.File]::ReadAllText($file) | ConvertFrom-Json
            Remove-NewTradeFields $paid.trades $reference.version
            if (!(Select-String -LiteralPath $log -Pattern '^TRIAL OK merchant payment after reload' -Quiet) -or
                ($paid.trades | ConvertTo-Json -Depth 8) -cne ($reference.trades | ConvertTo-Json -Depth 8)) {
                throw 'Merchant payout differs across restart'
            }
        }
        if ($Case -eq 'GatherRedeem' -and !(Select-String -LiteralPath $log -Pattern '^TRIAL OK gathering payment after reload' -Quiet)) {
            throw 'Gathering payout differs across restart'
        }
        if ($Case -in 'GatherCropGrowing','GatherCropRipe') {
            $harvest = [IO.File]::ReadAllText($file) | ConvertFrom-Json
            if ($harvest.trades.cropReadyMs -ne 0 -or $harvest.trades.gathering[4].steps -ne 1) {
                throw "Crop harvest differs across restart: $Case"
            }
        }
        if ($Case -eq 'MerchantFocusRedeem') {
            if (!(Select-String -LiteralPath $log -Pattern '^TRIAL OK next order uses shipping discount after reload' -Quiet)) {
                throw 'Merchant focus payout differs across restart'
            }
            Write-Output "RELOAD OK $Case"
            return
        }
        $actual = [IO.File]::ReadAllText($copy)
        if ($original.version -lt 11) {
            $migrated = $actual | ConvertFrom-Json
            if ($migrated.version -ne 11 -or ($original.version -lt 10 -and $migrated.bridge -cne 'None') -or
                $migrated.trades.activeSecond -or
                @(@($migrated.trades.adventurer,$migrated.trades.smith,$migrated.trades.merchant)+
                    @($migrated.trades.gathering) | Where-Object {
                        $_.contracts -or $_.waivedPreparations -or $_.contract -or $_.waivedPreparation
                    }).Count) { throw "Bad career commission migration: $Case" }
            if ($original.version -lt 9) {
                $firstNewCareer = switch ($original.version) { 8 { 13 } 7 { 11 } 6 { 8 } default { 4 } }
                if (($original.version -lt 7 -and $migrated.trades.cropReadyMs -ne 0) -or
                    $migrated.trades.haulReadyMs -ne 0 -or ($migrated.trades.gathering.trade -join ',') -ne '4,5,6,7,8,9,10,11,12,13,14' -or
                    @($migrated.trades.gathering | Where-Object { $_.trade -ge $firstNewCareer -and
                        ($_.stage -ne 0 -or $_.paid -ne 0 -or $_.steps -ne 0 -or $_.operation -ne 0) }).Count) {
                    throw "Bad gathering migration: $Case"
                }
            }
            if ($original.version -lt 5 -and (!$migrated.trades.merchant -or $migrated.trades.merchant.trade -ne 3 -or
                $migrated.trades.merchant.stage -ne 0 -or $migrated.trades.leather -ne 0 -or $migrated.trades.marketCost -ne 0)) {
                throw "Bad merchant migration: $Case"
            }
            if ($original.version -lt 4 -and (!$migrated.mission -or $migrated.mission.state -ne 0 -or
                $migrated.mission.kingSlain -ne ($original.ember -in 'held','spent') -or $migrated.mission.smithEnding)) {
                throw "Bad expedition migration: $Case"
            }
            if ($original.version -lt 3 -and (!$migrated.trades -or $migrated.trades.active -ne 0 -or
                $migrated.trades.adventurer.stage -ne 0 -or $migrated.trades.smith.stage -ne 0)) {
                throw "Bad career migration: $Case"
            }
            if ($legacy -and ($original.version -ne 1 -or $migrated.activeBounty -ne 'None' -or
                $migrated.marked.Count -ne 0 -or $migrated.delivered.Count -ne 0)) { throw "Bad guild migration: $Case" }
            foreach ($key in $original.PSObject.Properties.Name) {
                if ($key -eq 'version') { continue }
                if ($key -eq 'trades') { Remove-NewTradeFields $migrated.trades $original.version }
                if ((ConvertTo-Json -InputObject $original.$key -Depth 8) -cne (ConvertTo-Json -InputObject $migrated.$key -Depth 8)) {
                    throw "Migration changed $key in $Case"
                }
            }
        } elseif ($actual -cne $expected) { throw "Round trip changed: $Case" }
        if ($Fault -eq 'backup' -and [IO.File]::ReadAllText("$file.bak") -cne $expected) {
            throw 'Recovery replaced the valid backup'
        }
    }
    Write-Output "RELOAD OK $Case"
}

Test-AdventureReload 'Ground' 'Seeking' '' 'Ground'
foreach ($stage in 'Seeking','Carrying','Returned','Repaired','Forged','Complete') {
    Test-AdventureReload $stage $stage
}
foreach ($fault in 'backup','future','spent','duplicate','broken','blocked','early') {
    Test-AdventureReload $fault 'Repaired' $fault
}
if (Test-Path -LiteralPath (Join-Path $source 'Accepted.json')) {
    foreach ($name in 'Accepted','Partial','Switched','Ready1','Paid1','Ready2','Paid2') {
        Test-AdventureReload $name 'Complete' '' $name
    }
    foreach ($fault in 'forgedRank','repeatMark','unknown') {
        Test-AdventureReload $fault 'Complete' $fault 'Partial'
    }
    Test-AdventureReload 'paidActive' 'Complete' 'paidActive' 'Paid2'
}
if ($LegacySnapshots) {
    foreach ($stage in 'Seeking','Repaired','Complete') {
        Test-AdventureReload "Legacy$stage" $stage
    }
}
if ($TradeSnapshots) {
    foreach ($name in 'Lesson','Order','FirstCut','Finished','HandedIn','BothPaid') {
        Test-AdventureReload $name 'Offer' '' $name
    }
    Test-AdventureReload 'TradeRedeem' 'Offer' '' 'Finished'
    Test-AdventureReload 'TradeFocus' 'Offer' 'badFocus' 'Finished'
    Test-AdventureReload 'TradeClaim' 'Offer' 'badClaim' 'Finished'
    Test-AdventureReload 'TradeSteps' 'Offer' 'badProgress' 'FirstCut'
}
if ($ExpeditionSnapshots) {
    Test-AdventureReload 'MissionAway' 'Ready' '' 'Away'
    Test-AdventureReload 'MissionSupported' 'Ready' '' 'Supported'
    Test-AdventureReload 'MissionRedeem' 'Ready' '' 'Supported'
    Test-AdventureReload 'MissionHome' 'AtGuild' '' 'Home'
    Test-AdventureReload 'MissionPickup' 'Returned' '' 'Pickup'
    Test-AdventureReload 'MissionHeat' 'Forged' '' 'Heated'
    Test-AdventureReload 'MissionInspected' 'Forged' '' 'Inspected'
    Test-AdventureReload 'MissionEnd' 'Complete' '' 'SmithEnd'
    Test-AdventureReload 'MissionEarly' 'Ready' 'earlyArrival' 'Away'
    Test-AdventureReload 'MissionBonus' 'Ready' 'falseSupport' 'Away'
    Test-AdventureReload 'MissionDuplicate' 'AtGuild' 'doubleEmber' 'Home'
    Test-AdventureReload 'MissionInvalidHeat' 'Forged' 'badHeat' 'Heated'
    Test-AdventureReload 'MissionPremature' 'Forged' 'prematureEnd' 'Inspected'
}
if ($MerchantSnapshots) {
    Test-AdventureReload 'MerchantPacked' 'Offer' '' 'MerchantPacked'
    Test-AdventureReload 'MerchantRedeem' 'Offer' '' 'MerchantPacked'
    Test-AdventureReload 'MerchantPaid' 'Offer' '' 'MerchantPaid'
    Test-AdventureReload 'MerchantAway' 'Ready' '' 'MerchantAway'
    Test-AdventureReload 'MerchantEnd' 'Complete' '' 'MerchantEnd'
    Test-AdventureReload 'MerchantStock' 'Offer' 'freeStock' 'MerchantPacked'
    Test-AdventureReload 'MerchantBackup' 'Offer' 'backup' 'MerchantPacked'
}
if ($MerchantFocusSnapshots) {
    Test-AdventureReload 'MerchantFocus' 'Offer' '' 'MerchantFocus'
    Test-AdventureReload 'MerchantFocusRedeem' 'Offer' '' 'MerchantFocus'
}
if ($GatherSnapshots) {
    Test-AdventureReload 'GatherHalf' 'Offer' '' 'GatherHalf'
    Test-AdventureReload 'GatherPacked' 'Offer' '' 'GatherPacked'
    Test-AdventureReload 'GatherRedeem' 'Offer' '' 'GatherPacked'
    Test-AdventureReload 'GatherAway' 'Ready' '' 'GatherAway'
    Test-AdventureReload 'GatherEnd' 'Complete' '' 'GatherEnd'
    Test-AdventureReload 'GatherWrongCareer' 'Offer' 'wrongCareer' 'GatherPacked'
    Test-AdventureReload 'GatherMissing' 'Offer' 'missingGathering' 'GatherPacked'
    if ($GatherCareer -eq 'farmer') {
        Test-AdventureReload 'GatherCropGrowing' 'Offer' '' 'CropGrowing'
        Test-AdventureReload 'GatherCropRipe' 'Offer' '' 'CropReady'
        Test-AdventureReload 'GatherCropFuture' 'Offer' 'futurePlanting' 'CropGrowing'
        Test-AdventureReload 'GatherCropAfterPacking' 'Offer' 'cropAfterPacking' 'GatherPacked'
    }
    if (Test-Path -LiteralPath (Join-Path $GatherSnapshots 'WorkshopHalf.json')) {
        Test-AdventureReload 'GatherOperationResume' 'Offer' '' 'WorkshopHalf'
        Test-AdventureReload 'GatherBadOperation' 'Offer' 'badOperation' 'WorkshopHalf'
    }
    if (Test-Path -LiteralPath (Join-Path $GatherSnapshots 'WorkshopGear.json')) {
        Test-AdventureReload 'GatherGear' 'Offer' '' 'WorkshopGear'
    }
    if ($GatherCareer -eq 'trainer') {
        Test-AdventureReload 'GatherHaulAway' 'Offer' '' 'HaulAway'
        Test-AdventureReload 'GatherHaulReady' 'Offer' '' 'HaulReady'
        Test-AdventureReload 'GatherBadHaul' 'Offer' 'badHaul' 'HaulAway'
    }
}
