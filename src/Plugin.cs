using System;
using System.Globalization;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace WeaponRangeHud
{
    [BepInPlugin(Id, "Weapon Range HUD", "0.2.9")]
    public sealed class Plugin : BaseUnityPlugin
    {
        internal const string Id = "com.jwolf.nuclearoption.weaponrangehud";
        internal static Plugin Instance;
        internal ConfigEntry<bool> ShowInfo, ShowRange, ShowArm;
        internal ConfigEntry<float> OffsetX, OffsetY, FontScale, NameOffsetY;
        private Harmony harmony;

        private void Awake()
        {
            Instance = this;
            ShowInfo = Config.Bind("HUD", "Enabled", true, "Show selected weapon statistics.");
            ShowRange = Config.Bind("HUD", "ShowRange", true, "Show fixed MIN/MAX targeting limits from the weapon definition, in km. Applies immediately.");
            ShowArm = Config.Bind("HUD", "ShowArmDelay", true, "Show configured arming delay, not a live countdown.");
            OffsetX = Config.Bind("Layout", "OffsetX", 0f, new ConfigDescription("Horizontal stats offset in HUD units. Applies immediately; constrained to the weapon box.", new AcceptableValueRange<float>(-50f, 50f)));
            OffsetY = Config.Bind("Layout", "OffsetY", 0f, new ConfigDescription("Upward stats offset in HUD units. Applies immediately; constrained to available space.", new AcceptableValueRange<float>(0f, 50f)));
            FontScale = Config.Bind("Layout", "FontScale", 0.95f, new ConfigDescription("Stats font size relative to the weapon name. Auto-shrinks if needed to fit. Applies immediately.", new AcceptableValueRange<float>(0.3f, 1f)));
            NameOffsetY = Config.Bind("Layout", "NameOffsetY", 0f, new ConfigDescription("Additional weapon-name vertical offset in HUD units; positive moves up. Applies immediately.", new AcceptableValueRange<float>(-20f, 20f)));
            harmony = new Harmony(Id);
            try
            {
                harmony.PatchAll();
                Logger.LogInfo("Weapon Range HUD loaded; HUD-only patch installed.");
            }
            catch (Exception ex) { Logger.LogError(ex); harmony.UnpatchSelf(); }
        }

        internal void Report(Exception ex) => Logger.LogError(ex);
        internal void ReportOverlay(string message) => Logger.LogInfo(message);

        private void OnDestroy()
        {
            harmony?.UnpatchSelf();
            foreach (var overlay in Resources.FindObjectsOfTypeAll<WeaponOverlay>())
                Destroy(overlay);
            Instance = null;
        }
    }

    [HarmonyPatch(typeof(WeaponStatus), "SetCurrentStation")]
    internal static class WeaponStatusPatch
    {
        private static void Postfix(WeaponStatus __instance)
        {
            if (Plugin.Instance == null) return;
            if (!__instance.GetComponent<WeaponOverlay>())
                __instance.gameObject.AddComponent<WeaponOverlay>();
        }
    }

    public sealed class WeaponOverlay : MonoBehaviour
    {
        private static readonly FieldInfo StationField = AccessTools.Field(typeof(WeaponStatus), "weaponStation");
        private static readonly FieldInfo NameField = AccessTools.Field(typeof(WeaponStatus), "nameText");
        private WeaponStatus indicator;
        private TextMeshProUGUI label;
        private HudPanelLayout layout;
        private WeaponInfo lastInfo;
        private string arm = "N/A";
        private float nextStatsRefresh;
        private bool failed;
        private bool reported;

        private void Awake()
        {
            indicator = GetComponent<WeaponStatus>();
            Plugin.Instance.ReportOverlay("Attached weapon stats to WeaponStatus.");
        }

        private void LateUpdate()
        {
            if (failed || Plugin.Instance == null) return;
            try { Refresh(); }
            catch (Exception ex)
            {
                failed = true;
                if (label) label.enabled = false;
                layout?.Restore();
                Plugin.Instance.Report(ex);
            }
        }

        private void Refresh()
        {
            var plugin = Plugin.Instance;
            var station = (WeaponStation)StationField.GetValue(indicator);
            var source = (TextMeshProUGUI)NameField.GetValue(indicator);
            var info = station?.WeaponInfo;
            bool visible = plugin.ShowInfo.Value && source && source.isActiveAndEnabled
                && info && !info.hideInDisplay && (plugin.ShowRange.Value || plugin.ShowArm.Value);
            if (!visible) { if (label) label.enabled = false; layout?.Restore(); return; }

            if (!label)
            {
                layout = new HudPanelLayout(indicator, source);
                // Create only a text object; never clone HUD scripts or event handlers.
                var go = new GameObject("WeaponRangeHud.Stats", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
                go.transform.SetParent(layout.Weapon, false);
                label = go.GetComponent<TextMeshProUGUI>();
                label.raycastTarget = false;
                label.richText = false;
                label.enableWordWrapping = false;
                label.overflowMode = TextOverflowModes.Truncate;
                label.alignment = TextAlignmentOptions.Center;
                label.enableAutoSizing = true;
                var rect = label.rectTransform;
                rect.anchorMin = new Vector2(0, 1);
                rect.anchorMax = new Vector2(1, 1);
                rect.pivot = new Vector2(0.5f, 1);
            }
            if (lastInfo != info || Time.unscaledTime >= nextStatsRefresh)
            {
                lastInfo = info;
                arm = ReadArmDelay(info);
                nextStatsRefresh = Time.unscaledTime + 1f;
            }
            label.font = source.font;
            label.fontSharedMaterial = source.fontSharedMaterial;
            label.fontSize = source.fontSize * plugin.FontScale.Value;
            label.fontSizeMax = source.fontSize * plugin.FontScale.Value;
            label.fontSizeMin = 1f;
            label.fontStyle = source.fontStyle;
            label.color = source.color;
            layout.Apply(label.rectTransform, 1, plugin.OffsetX.Value, plugin.OffsetY.Value, plugin.NameOffsetY.Value);
            string text = (plugin.ShowRange.Value ? RangeText(info) : "")
                + (plugin.ShowRange.Value && plugin.ShowArm.Value ? "  " : "")
                + (plugin.ShowArm.Value ? "ARM " + arm : "");
            if (label.text != text) label.text = text;
            label.enabled = true;
            if (!reported)
            {
                reported = true;
                plugin.ReportOverlay("Weapon stats label populated: " + text);
            }
        }

        private static bool Valid(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

        private static string Distance(float meters, bool allowZero = false)
            => Valid(meters) && (meters > 0 || (allowZero && meters == 0))
                ? (meters / 1000f).ToString("0.##", CultureInfo.InvariantCulture) : "--";

        private static string RangeText(WeaponInfo info)
        {
            // Read current definitions even while the same weapon remains selected.
            return "MIN " + Distance(info.targetRequirements.minRange, true)
                + "  MAX " + Distance(info.targetRequirements.maxRange) + " km";
        }

        private static string ReadArmDelay(WeaponInfo info)
        {
            if (!info.weaponPrefab) return "N/A";
            var prefab = info.weaponPrefab;
            // Launcher prefabs reference the actual missile through MissileDefinition.
            var launcher = prefab.GetComponentInChildren<MissileLauncher>(true);
            if (launcher)
            {
                var definition = AccessTools.Field(typeof(MissileLauncher), "missile").GetValue(launcher);
                if (definition == null) return "N/A";
                var missilePrefab = AccessTools.Field(typeof(UnitDefinition), "unitPrefab").GetValue(definition) as GameObject;
                if (missilePrefab) prefab = missilePrefab;
            }
            foreach (var component in prefab.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (!component) continue;
                var type = component.GetType();
                if (!(component is ARHSeeker) && !(component is SARHSeeker)
                    && !(component is OpticalSeeker) && !(component is OpticalSeekerBomb)
                    && !(component is BallisticMissileGuidance)) continue;
                var field = AccessTools.Field(type, "armDelay");
                if (field?.GetValue(component) is float delay && Valid(delay) && delay >= 0)
                    return delay.ToString("0.##", CultureInfo.InvariantCulture) + "s*";
            }
            return "N/A";
        }

        private void OnDisable() { if (label) label.enabled = false; layout?.Restore(); }
        private void OnDestroy() { layout?.Restore(); if (label) Destroy(label.gameObject); }
    }
}
