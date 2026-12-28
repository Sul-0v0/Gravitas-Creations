using System.Collections.Generic;
using UnityEngine;
using HarmonyLib;

namespace Solemn {
 static class Registry {
  internal const string ID="SolemnUnofficialFabricator";
  internal const string Name="非正式制造机";
  internal const string Mug="artifact_officemug";
  // Switching between the base game and Spaced Out! restarts ONI. Other
  // content packs are selected per save and handled by the native recipes.
  internal static readonly bool UsesAnalysis=DlcManager.IsExpansion1Active();
  internal static string OperatorPerk {
   get {
    var perks=Db.Get().SkillPerks;
    return (UsesAnalysis?perks.CanStudyArtifact:perks.CanArtOkay).Id;
   }
  }
  internal static void StringsForPrinter(){
   string root="STRINGS.BUILDINGS.PREFABS."+ID.ToUpperInvariant();
   Strings.Add(root+".NAME",Name);
   Strings.Add(root+".DESC","经鉴定，该设备制造的所有古董均生产于今天。");
   Strings.Add(root+".EFFECT",(UsesAnalysis?"请先在工艺品分析站分别分析两只办公马克杯。制造机只使用已去壳的杯子。":"将两只办公马克杯加工成一件工艺品或纪念品。")+"需要学会「美学设计」的复制人操作。");
  }
  [HarmonyPatch(typeof(LegacyModMain),"LoadBuildings")]
  static class Plan {
   static string Station {get{return UsesAnalysis?"ArtifactAnalysisStation":"CosmicResearchCenter";}}
   static void Prefix(){
    StringsForPrinter();
    string group;
    var sorting=TUNING.BUILDINGS.PLANSUBCATEGORYSORTING;
    if(!sorting.TryGetValue(Station,out group))group="uncategorized";
    sorting[ID]=group;
    PlaceByStation(group);
   }
   internal static void PlaceByStation(string group){
    // Both hooks can run, even when another mod has removed the anchor.
    foreach(var tab in TUNING.BUILDINGS.PLANORDER){
     var entries=tab.buildingAndSubcategoryData;
     if(entries!=null)entries.RemoveAll(x=>x.Key==ID);
    }
    foreach(var tab in TUNING.BUILDINGS.PLANORDER){
     var entries=tab.buildingAndSubcategoryData;
     if(entries==null)continue;
     int station=entries.FindIndex(e=>e.Key==Station);
     if(station<0)continue;
     entries.Insert(station+1,new KeyValuePair<string,string>(ID,entries[station].Value));
     return;
    }
    ModUtil.AddBuildingToPlanScreen("Equipment",ID,group);
   }
  }
  [HarmonyPatch(typeof(LegacyModMain),"LoadEntities")]
  static class TechLink {
   [HarmonyPriority(Priority.Last)]
   static void Postfix(){
    StringsForPrinter();
    string group;
    if(TUNING.BUILDINGS.PLANSUBCATEGORYSORTING.TryGetValue(ID,out group))Plan.PlaceByStation(group);
    Recipes.Register();
    var tech=Db.Get().Techs.Get(UsesAnalysis?"DurableLifeSupport":"BasicRocketry");
    if(tech!=null&&!tech.unlockedItemIDs.Contains(ID))tech.unlockedItemIDs.Add(ID);
   }
  }
 }
 public class SolemnPrinterConfig:IBuildingConfig {
  public override BuildingDef CreateBuildingDef(){
   var def=BuildingTemplates.CreateBuildingDef(Registry.ID,4,3,"solemnprinter_kanim",100,120f,
    new float[]{1200f},TUNING.MATERIALS.REFINED_METALS,2400f,BuildLocationRule.OnFloor,
    new EffectorValues(10,2),TUNING.NOISE_POLLUTION.NOISY.TIER2,.2f);
   def.SceneLayer=Grid.SceneLayer.Building;
   def.RequiresPowerInput=true;
   def.EnergyConsumptionWhenActive=1600f;
   def.SelfHeatKilowattsWhenActive=32f;
   def.OverheatTemperature=348.15f;
   def.ViewMode=OverlayModes.Power.ID;
   def.AudioCategory="HollowMetal";
   def.AudioSize="large";
   def.RequiredSkillPerkID=Registry.OperatorPerk;
   return def;
  }
  public override void ConfigureBuildingTemplate(GameObject go,Tag tag){
   go.AddOrGet<DropAllWorkable>();
   go.AddOrGet<BuildingComplete>().isManuallyOperated=true;
   var fab=go.AddOrGet<PrintQueue>();
   fab.heatedTemperature=313.15f;
   fab.sideScreenStyle=ComplexFabricatorSideScreen.StyleSetting.ListQueueHybrid;
   fab.duplicantOperated=true;
   fab.fetchChoreTypeIdHash=Db.Get().ChoreTypes.FabricateFetch.IdHash;
   fab.outputOffset=new Vector3(.4f,.44f,0);
   go.AddOrGet<FabricatorIngredientStatusManager>();
   go.AddOrGet<CopyBuildingSettings>();
   go.AddOrGet<Printer>();
   BuildingTemplates.CreateComplexFabricatorStorage(go,fab);
   Prioritizable.AddRef(go);
  }
  public override void DoPostConfigureComplete(GameObject go){}
 }
}





