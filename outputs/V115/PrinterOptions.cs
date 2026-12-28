using System;
using PeterHan.PLib.Core;
using PeterHan.PLib.Options;
namespace Solemn {
 [ConfigFile("config.json",true,true)]
 [RestartRequired]
 public sealed class PrinterOptions {
  [Option("工艺品需已获得","开启后，本体只能复刻本存档已发现的工艺品。启用《眼冒金星！》时须先分析。关闭后仍需两个办公马克杯。","复刻条件")]
  public bool RequireArtifact {get;set;}
  [Option("纪念品需已获得","开启后，仅可复刻本存档已发现的纪念品。关闭后仍需两个办公马克杯。","复刻条件")]
  public bool RequireKeepsake {get;set;}
  [Option("制造机音量（%）","仅调整非正式制造机的操作声。100 为默认值，0 为静音。仍受游戏主音量和音效音量控制。","音效")]
  [Limit(0,150)]
  public int SoundPercent {get;set;}
  public PrinterOptions(){RequireArtifact=true;RequireKeepsake=true;SoundPercent=100;}
  internal static PrinterOptions Current=new PrinterOptions();
  internal static void Register(Entry entry){
   PUtil.InitLibrary();
   new POptions().RegisterOptions(entry,typeof(PrinterOptions));
   Current=POptions.ReadSettings<PrinterOptions>()??new PrinterOptions();
  }
 }
}
