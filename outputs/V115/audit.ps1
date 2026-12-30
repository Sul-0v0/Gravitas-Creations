#Requires -Version 7.0
param([string]$Baseline=$PSScriptRoot)
$ErrorActionPreference='Stop'
$base=(Resolve-Path -LiteralPath $Baseline).Path
$ref=Get-Content -LiteralPath "$base/tests/v115-integrity.json" -Raw | ConvertFrom-Json -AsHashtable
if($ref.release -ne 'V115' -or $ref.files.Count -lt 100 -or $ref.resources.Count -ne 71){throw 'Unexpected V115 reference data'}
$changes=Get-Content -LiteralPath "$base/tests/v118-changes.json" -Raw | ConvertFrom-Json -AsHashtable
foreach($key in $changes.Keys){
 if($key -cnotin 'SandboxCollection.cs','PreviewCompatibility.cs','ModText.cs','Mod/preview.png' -and (!$ref.files.ContainsKey($key) -or $key -notmatch '^(?:[^/]+\.cs|Mod/mod(_info)?\.yaml)$')){throw "Invalid V118 change: $key"}
 $ref.files[$key]=$changes[$key]
}
foreach($kv in $ref.files.GetEnumerator()){
 $f=Join-Path $PSScriptRoot $kv.Key
 if((Get-FileHash -LiteralPath $f).Hash -ne $kv.Value){throw "V118 source or resource changed: $($kv.Key)"}
}
$baseSources=@($ref.files.Keys|Where-Object {$_ -match '^[^/]+\.cs$'})
if(Compare-Object $baseSources @(Get-ChildItem -LiteralPath $PSScriptRoot -File -Filter '*.cs' -Name)){throw 'Unexpected source file list'}
if(@(Get-ChildItem -LiteralPath "$PSScriptRoot/Mod" -Recurse -File).Count -ne 9){throw 'Expected 9 mod files including preview.png'}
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
if($cfg -notmatch '(?m)^version: 1\.2\.2\s*$'){throw 'Incorrect release version'}
if($cfg -match 'requiredDlcIds|forbiddenDlcIds|supportedContent'){throw 'Unexpected DLC restrictions'}
"V118 inputs PASS. All 71 embedded resources (58 sounds, 13 animations) match V115."
