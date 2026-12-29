using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace Solemn {
 internal static class PreviewCompatibility {
  const string Provider = "CanisMinor.ModListPreviews";
  const string Item = "3864638903";
  const string Tag = "[SolemnPreview] ";
  static bool announced;

  // This is the preview provider's source selector, not Klei's subscription state.
  // Its local branch owns the texture and handles caching and refreshes.
  internal static void Install(Harmony harmony, IReadOnlyList<KMod.Mod> mods) {
   try {
    foreach (var m in mods) {
     if (m == null || m.staticID != Provider || m.loaded_mod_data == null ||
         m.loaded_mod_data.dlls == null) continue;
     foreach (var dll in m.loaded_mod_data.dlls) {
      var service = dll.GetType("ModListPreviews.PreviewService", false);
      if (service == null) continue;
      var target = service.GetMethod("IsSteam", BindingFlags.Static | BindingFlags.NonPublic,
         null, new Type[] { typeof(KMod.Mod) }, null);
      if (target == null || target.ReturnType != typeof(bool)) {
       Debug.LogWarning(Tag + "Unrecognized preview provider. Keeping its default behaviour.");
       return;
      }
      harmony.Patch(target, postfix: new HarmonyMethod(typeof(PreviewCompatibility), "PreferLocal"));
      Debug.Log(Tag + "Mod List Previews integration active.");
      return;
     }
    }
   } catch (Exception ex) {
    Debug.LogWarning(Tag + "Optional preview integration skipped: " + ex.Message);
   }
  }

  static void PreferLocal(KMod.Mod __0, ref bool __result) {
   if (!__result || __0 == null || __0.label.id != Item || __0.staticID != "SolemnCreations") return;
   try {
    if (!File.Exists(Path.Combine(__0.ContentPath, "preview.png"))) return;
    __result = false;
    if (!announced) {
     announced = true;
     Debug.Log(Tag + "Using bundled preview.png for " + Item);
    }
   } catch (Exception ex) {
    if (!announced) {
     announced = true;
     Debug.LogWarning(Tag + "Keeping Workshop preview: " + ex.Message);
    }
   }
  }
 }
}
