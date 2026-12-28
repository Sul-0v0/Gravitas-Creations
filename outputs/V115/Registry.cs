using System;
using System.Collections.Generic;
using UnityEngine;
using HarmonyLib;

namespace Solemn {
 static class Registry {
  internal const string ID="SolemnUnofficialFabricator";
  internal const string Name="非正式制造机";
  internal const string Mug="artifact_officemug";
  internal static bool Enabled {
   get {
    if(!DlcManager.IsExpansion1Active())return false;
    foreach(string id in DlcManager.RELEASED_VERSIONS){
     if(String.IsNullOrEmpty(id)||id==DlcManager.COSMETIC1_ID||id==DlcManager.COSMETIC2_ID)continue;
     if(!DlcManager.IsContentOwned(id))return false;
    }
    return true;
   }
  }
  internal static void StringsForPrinter(){
   string root="STRINGS.BUILDINGS.PREFABS."+ID.ToUpperInvariant();
   Strings.Add(root+".NAME",Name);
   Strings.Add(root+".DESC","经鉴定，该设备制造的所有古董均生产于今天。");
   Strings.Add(root+".EFFECT","重新学习庄严科技的产物，将两个毫无历史价值的马克杯加工成具有历史价值的工艺品。");
  }
  [HarmonyPatch(typeof(LegacyModMain),"LoadBuildings")]
  static class Plan {
   static void Prefix(){
    StringsForPrinter();
    if(!Enabled){Debug.Log("[Solemn93] Missing DLC, skipping printer");return;}
    string group;
    var sorting=TUNING.BUILDINGS.PLANSUBCATEGORYSORTING;
    if(!sorting.TryGetValue("ArtifactAnalysisStation",out group))group="uncategorized";
    sorting[ID]=group;
    PlaceByStation(group);
   }
   internal static void PlaceByStation(string group){
    foreach(var tab in TUNING.BUILDINGS.PLANORDER){

     var entries=tab.buildingAndSubcategoryData;
     if(entries==null||!entries.Exists(e=>e.Key=="ArtifactAnalysisStation"))continue;
     entries.RemoveAll(x=>x.Key==ID);
     int station=entries.FindIndex(e=>e.Key=="ArtifactAnalysisStation");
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
    if(!Enabled)return;
    StringsForPrinter();
    string group;
    if(TUNING.BUILDINGS.PLANSUBCATEGORYSORTING.TryGetValue(ID,out group))Plan.PlaceByStation(group);
    Recipes.Register();
    var tech=Db.Get().Techs.Get("DurableLifeSupport");
    if(tech!=null&&!tech.unlockedItemIDs.Contains(ID))tech.unlockedItemIDs.Add(ID);
   }
  }
 }
 public class SolemnPrinterConfig:IBuildingConfig {
  public override string[] GetRequiredDlcIds(){return DlcManager.EXPANSION1;}
  public override string[] GetForbiddenDlcIds(){return Registry.Enabled?null:DlcManager.EXPANSION1;}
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
   def.RequiredSkillPerkID=Db.Get().SkillPerks.CanStudyArtifact.Id;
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





