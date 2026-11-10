using CykModUI;
using HarmonyLib;
using KMod;

namespace CykModUIDemo
{
    public sealed class ModEntry : UserMod2
    {
        public override void OnLoad(Harmony harmony)
        {
            base.OnLoad(harmony);
            InputIntegration.Install();
        }
    }
}
