#requires -Version 7.4
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Report,
    [Parameter(Mandatory)][string]$Output,
    [Parameter(Mandatory)][string]$CleanBuild
)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot
$r=Get-Content -Raw -LiteralPath $Report|ConvertFrom-Json
if (!$r.Passed -or $r.Profile -ne 'Full' -or @($r.Host.Capabilities).Count -ne 0 -or
    @($r.Online.Capabilities).Count -ne 1 -or $r.Online.Capabilities[0] -cne 'network') {throw 'Expected Full and isolated network permission'}
if(Test-Path -LiteralPath $Output){throw 'Choose a new output directory'}
$stage=Join-Path $root 'build'
$clean=(Resolve-Path -LiteralPath $CleanBuild).Path
if([IO.Path]::TrimEndingDirectorySeparator($clean) -eq $stage){throw 'Use an independent build for comparison'}
if($r.Host.SHA256 -ne $r.PluginHash -or $r.Online.SHA256 -ne $r.ExtensionHash -or
    (Get-FileHash -LiteralPath "$stage/NightRun/manifest.xml").Hash -ne $r.ManifestHash){
    throw 'The scan or manifest does not match the Full report'
}
$Output=$ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Output)
[void][IO.Directory]::CreateDirectory($Output)
foreach($package in 'NightRun','NightRun.DirectorOnline'){
    $dir=Join-Path $stage $package
    $control=Join-Path $clean $package
    $files=@(Get-ChildItem -LiteralPath $dir -Recurse -File -Force)
    $expected=if($package -eq 'NightRun'){706}else{2}
    $pin=if($package -eq 'NightRun'){$r.PluginHash}else{$r.ExtensionHash}
    if($files.Count -ne $expected -or @(Get-ChildItem -LiteralPath $control -Recurse -File -Force).Count -ne $expected -or
       (Get-FileHash -LiteralPath "$dir/$package.dll").Hash -ne $pin){throw "Unexpected build $package"}
    $manifest=([xml](Get-Content -LiteralPath "$dir/manifest.xml" -Raw)).Manifest
    $caps=@($manifest.SelectNodes('Capabilities/Capability') | ForEach-Object InnerText)
    if($package -eq 'NightRun'){
        if($manifest.ID -cne 'nightrun' -or $caps.Count){throw 'Unexpected main manifest'}
    }elseif($manifest.ID -cne 'nightrun.director_online' -or $manifest.Prerequisites.Mod -cne 'nightrun' -or
            $caps.Count -ne 1 -or $caps[0] -cne 'network'){throw 'Unexpected extension manifest'}
    $entries=[ordered]@{}
    foreach($f in $files){
        $rel=[IO.Path]::GetRelativePath($stage,$f.FullName).Replace('\','/')
        if((Get-FileHash -LiteralPath $f.FullName).Hash -ne (Get-FileHash -LiteralPath (Join-Path $clean $rel)).Hash){throw "Build mismatch $rel"}
        $entries[$rel]=$f.FullName
    }
    foreach($name in 'LICENSE','NOTICE','INTEGRATION.md'){$entries[$name]=Join-Path $root $name}
    $file=Join-Path $Output "$package.zip"
    $zip=[IO.Compression.ZipFile]::Open($file,'Create')
    try{
        foreach($k in $entries.Keys){[void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip,$entries[$k],$k)}
    }finally{$zip.Dispose()}
    $zip=[IO.Compression.ZipFile]::OpenRead($file)
    try{
        if($zip.Entries.Count -ne $entries.Count){throw 'Archive count mismatch'}
        foreach($k in $entries.Keys){
            $stream=$zip.GetEntry($k).Open()
            try{$hash=[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($stream))}finally{$stream.Dispose()}
            if($hash -ne (Get-FileHash -LiteralPath $entries[$k]).Hash){throw "Archive mismatch $k"}
        }
    }finally{$zip.Dispose()}
    [pscustomobject]@{Package=$package;Files=$expected;RebuildMatches=$true;ZipMatches=$true;DllHash=$pin
        Capabilities=$caps;ZipEntries=$entries.Count;ZipSHA256=(Get-FileHash -LiteralPath $file).Hash}
}
