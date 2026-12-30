using System;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;

namespace TEST_NAMESPACE {
 using Filter=SandboxToolParameterMenu.SelectorValue.SearchFilter;
 // REGISTRY
 // RECIPES
 // CATALOG
 // MODTEXT
 // SANDBOX
 // EXCLUSIONS
 static class Printer {
  public const float WorkSeconds=23.25f;
  // ELIGIBLE
 }

 class HarmonyPatch:Attribute { public HarmonyPatch(Type type,string name){} }
 class HarmonyPriority:Attribute { public HarmonyPriority(int priority){} }
 class Priority { public const int Last=0; }
 class LegacyModMain {}
 class Strings {
  public static Dictionary<string,string> entries=new();
  public static void Add(string id,string value){entries[id]=value;}
 }
 class Debug {public static void Log(string text){}}
 class DlcManager { public static bool IsExpansion1Active(){return EXPANSION_ENABLED;} }
 class Db {
  static readonly Db db=new Db();
  public static Db Get(){return db;}
  public Db Techs {get{return this;}}
  public Db SkillPerks {get{return this;}}
  public readonly Perk CanStudyArtifact=new Perk("analysis"),CanArtOkay=new Perk("art2");
  public class Perk {public string Id;public Perk(string id){Id=id;}}
  public List<string> unlockedItemIDs=new List<string>();
  public Db Get(string id){
   if(id!=(DlcManager.IsExpansion1Active()?"DurableLifeSupport":"BasicRocketry"))throw new Exception("tech "+id);
   return this;
  }
 }
 class TUNING {
  public class Tab {public List<KeyValuePair<string,string>> buildingAndSubcategoryData=new List<KeyValuePair<string,string>>();}
  public static class BUILDINGS {
   public static readonly Dictionary<string,string> PLANSUBCATEGORYSORTING=new Dictionary<string,string>();
   public static readonly Tab[] PLANORDER={new Tab()};
  }
 }
 class ModUtil {
  public static void AddBuildingToPlanScreen(string tab,string id,string group){
   if(tab!="Equipment")throw new Exception("wrong tab");
   TUNING.BUILDINGS.PLANORDER[0].buildingAndSubcategoryData.Add(new KeyValuePair<string,string>(id,group));
  }
 }
 record struct Tag(string Name){public override string ToString(){return Name;}}
 class KPrefabID {
  public Tag PrefabTag;
  public HashSet<Tag> tags=new HashSet<Tag>();
  public bool HasTag(Tag tag){return tags.Contains(tag);}
  public string[] required,forbidden;
  public string[] GetRequiredDlcIds(){return required;}
  public string[] GetForbiddenDlcIds(){return forbidden;}
  public T GetComponent<T>() where T:class{return this as T;}
 }
 class GameTags {
  public static Tag CharmedArtifact=new Tag("crusted");
  public static Tag HideFromSpawnTool=new Tag("hidden"),DeprecatedContent=new Tag("old");
 }
 class SpaceArtifact {
  public bool isSpawned=true,loadCharmed=true;
 }
 class GameObject {
  public KPrefabID id=new KPrefabID{PrefabTag=new Tag(Registry.Mug)};
  public SpaceArtifact art=new SpaceArtifact();
  public T GetComponent<T>() where T:class {return (id as T)??(art as T);}
 }
 class Storage {
  public List<GameObject> items=new List<GameObject>(),dropped=new List<GameObject>();
  public List<GameObject> GetItems(){return items;}
  public void Drop(GameObject go){items.Remove(go);dropped.Add(go);}
  public float GetAmountAvailable(Tag t){return items.Count;}
 }
 class ComplexFabricator {
  public bool completed;
  public virtual void CompleteWorkingOrder(){completed=true;}
 }
 class PrintQueue:ComplexFabricator {
  static FieldInfo charmFlag=typeof(SpaceArtifact).GetField("loadCharmed");
  static MethodInfo cancelWorking=typeof(PrintQueue).GetMethod("Cancel");
  public Storage inStorage=new Storage(),buildStorage=new Storage();
  public object CurrentWorkingOrder=new object();
  public PrintQueue Driver {get{return this;}}
  public bool returned,dirty;
  public void ReturnBatch(){returned=true;}
  public void Cancel(){CurrentWorkingOrder=null;}
  public void SetQueueDirty(){dirty=true;}
  // MUG_GUARD
  // FINISH_ORDER
  public void Tick(){CheckDeliveries();}
 }
 class SandboxToolParameterMenu {
  public SelectorValue entitySelector=new SelectorValue();
  public class SelectorValue {
   public record SearchFilter(string Name,Func<object,bool> Matches,object Parent,string Icon);
   public Filter[] filters=Array.Empty<Filter>();
   public object[] options=Array.Empty<object>();
  }
 }
 class Def {
  public static string GetUISprite(KPrefabID item,string anim,bool flag){return item.PrefabTag.Name;}
 }
 class Assets {
  public static Dictionary<string,KPrefabID> prefabs=new Dictionary<string,KPrefabID>();
  public static KPrefabID TryGetPrefab(Tag tag){return prefabs.GetValueOrDefault(tag.Name);}
 }
 class ComplexRecipeManager {
  public static Dictionary<string,ComplexRecipe> recipes=new Dictionary<string,ComplexRecipe>();
  public static ComplexRecipeManager Get(){return new ComplexRecipeManager();}
  public ComplexRecipe GetRecipe(string key){return recipes.GetValueOrDefault(key);}
  public static string MakeRecipeID(string owner,ComplexRecipe.RecipeElement[] src,ComplexRecipe.RecipeElement[] dst){
   if(owner!="SolemnUnofficialFabricator"||src.Length!=1||src[0].material.Name!="artifact_officemug"||src[0].amount!=2||
      dst.Length!=1||dst[0].amount!=1||dst[0].material.Name==Registry.Mug)throw new Exception("invalid recipe");
   return dst[0].material.Name;
  }
 }
 class ComplexRecipe:KPrefabID {
  public record RecipeElement(Tag material,float amount);
  public enum RecipeNameDisplay {Result}
  public RecipeElement[] results;
  public List<Tag> fabricators;
  public int sortOrder;
  public RecipeNameDisplay nameDisplay;
  public bool RequiresAllIngredientsDiscovered;
  public string description,customName;
  public float time;
  public ComplexRecipe(string key,RecipeElement[] src,RecipeElement[] dst,string[] needs,string[] excludes){
   required=needs;forbidden=excludes;results=dst;ComplexRecipeManager.recipes.Add(key,this);
  }
 }
 class Game {
  public static Game Instance;
  public static HashSet<string> active=new HashSet<string>();
  public static bool IsCorrectDlcActiveForCurrentSave(KPrefabID r){
   if(Instance==null)throw new Exception("save read during startup");
   return (r.required==null||r.required.All(active.Contains))&&(r.forbidden==null||!r.forbidden.Any(active.Contains));
  }
 }
 class PrinterOptions {
  public static PrinterOptions Current=new PrinterOptions();
  public bool RequireArtifact=true,RequireKeepsake=true;
 }
 class ArtifactSelector {
  public static ArtifactSelector Instance;
  public List<string> analyzed=new List<string>();
  public List<string> GetAnalyzedArtifactIDs(){return analyzed;}
 }
 class DiscoveredResources {
  public static DiscoveredResources Instance=new DiscoveredResources();
  public HashSet<string> known=new HashSet<string>();
  public bool IsDiscovered(Tag tag){return known.Contains(tag.Name);}
 }

