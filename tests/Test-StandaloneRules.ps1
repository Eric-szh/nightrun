#requires -Version 7.4
# Invoke in a fresh process so the host cannot satisfy standalone type references.
param([Parameter(Mandatory)][string]$Rules)
$ErrorActionPreference='Stop'
$asm=[Reflection.Assembly]::LoadFrom($Rules)
if($asm.GetName().Name -ne 'NightRun.Rules' -or
   $asm.GetReferencedAssemblies().Name -match '^(NightRun|UnityEngine|Assembly-CSharp|0Harmony)'){throw 'Unexpected host dependency'}
$sites=[NightRun.Rules.Sites]::All
if($sites.Count -ne 5 -or [NightRun.Rules.Sites]::ById([NightRun.Rules.Sites]::HiveId)){throw 'Unexpected site list'}
foreach($site in $sites){
    if([NightRun.Rules.Sites]::ById($site.Id) -ne $site){throw "Site lookup $($site.Id)"}
    $route=[NightRun.Rules.Sites]::Generate($site.Id,[NightRun.Rules.Rng]::new(861),0,[NightRun.Rules.RulesConfig]::new())
    if(!$route.Nodes.Count -or $route.SiteId -ne $site.Id -or ![NightRun.Rules.Sites]::MapOf($route)){throw "Route $($site.Id)"}
}
'PASS standalone rules 5 sites, 5 routes, no host binding'
