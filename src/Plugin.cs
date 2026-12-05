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
    [BepInPlugin(Id, "Weapon Range HUD", "0.2.1")]
    public sealed class Plugin : BaseUnityPlugin
    {
        internal const string Id = "com.jwolf.nuclearoption.weaponrangehud";
        internal static Plugin Instance;
        internal ConfigEntry<bool> ShowInfo, ShowRange, ShowArm;
        internal ConfigEntry<float> OffsetX, OffsetY;
        private Harmony harmony;

        private void Awake()
        {
            Instance = this;
            ShowInfo = Config.Bind("HUD", "Enabled", true, "Show selected weapon statistics.");
            ShowRange = Config.Bind("HUD", "ShowRange", true, "Show min/max range and NEZ in km; use the game's live calculation when available.");
            ShowArm = Config.Bind("HUD", "ShowArmDelay", true, "Show configured arming delay, not a live countdown.");
            OffsetX = Config.Bind("Layout", "OffsetX", 0f, "Horizontal adjustment from the weapon panel center.");
            OffsetY = Config.Bind("Layout", "OffsetY", 0f, "Vertical adjustment within the added stats area.");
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
            LiveRanges.Clear();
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
                layout = new HudPanelLayout(indicator);
                // Create only a text object; never clone HUD scripts or event handlers.
                var go = new GameObject("WeaponRangeHud.Stats", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
                go.transform.SetParent(layout.Weapon, false);
                label = go.GetComponent<TextMeshProUGUI>();
                label.raycastTarget = false;
                label.richText = false;
                label.enableWordWrapping = false;
                label.overflowMode = TextOverflowModes.Truncate;
                label.alignment = TextAlignmentOptions.Top;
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
            label.fontSize = source.fontSize;
            label.fontSizeMax = source.fontSize;
            label.fontSizeMin = source.fontSize * 0.6f;
            label.fontStyle = source.fontStyle;
            label.color = source.color;
            int lines = (plugin.ShowRange.Value ? 2 : 0) + (plugin.ShowArm.Value ? 1 : 0);
            float padding = source.fontSize * 0.3f;
            float height = source.fontSize * 1.5f * lines + padding * 2;
            layout.Apply(height, label.rectTransform);
            label.rectTransform.sizeDelta = new Vector2(-padding * 2, height - padding * 2);
            label.rectTransform.anchoredPosition = new Vector2(plugin.OffsetX.Value, -layout.OriginalHeight - padding + plugin.OffsetY.Value);
            string text = (plugin.ShowRange.Value ? RangeText(station, info) : "")
                + (plugin.ShowRange.Value && plugin.ShowArm.Value ? "\n" : "")
                + (plugin.ShowArm.Value ? "ARM DELAY " + arm : "");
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
                ? (meters / 1000f).ToString("0.##", CultureInfo.InvariantCulture) + " km" : "N/A";

        private static string RangeText(WeaponStation station, WeaponInfo info)
        {
            if (LiveRanges.TryGet(station, out float min, out float max, out float nez))
                return "MIN " + Distance(min, true) + "  MAX " + Distance(max)
                    + "\nNEZ " + Distance(nez, true) + " (live)";
            // Read current definitions even while the same weapon remains selected.
            return "MIN " + Distance(info.targetRequirements.minRange, true)
                + "  MAX " + Distance(info.targetRequirements.maxRange) + "\nNEZ N/A (nom.)";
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
                    return delay.ToString("0.##", CultureInfo.InvariantCulture) + " s*";
            }
            return "N/A";
        }

        private void OnDisable() { if (label) label.enabled = false; layout?.Restore(); }
        private void OnDestroy() { layout?.Restore(); if (label) Destroy(label.gameObject); }
    }
}
