Set-Location $PSScriptRoot
$source=Get-Content Recipes.cs -Raw
$start=$source.IndexOf(' static class PublicCountGuard')
$end=$source.IndexOf(' static class OperatorGate')
$guards=$source.Substring($start,$end-$start).Replace('static bool Prefix','internal static bool Prefix') -replace '(?m)^ +\[HarmonyPatch.*$',''
$start=$source.IndexOf('  bool restored;')
$end=$source.IndexOf('  void ISim200ms.')
$clean=$source.Substring($start,$end-$start).Replace('  void RemoveLockedOrders','  public void RemoveLockedOrders')
$cfg=Get-Content PrinterOptions.cs -Raw
$start=$cfg.IndexOf(' public sealed class PrinterOptions')
$end=$cfg.IndexOf('  internal static void Register')
$cfg=$cfg.Substring($start,$end-$start) -replace '(?m)^ +\[(Option|Limit).*$',''
"namespace Solemn { $guards public partial class PrintQueue { $clean } $cfg } }"|Set-Content tests/LockDriver.cs
(Get-Content Printer.cs -Raw).Replace('sealed class Printer','sealed partial class Printer') | Set-Content tests/Driver.cs -Encoding utf8
& "$env:WINDIR/Microsoft.NET/Framework64/v4.0.30319/csc.exe" /nologo /out:tests\Orders.exe tests\Driver.cs tests\Mocks.cs tests\LockDriver.cs tests\SoundCheck.cs PrinterSounds.cs ButtonTap.cs ReelMotion.cs
if($LASTEXITCODE){throw "Compile"}
./tests\Orders.exe
if($LASTEXITCODE){throw "State test failed"}


$source=Get-Content Recipes.cs -Raw
$start=$source.IndexOf('  static readonly System.Reflection.FieldInfo charmFlag')
$end=$source.IndexOf('  public override float GetTotalSpeedModifier')
(Get-Content tests/Lifecycle.txt -Raw).Replace('// SOURCE',$source.Substring($start,$end-$start))|Set-Content tests/Lifecycle.cs
& "$env:WINDIR/Microsoft.NET/Framework64/v4.0.30319/csc.exe" /nologo /out:tests\Lifecycle.exe tests\Lifecycle.cs
if($LASTEXITCODE){throw "Lifecycle compile"}
./tests/Lifecycle.exe
if($LASTEXITCODE){throw "Lifecycle test failed"}


$start=$source.IndexOf('  internal static string LockMessage')
$end=$source.IndexOf(' // Keep the native undiscovered count')
(Get-Content tests/Panel.txt -Raw).Replace('// LABEL',$source.Substring($start,$end-$start).TrimEnd().TrimEnd('}')) |Set-Content tests/Panel.cs
(Get-Content DiscoveryNotice.cs -Raw).Replace('  static void Prefix','  public static void Prefix').Replace('  static void Postfix','  public static void Postfix')|Set-Content tests/Notice.cs
& "$env:WINDIR/Microsoft.NET/Framework64/v4.0.30319/csc.exe" /nologo /out:tests\Panel.exe tests\Notice.cs tests\Panel.cs ModText.cs
if($LASTEXITCODE){throw "Panel compile"}
./tests/Panel.exe
if($LASTEXITCODE){throw "Panel test failed"}
(Get-Content PrintedItem.cs -Raw).Replace('  static void Prefix','  public static void Prefix')|Set-Content tests/Printed.cs
& "$env:WINDIR/Microsoft.NET/Framework64/v4.0.30319/csc.exe" /nologo /out:tests\Landing.exe tests\Printed.cs tests\Landing.cs ProductReveal.cs FloorDistances.cs Catalog.cs
if($LASTEXITCODE){throw 'compile landing'}
./tests/Landing.exe
if($LASTEXITCODE){throw 'landing test'}
