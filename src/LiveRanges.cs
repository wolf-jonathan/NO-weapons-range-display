using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;

namespace WeaponRangeHud
{
    // Observe the game's completed calculation; never run a second simulation.
    [HarmonyPatch(typeof(HUDMissileState), "CalcWeaponRange")]
    internal static class LiveRanges
    {
        private static readonly FieldInfo Timestamp = AccessTools.Field(typeof(HUDMissileState), "lastWeaponRangeCalc");
        private static readonly FieldInfo Station = AccessTools.Field(typeof(HUDMissileState), "weaponStation");
        private static readonly FieldInfo Prefab = AccessTools.Field(typeof(HUDMissileState), "prefabMissile");
        private static readonly FieldInfo Targets = AccessTools.Field(typeof(HUDWeaponState), "targetList");
        private static readonly FieldInfo ActiveState = AccessTools.Field(typeof(CombatHUD), "weaponState");
        private static readonly FieldInfo Min = AccessTools.Field(typeof(HUDMissileState), "minRange");
        private static readonly FieldInfo Max = AccessTools.Field(typeof(HUDMissileState), "maxRange");
        private static readonly FieldInfo Nez = AccessTools.Field(typeof(HUDMissileState), "noEscapeRange");
        private static HUDMissileState state;
        private static WeaponStation station;
        private static WeaponInfo info;
        private static readonly List<Unit> targets = new List<Unit>();
        private static float min, max, nez;

        private static void Prefix(HUDMissileState __instance, out float __state)
            => __state = (float)Timestamp.GetValue(__instance);

        private static void Postfix(HUDMissileState __instance, float __state)
        {
            // The method also returns early for throttling, no targets, or no ammo.
            if ((float)Timestamp.GetValue(__instance) == __state) return;
            Clear();
            if (!(Prefab.GetValue(__instance) is Missile missile) || !missile) return;
            state = __instance;
            station = (WeaponStation)Station.GetValue(state);
            info = station?.WeaponInfo;
            min = (float)Min.GetValue(state);
            max = (float)Max.GetValue(state);
            nez = (float)Nez.GetValue(state);
            targets.AddRange((List<Unit>)Targets.GetValue(state));
        }

        internal static void Clear()
        {
            state = null;
            station = null;
            info = null;
            targets.Clear();
        }

        internal static bool TryGet(WeaponStation selected, out float minimum, out float maximum, out float noEscape)
        {
            minimum = maximum = noEscape = 0;
            var hud = SceneSingleton<CombatHUD>.i;
            if (!state || !hud || (HUDWeaponState)ActiveState.GetValue(hud) != state || station != selected
                || selected == null || selected.Ammo <= 0 || info != selected.WeaponInfo) return false;
            var currentTargets = (List<Unit>)Targets.GetValue(state);
            if (currentTargets == null || targets.Count == 0 || currentTargets.Count != targets.Count) return false;
            for (int i = 0; i < targets.Count; i++)
                if (!targets[i] || currentTargets[i] != targets[i]) return false;
            minimum = min;
            maximum = max;
            noEscape = nez;
            return true;
        }
    }

    [HarmonyPatch(typeof(HUDMissileState), "SetHUDWeaponState")]
    internal static class ResetLiveRanges
    {
        private static void Prefix() => LiveRanges.Clear();
    }

    [HarmonyPatch(typeof(HUDMissileState), "ResetRange")]
    internal static class ResetNominalRanges
    {
        private static void Prefix() => LiveRanges.Clear();
    }
}