 public static class ContentFixture {
  static readonly bool expansion=DlcManager.IsExpansion1Active();
  static readonly string[] extras={"DLC2_ID","DLC4_ID","DLC5_ID"};
  static readonly Dictionary<string,string> packs=new Dictionary<string,string>{
   {"artifact_honeyjar","EXPANSION1_ID"},{"artifact_grubstatue","EXPANSION1_ID"},
   {"artifact_oracle","EXPANSION1_ID"},{"artifact_moodring","EXPANSION1_ID"},
   {"artifact_reactormodel","EXPANSION1_ID"},{"keepsake_geothermalplant","DLC2_ID"},
   {"keepsake_largeimpactor","DLC4_ID"},{"keepsake_findingminnow","DLC5_ID"}
  };
  static void Check(bool ok,string why){if(!ok)throw new Exception(why);}
  static void CheckMugs(){
   var getter=typeof(MugExclusions).GetMethod("Postfix",BindingFlags.NonPublic|BindingFlags.Static);
   var q=new PrintQueue();
   var initial=new[]{new Tag("other")};
   foreach(var machine in new ComplexFabricator[]{new ComplexFabricator(),q}){
    object[] args={machine,initial};
    getter.Invoke(null,args);getter.Invoke(null,args);
    var result=(Tag[])args[1];
    Check(result[0]==initial[0]&&initial.Length==1&&result.Length==(expansion&&machine==q?2:1),"preserve native filters");
    Check(result.Contains(GameTags.CharmedArtifact)==(expansion&&machine==q),"exclude shells only on this printer");
   }
   var dirty=new GameObject();dirty.id.tags.Add(GameTags.CharmedArtifact);
   var raw=new GameObject();raw.art.isSpawned=false;
   var clean=new GameObject();clean.art.loadCharmed=false;
   q.inStorage.items.Add(raw);
   q.buildStorage.items.AddRange(new[]{clean,dirty});
   q.CompleteWorkingOrder();
   Check(q.completed==!expansion,"mixed batch must not be consumed");
   q.Tick();
   Check(q.dirty==expansion&&q.returned==expansion&&q.inStorage.dropped.Contains(raw)==expansion&&
    q.buildStorage.dropped.Contains(dirty)==expansion&&q.buildStorage.items.Contains(clean),"return only unanalysed mugs");
   q.buildStorage.items.Add(new GameObject());
   q.CompleteWorkingOrder();Check(q.completed,"clean batch should complete");
   q.completed=false;q.buildStorage.items.Add(dirty);
   q.CompleteWorkingOrder();Check(q.completed==!expansion,"contaminated batch with two clean mugs");
  }
  static void CheckSandbox(){
   var screen=new SandboxToolParameterMenu();
   var menu=screen.entitySelector;
   var original=new Filter("other",x=>true,null,"other");
   var other=new object();
   menu.filters=new[]{original};
   menu.options=new[]{other,Assets.prefabs[Registry.Mug]};
   var patch=typeof(SandboxCollection).GetMethod("Postfix",BindingFlags.NonPublic|BindingFlags.Static);
   for(int i=0;i<2;i++)patch.Invoke(null,new object[]{screen});
   Check(menu.filters.Length==2&&menu.filters[0]==original&&menu.options[0]==other,"original sandbox choices");
   var filter=menu.filters[1];
   Check(filter.Name==(ModText.Chinese?"工艺品/纪念品":"Artifacts & Keepsakes")&&filter.Icon==Registry.Mug&&!filter.Matches(other),"sandbox category");
   var shown=menu.options.Where(filter.Matches).Cast<KPrefabID>().Select(p=>p.PrefabTag.Name).ToArray();
   var expected=Assets.prefabs.Where(e=>(!packs.ContainsKey(e.Key)||Game.active.Contains(packs[e.Key]))&&
    e.Value.tags.Count==0&&e.Value.forbidden==null).Select(e=>e.Key).ToHashSet();
   Check(shown.Length==expected.Count&&expected.SetEquals(shown)&&menu.options.Length==shown.Length+1,"sandbox contents or duplicate");
   Check(shown.Contains("keepsake_findingminnow")==Game.active.Contains("DLC5_ID"),"snow globe visibility");
  }
  static void Hook(string type,string method){
   var hidden=BindingFlags.NonPublic;
   typeof(Registry).GetNestedType(type,hidden).GetMethod(method,hidden|BindingFlags.Static).Invoke(null,null);
  }
  public static string Run(string game,bool? preference,bool chinese){
   ModText.Select(game,preference);
   Check(ModText.Chinese==chinese,"language selection "+game);
   bool native=game==(chinese?"zh_klei":"en");
   Check(ModText.NativeNames==native,"native item names "+game);
   Check(ModText.Title==(chinese?"庄严造物":"Gravitas Creations"),"mod title");
   Check(ModText.MugCount(0)==(chinese?"0单位":"0 units")&&ModText.MugCount(1)==(chinese?"1单位":"1 unit")&&
    ModText.MugCount(2)==(chinese?"2单位":"2 units"),"mug units");
   Check(ModText.Mug(expansion)==(chinese?(expansion?"去壳办公马克杯":"办公马克杯"):
    (expansion?"Analyzed Office Mug":"Office Mug")),"mug");
   ComplexRecipeManager.recipes.Clear();
   Assets.prefabs.Clear();
   Game.Instance=null;
   string anchor=expansion?"ArtifactAnalysisStation":"CosmicResearchCenter";
   var menu=TUNING.BUILDINGS.PLANORDER[0].buildingAndSubcategoryData;
   menu.Clear();
   TUNING.BUILDINGS.PLANSUBCATEGORYSORTING[anchor]="science";
   ModUtil.AddBuildingToPlanScreen("Equipment",anchor,"science");
   Check(Registry.OperatorPerk==(expansion?"analysis":"art2"),"perk");
   Check(Registry.ID=="SolemnUnofficialFabricator"&&Registry.Mug=="artifact_officemug","save IDs");
   Hook("Plan","Prefix");Hook("TechLink","Postfix");
   string key="STRINGS.BUILDINGS.PREFABS."+Registry.ID.ToUpperInvariant()+".";
   Check(Strings.entries[key+"NAME"]==(chinese?"非正式制造机":"Unofficial Fabricator"),"building name");
   Check(Strings.entries[key+"DESC"].Contains(chinese?"古董":"antique"),"building flavor");
   string effect=Strings.entries[key+"EFFECT"];
   Check(effect.Contains(chinese?"美学设计":"Aesthetic Design")&&
    effect.Contains(chinese?"工艺品分析站":"Artifact Analysis Station")==expansion,"building effect");
   Check(ComplexRecipeManager.recipes.Count==0,"missing ingredient");
   Check(menu.Count==2&&menu[1].Key==Registry.ID&&menu[1].Value=="science","menu position");
   menu.Clear();
   if(expansion)ArtifactSelector.Instance=new ArtifactSelector();
   var known=DiscoveredResources.Instance.known;
   var options=PrinterOptions.Current;
   options.RequireArtifact=options.RequireKeepsake=true;CheckMugs();
   options.RequireArtifact=options.RequireKeepsake=false;CheckMugs();
   var recipes=ComplexRecipeManager.recipes;
   int cases=0;
   // Each optional keepsake pack is absent, loaded but inactive, or active.
   for(int loaded=0;loaded<8;loaded++)for(int active=0;active<8;active++){
    if((active&loaded)!=active)continue;
    cases++;
    Game.Instance=null;Game.active.Clear();Assets.prefabs.Clear();recipes.Clear();known.Clear();
    if(expansion){Game.active.Add("EXPANSION1_ID");ArtifactSelector.Instance.analyzed.Clear();}
    var available=new HashSet<string>(Game.active);
    for(int i=0;i<3;i++){
     if((loaded&(1<<i))!=0)available.Add(extras[i]);
     if((active&(1<<i))!=0)Game.active.Add(extras[i]);
    }
    foreach(var item in Catalog.Items){
     string id=item[0],pack=packs.GetValueOrDefault(id);
     if(pack==null||available.Contains(pack))Assets.prefabs.Add(id,new KPrefabID{PrefabTag=new Tag(id),required=pack==null?null:new[]{pack}});
    }
    Hook("Plan","Prefix");Hook("TechLink","Postfix");Hook("TechLink","Postfix");
    Check(menu.Count==1&&menu[0].Key==Registry.ID&&Db.Get().unlockedItemIDs.SequenceEqual(new[]{Registry.ID}),"duplicate menu or unlock");
    int basic=expansion?38:33;
    Check(recipes.Count==basic+extras.Count(available.Contains)&&!recipes.ContainsKey(Registry.Mug),"candidate count");
    Game.Instance=new Game();
    options.RequireArtifact=options.RequireKeepsake=true;
    known.Add(Registry.Mug);
    CheckSandbox();
    Check(!recipes.Values.Any(Recipes.Allowed),"mug revealed catalog");
    known.Add("artifact_teapot");known.Add("keepsake_megabrain");
    Check(Recipes.Allowed(recipes["artifact_teapot"])==!expansion&&Recipes.Allowed(recipes["keepsake_megabrain"]),"discovery");
    if(expansion)ArtifactSelector.Instance.analyzed.Add("artifact_teapot");
    Check(recipes.Values.Count(Recipes.Allowed)==2,"analysis or discovery");
    options.RequireArtifact=options.RequireKeepsake=false;
    CheckSandbox();
    Check(!Printer.Eligible(Registry.Mug)&&!Printer.Eligible("artifact_absent"),"invalid output");
    foreach(var pair in recipes){
     var r=pair.Value;
     var row=Catalog.Items.Single(item=>item[0]==pair.Key);
     string name=chinese?row[1]:row[5];
     Check(!string.IsNullOrWhiteSpace(name)&&r.description.Contains(name)&&
      r.description.Contains(chinese?"办公马克杯":"Office Mugs")&&
      r.description.Contains(chinese?"已去壳":"analyzed")==expansion&&
      r.description.Any(c=>c>='\u4e00'&&c<='\u9fff')==chinese,"recipe language "+pair.Key);
     Check(r.customName==(native?null:name),"recipe name "+pair.Key);
     bool allowed=!packs.ContainsKey(pair.Key)||Game.active.Contains(packs[pair.Key]);
     Check(Recipes.Ours(r)&&Recipes.Allowed(r)==allowed&&r.time==23.25f,"save filter "+pair.Key);
    }
    Check(recipes.Values.Count(Recipes.Allowed)==basic+extras.Count(Game.active.Contains),"save count");
   }
   Assets.prefabs["artifact_teapot"].forbidden=new[]{"future"};
   recipes.Clear();Recipes.Register();Game.active.Add("future");
   Check(!Recipes.Allowed(recipes["artifact_teapot"]),"forbidden DLC");
   Assets.prefabs["artifact_sink"].tags.Add(GameTags.HideFromSpawnTool);
   Assets.prefabs["artifact_blender"].tags.Add(GameTags.DeprecatedContent);
   CheckSandbox();
   return (expansion?"Spaced Out!":"Base game")+" "+game+" -> "+ModText.Title+" PASS: "+cases+" pack states, "+(expansion?"38–41":"33–36")+" outputs, menu, tech, perk, discovery, options, sandbox, snow globe, fresh/clean/mixed mugs and saved deliveries";
  }
 }
}
