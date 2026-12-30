$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$root=(Resolve-Path Mod).Path
$dest=Join-Path $PSScriptRoot 'SolemnCreations-v1.2.2.zip'
$stream=[IO.File]::Open($dest,[IO.FileMode]::Create)
$zip=[IO.Compression.ZipArchive]::new($stream,'Create')
try{
 foreach($f in Get-ChildItem Mod -Recurse -File){
  $path='SolemnCreations/'+[IO.Path]::GetRelativePath($root,$f.FullName).Replace('\','/')
  $null=[IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip,$f.FullName,$path,'Fastest')
 }
}finally{$zip.Dispose();$stream.Dispose()}
$zip=[IO.Compression.ZipFile]::OpenRead($dest)
try{
 foreach($entry in $zip.Entries){
  $s=$entry.Open()
  try{if((Get-FileHash -InputStream $s).Hash -ne (Get-FileHash (Join-Path $root $entry.FullName.Substring('SolemnCreations/'.Length))).Hash){throw $entry.FullName}}finally{$s.Dispose()}
 }
}finally{$zip.Dispose()}
Get-Item $dest|select Length


