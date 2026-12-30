using System;

namespace Solemn {
 // Selected once at startup. Never change ONI's locale or the names of vanilla prefabs.
 static class ModText {
  internal static bool Chinese {get;private set;}
  internal static bool NativeNames {get;private set;}

  static bool Matches(string code,string language){
   return string.Equals(code,language,StringComparison.OrdinalIgnoreCase)||
    (code!=null&&(code.StartsWith(language+"_",StringComparison.OrdinalIgnoreCase)||
                  code.StartsWith(language+"-",StringComparison.OrdinalIgnoreCase)));
  }
  internal static void Select(string gameLanguage,bool? chinese){
   bool gameChinese=Matches(gameLanguage,"zh");
   Chinese=chinese??gameChinese;
   NativeNames=Chinese?gameChinese:Matches(gameLanguage,"en");
  }
  internal static string Pick(string zh,string en){return Chinese?zh:en;}
  internal static string Title {get{return Pick("庄严造物","Gravitas Creations");}}
  internal static string Summary {get{return Pick(
   "用非正式制造机将两只办公马克杯加工成一件工艺品或纪念品。",
   "The Unofficial Fabricator turns two Office Mugs into a copy of an artifact or keepsake.");}}
  internal static string Building {get{return Pick("非正式制造机","Unofficial Fabricator");}}
  internal static string Description {get{return Pick(
   "经鉴定，该设备制造的所有古董均生产于今天。",
   "Appraisers have dated every antique made by this machine to earlier today.");}}
  internal static string Effect(bool analysis){
   if(Chinese)return "将两只办公马克杯加工成一件工艺品或纪念品。"+
    (analysis?"请先在工艺品分析站分别分析两只杯子，制造机只使用已去壳的杯子。":"")+
    "需要学会「美学设计」的复制人操作。";
   return "Turns two Office Mugs into a copy of an artifact or keepsake. "+
    (analysis?"Each mug must first be analyzed at an Artifact Analysis Station. ":"")+
    "Requires a Duplicant with Aesthetic Design.";
  }
  internal static string Item(string[] row){return Chinese?row[1]:row[5];}
  internal static string Recipe(string item,bool analysis){
   if(Chinese)return (analysis?"用两只已去壳的办公马克杯复刻":"用两只办公马克杯复刻")+item+"。";
   return (analysis?"Use two analyzed Office Mugs":"Use two Office Mugs")+" to replicate the "+item+".";
  }
  internal static string Mug(bool analysis){
   return analysis?Pick("去壳办公马克杯","Analyzed Office Mug"):Pick("办公马克杯","Office Mug");
  }
  internal static string MugCount(float amount){
   return amount.ToString("0.##",System.Globalization.CultureInfo.InvariantCulture)+
    Pick("单位",amount==1f?" unit":" units");
  }
  internal static string Category {get{return Pick("工艺品/纪念品","Artifacts & Keepsakes");}}
 }
}
