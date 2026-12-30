using System;
using PeterHan.PLib.Core;
using PeterHan.PLib.Options;
namespace Solemn {
 [ConfigFile("config.json",true,true)]
 [RestartRequired]
 public sealed class PrinterOptions {
  public enum DisplayLanguage {
   [Option(Key+"AUTO")]
   Auto=0,
   [Option("简体中文")]
   SimplifiedChinese=1,
   [Option("English")]
   English=2
  }
  const string Key="STRINGS.SOLEMNCREATIONS.OPTIONS.";
  // PLib displays the ungrouped options before any named categories.
  [Option(Key+"LANGUAGE",Key+"LANGUAGE_TIP")]
  public DisplayLanguage Language {get;set;}
  [Option(Key+"ARTIFACT",Key+"ARTIFACT_TIP",Key+"RULES")]
  public bool RequireArtifact {get;set;}
  [Option(Key+"KEEPSAKE",Key+"KEEPSAKE_TIP",Key+"RULES")]
  public bool RequireKeepsake {get;set;}
  [Option(Key+"VOLUME",Key+"VOLUME_TIP",Key+"SOUND")]
  [Limit(0,150)]
  public int SoundPercent {get;set;}
  public PrinterOptions(){RequireArtifact=true;RequireKeepsake=true;SoundPercent=100;}
  internal static PrinterOptions Current=new PrinterOptions();
  internal static void Register(Entry entry){
   PUtil.InitLibrary();
   new POptions().RegisterOptions(entry,typeof(PrinterOptions));
   Current=POptions.ReadSettings<PrinterOptions>()??new PrinterOptions();
   if(!Enum.IsDefined(typeof(DisplayLanguage),Current.Language))Current.Language=DisplayLanguage.Auto;
   ModText.Select(Localization.GetCurrentLanguageCode(),Current.Language==DisplayLanguage.Auto?
    (bool?)null:Current.Language==DisplayLanguage.SimplifiedChinese);
   // Both the Mods screen and PLib resolve the literal metadata through Strings.
   // Leave the bilingual fallback in mod.yaml for players who haven't enabled us.
   if(!string.IsNullOrEmpty(entry.mod.title))Strings.Add(entry.mod.title,ModText.Title);
   if(!string.IsNullOrEmpty(entry.mod.description))Strings.Add(entry.mod.description,ModText.Summary);
   Strings.Add(Key+"LANGUAGE","语言 / Language");
   Add("AUTO","跟随游戏","Follow Game");
   Add("LANGUAGE_TIP","仅切换本模组的语言。保存后重启游戏生效。跟随游戏时，中文以外的语言使用英文。",
    "Changes the language of this mod only. Save and restart the game to apply. Follow Game uses English unless the game is in Chinese.");
   Add("RULES","复刻条件","Collection Requirements");
   Add("ARTIFACT","工艺品需已获得","Require Artifact Discovery");
   Add("ARTIFACT_TIP","开启后，本体只能复刻本存档已发现的工艺品。启用《眼冒金星！》时须先分析。关闭后仍需两只办公马克杯。",
    "Only copy artifacts discovered in this save. In Spaced Out!, the artifact must have been analyzed. Each copy still costs two Office Mugs if you turn this off.");
   Add("KEEPSAKE","纪念品需已获得","Require Keepsake Discovery");
   Add("KEEPSAKE_TIP","开启后，仅可复刻本存档已发现的纪念品。关闭后仍需两只办公马克杯。",
    "Only copy keepsakes discovered in this save. Each copy still costs two Office Mugs if you turn this off.");
   Add("SOUND","音效","Sound");
   Add("VOLUME","制造机音量（%）","Fabricator Volume (%)");
   Add("VOLUME_TIP","仅调整非正式制造机的操作声。100 为默认值，0 为静音。仍受游戏主音量和音效音量控制。",
    "Adjusts the Unofficial Fabricator's sounds. Set to 0 to mute or 100 for normal volume. The game's master and sound effects volumes still apply.");
  }
  static void Add(string key,string zh,string en){Strings.Add(Key+key,ModText.Pick(zh,en));}
 }
}
