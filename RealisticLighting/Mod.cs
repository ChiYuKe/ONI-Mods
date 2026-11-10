using HarmonyLib;
using KMod;
using UnityEngine;

namespace RealisticLighting
{
    public sealed class Mod : UserMod2
    {
        public override void OnLoad(Harmony harmony)
        {
            base.OnLoad(harmony);
            RealisticLightingSettings.Load();
            harmony.PatchAll(typeof(Mod).Assembly);
            LightingBootstrap.Create();
            Debug.Log("[RealisticLighting] Loaded");
        }
    }
}
