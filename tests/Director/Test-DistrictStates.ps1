#requires -Version 7.0
# Pure route-state checks. Run in a fresh process. No Unity session or disk saves.
param([Parameter(Mandatory)][string]$Native,[Parameter(Mandatory)][string]$Plugin)
$ErrorActionPreference='Stop'
$null=[Reflection.Assembly]::LoadFrom($Native)
$assembly=[Reflection.Assembly]::LoadFrom($Plugin)
$site=$assembly.GetType('NightRunRatDirector.HiveSite').GetField('Site','Static,NonPublic').GetValue($null)
$config=[NightRun.Rules.RulesConfig]::new()
foreach($map in $site.Maps){
    foreach($entry in 0..2){
        foreach($open in $false,$true){
            $route=[NightRun.Rules.Sites]::BuildNet($site,$map,[NightRun.Rules.Rng]::new(84),0,$config)
            $route.SetEntry($entry)
            $route.ShortcutOpen=$open
            $gate=$route.Edges | Where-Object Kind -eq Rubble
            # Bits 0..7 represent completed rooms. Bit 8 represents cleared rubble.
            # Every completed station can serve as current position on the connected network.
            $states=[Collections.Generic.HashSet[int]]::new()
            $queue=[Collections.Generic.Queue[int]]::new()
            function Add-DistrictState([int]$mask){
                if($states.Add($mask)){$queue.Enqueue($mask)}
            }
            Add-DistrictState 0
            $positions=0
            $extractions=0
            while($queue.Count){
                $mask=$queue.Dequeue()
                $gate.Cleared=($mask -band 256) -ne 0
                foreach($node in $route.Nodes){$node.Done=($mask -band (1 -shl $node.Id)) -ne 0}
                if($route.Nodes[6].Done -and !$route.Finished){throw "Heart bypass $mask"}
                $from=@($route.Nodes | Where-Object Done)
                if(!$from.Count){$from=@($null)}
                foreach($room in $from){
                    if($null -ne $room){$route.Enter($room)}
                    $positions++
                    $ways=0
                    foreach($node in $route.Nodes){
                        if($node.Done -or !$route.CanEnter($node)){continue}
                        if(!$route.Finished -and $node.Id -eq 6){throw "Premature heart $mask"}
                        $path=[NightRun.Rules.RouteNet]::Move($route,$node.Id,$config).Path
                        if(!$path){throw "Unreachable $mask $($route.Current) -> $($node.Id)"}
                        if($route.RubbleGate($node)){
                            Add-DistrictState ($mask -bor 256)
                        }else{
                            $ways++
                            Add-DistrictState ($mask -bor (1 -shl $node.Id))
                        }
                    }
                    if(!$ways -and ($mask -band 255) -ne 255){throw "Forced rubble or dead end $mask"}
                    foreach($exit in $route.Exits){
                        $path=[NightRun.Rules.RouteNet]::ExitMove($route,$exit.Index,$config).Path
                        if([bool]$path -ne $route.Nodes[$exit.Room].Done){throw "Exit mismatch $mask $($exit.Index)"}
                        if($path){$extractions++}
                    }
                }
            }
            if(!$states.Contains(255) -or !$states.Contains(511)){throw 'Missing full sweep'}
            "PASS map=$($map.Id) entry=$entry open=$open states=$($states.Count) positions=$positions exits=$extractions"
        }
    }
}
