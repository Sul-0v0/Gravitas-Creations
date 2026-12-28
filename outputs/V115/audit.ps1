#Requires -Version 7.0
param([string]$Baseline=$PSScriptRoot)
$ErrorActionPreference='Stop'
$base=(Resolve-Path -LiteralPath $Baseline).Path
$ref=Get-Content -LiteralPath "$base/tests/v115-integrity.json" -Raw | ConvertFrom-Json -AsHashtable
if($ref.release -ne 'V115' -or $ref.files.Count -lt 100 -or $ref.resources.Count -ne 71){throw 'Unexpected V115 reference data'}
foreach($kv in $ref.files.GetEnumerator()){
 $f=Join-Path $PSScriptRoot $kv.Key
 if((Get-FileHash -LiteralPath $f).Hash -ne $kv.Value){throw "V115 source or resource changed: $($kv.Key)"}
}
$baseSources=@($ref.files.Keys|Where-Object {$_ -match '^[^/]+\.cs$'})
if(Compare-Object $baseSources @(Get-ChildItem -LiteralPath $PSScriptRoot -File -Filter '*.cs' -Name)){throw 'Unexpected source file list'}
if(@(Get-ChildItem -LiteralPath "$PSScriptRoot/Mod" -Recurse -File).Count -ne 8){throw 'Expected 8 mod files'}
$dll=Join-Path $PSScriptRoot 'Mod/SolemnCreations.dll'
$assembly=[Reflection.Assembly]::Load([IO.File]::ReadAllBytes($dll))
$names=@($assembly.GetManifestResourceNames())
if($names.Count -ne 71){throw 'Expected 13 animation and 58 audio resources'}
foreach($key in $names){
 if(!$ref.resources.ContainsKey($key)){throw "Unknown embedded item: $key"}
 $file=if($key.StartsWith('sfx.')){'audio/'+$key.Substring(4)}elseif($key -ceq 'printer.frames'){'printer.packed'}else{$key}
 $s=$assembly.GetManifestResourceStream($key)
 try{$h=(Get-FileHash -InputStream $s -Algorithm SHA256).Hash}finally{$s.Dispose()}
 if($h -ne $ref.resources[$key] -or $h -ne $ref.files[$file]){throw "Bad resource: $key"}
}
$cfg=Get-Content -Raw -LiteralPath "$PSScriptRoot/Mod/mod_info.yaml"
if($cfg -notmatch '(?m)^version: 0\.115\.0\s*$'){throw 'Incorrect release version'}
"V115 reference PASS. All 71 resources, 58 sounds, 13 animations, input files and interface data match the released build."
