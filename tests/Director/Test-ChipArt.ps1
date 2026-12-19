#requires -Version 7.0
param(
    [string]$Folder="$PSScriptRoot\..\..\Mods\NightRunRatDirector",
    [string]$Reference
)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$items=Join-Path $Folder 'Textures\Items'
$names=Get-ChildItem -LiteralPath $items -File -Filter 'nrd_chip_*.png'
if($names.Count -ne 12){throw 'Expected 12 chip sprites'}
$seen=[Collections.Generic.HashSet[string]]::new()
foreach($name in 'doubao','gemini','deepseek','gpt'){
    foreach($stage in 'a','b','c'){
        $key="nrd_chip_${name}_$stage"
        $file=Join-Path $items "$key.png"
        $hash=(Get-FileHash -LiteralPath $file).Hash
        if(!$seen.Add($hash)){throw "Duplicate sprite $key"}
        if($Reference){
            $source=Join-Path $Reference "$($stage.ToUpperInvariant())-$name.png"
            if((Get-FileHash -LiteralPath $source).Hash -ne $hash){throw "Unexpected stage art $key"}
        }
        $image=[Drawing.Bitmap]::FromFile($file)
        try {
            if($image.Width -ne 32 -or $image.Height -ne 32 -or $image.GetPixel(16,16).A -ne 255 -or $image.GetPixel(0,0).A -ne 0){
                throw "Bad size or alpha $key"
            }
            for($x=0;$x -lt 32;$x++){
                for($y=0;$y -lt 32;$y++){
                    if($image.GetPixel($x,$y).A -notin 0,255){throw "Blended pixel $key ($x,$y)"}
                }
            }
            [pscustomobject]@{Key=$key;Pixels='32x32';Hash=$hash;Matched=[bool]$Reference}
        } finally {$image.Dispose()}
    }
}
