#requires -Version 7.4
# Read-only check for a single in-game copy, before loading it or after a same-day exit.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidatePattern('^[a-f0-9]{32}$')][string]$Session,
    [Parameter(Mandatory)][int]$SourceSlot,
    [Parameter(Mandatory)][int]$CopySlot,
    [Parameter(Mandatory)][int]$Day,
    [string]$Project='D:\workspace\NightRunRatBoss'
)
$ErrorActionPreference='Stop'
$root=Join-Path $Project 'Backups\LiveChecks'
$base=Get-Content -Raw -LiteralPath "$root\$Session\baseline.json" | ConvertFrom-Json
$index=@($base.Files | Where-Object { $_.Group -eq 'Global' -and $_.Path -eq 'saves_index.es3' })
if($base.Session -ne $Session -or $index.Count -ne 1){throw 'Missing baseline'}
$object="$root\objects\$($index[0].Hash)"
if((Get-FileHash -LiteralPath $object).Hash -ne $index[0].Hash){throw 'Index backup hash mismatch'}
$old=Get-Content -Raw -LiteralPath $object | ConvertFrom-Json -AsHashtable
$now=Get-Content -Raw -LiteralPath "$($base.Save)\saves_index.es3" | ConvertFrom-Json -AsHashtable
$oldIds=@($old.activeSaveSlotId.value)
if($SourceSlot -notin $oldIds -or $CopySlot -in $oldIds -or $old.slotIdGenerator.value -ne $CopySlot -or
   ($now.activeSaveSlotId.value -join ',') -ne (($oldIds+$CopySlot) -join ',') -or
   $now.slotIdGenerator.value -ne $CopySlot+1){throw 'Unexpected slot IDs or ordering'}
$added=@($now.Keys | Where-Object { !$old.Contains($_) })
if($added.Count -ne 2 -or "preview_$CopySlot" -notin $added -or "history_$CopySlot" -notin $added){throw 'Unexpected new keys'}
foreach($k in $old.Keys){
    if($k -in 'activeSaveSlotId','slotIdGenerator'){continue}
    if(!$now.Contains($k) -or ($old[$k] | ConvertTo-Json -Depth 100 -Compress) -cne
                           ($now[$k] | ConvertTo-Json -Depth 100 -Compress)){throw "Changed index key $k"}
}
$from=$old["preview_$SourceSlot"].value
$to=$now["preview_$CopySlot"].value
if($from.dayCount -ne $Day -or $to.dayCount -ne $Day -or $to.slotId -ne $CopySlot -or
   $to.credit -ne $from.credit){throw 'Copy preview mismatch'}
$files=@($base.Files | Where-Object { $_.Group -eq 'Slot' -and $_.Path -match "^save_$SourceSlot[_.]" })
$copies=@(Get-ChildItem -LiteralPath $base.Save -File -Force -Filter 'save_*.es3' |
          Where-Object Name -Match "^save_$CopySlot[_.]")
if("save_$SourceSlot.es3" -notin $files.Path -or $files.Count -ne $copies.Count){throw 'Unexpected copy files'}
foreach($file in $files){
    $copy=$file.Path -replace "^save_$SourceSlot","save_$CopySlot"
    foreach($path in $file.Path,$copy){
        if((Get-FileHash -LiteralPath (Join-Path $base.Save $path)).Hash -ne $file.Hash){throw "Content mismatch $path"}
    }
}
[pscustomobject]@{
    Source=$SourceSlot; Copy=$CopySlot; Day=$Day; MatchedSourceAndCopyFiles=$files.Count
    ExistingPreviews=@($old.Keys -match '^preview_').Count
    ExistingHistories=@($old.Keys -match '^history_').Count
    OriginalIndexEntriesIntact=$true; AddedKeys=$added; ActiveListAppendOnly=$true; NextSlot=$now.slotIdGenerator.value
}
