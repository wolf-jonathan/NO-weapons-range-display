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
    [BepInPlugin(Id, "Weapon Range HUD", "0.3.0")]
    public sealed class Plugin : BaseUnityPlugin
    {
        internal const string Id = "com.jwolf.nuclearoption.weaponrangehud";
        internal static Plugin Instance;
        internal ConfigEntry<bool> ShowInfo, ShowRange, ShowArm;
        internal ConfigEntry<bool> ShowVanillaPanel, ShowVanillaStats;
        internal ConfigEntry<float> OffsetX, OffsetY, FontScale, NameOffsetY;
        internal ConfigEntry<bool> PanelsAtTop;
        internal ConfigEntry<float> PanelHorizontal, PanelHeight;
        private Harmony harmony;

        private void Awake()
        {
            Instance = this;
            ShowInfo = Config.Bind("HUD", "Enabled", true, "Show selected weapon statistics.");
            ShowRange = Config.Bind("HUD", "ShowRange", true, "Show fixed MIN/MAX targeting limits from the weapon definition, in km. Applies immediately.");
            ShowArm = Config.Bind("HUD", "ShowArmDelay", true, "Show configured arming delay, not a live countdown.");
            ShowVanillaPanel = Config.Bind("HUD", "ShowVanillaPanel", true, "Show the vanilla top-right weapon and countermeasure panel alongside the physical HUD. Applies immediately. Disabling this mod restores the game's panel visibility setting.");
            ShowVanillaStats = Config.Bind("HUD", "ShowVanillaStats", true, "Show range and supported arming statistics on the vanilla top-right weapon panel whenever it is visible. ShowRange and ShowArmDelay also apply. Applies immediately.");
            PanelsAtTop = Config.Bind("Layout", "PanelsAtTop", true, "Place the physical HUD weapon and countermeasure icons symmetrically at the top. Disable to restore their stock positions. Applies immediately.");
            PanelHorizontal = Config.Bind("Layout", "PanelHorizontal", 22f, new ConfigDescription("Distance of each top icon from the HUD center, in physical HUD units.", new AcceptableValueRange<float>(10f, 40f)));
            PanelHeight = Config.Bind("Layout", "PanelHeight", 17f, new ConfigDescription("Height of both top icons above the HUD center, in physical HUD units.", new AcceptableValueRange<float>(5f, 30f)));
            OffsetX = Config.Bind("Layout", "OffsetX", 0f, new ConfigDescription("Horizontal stats offset in HUD units. Applies immediately; constrained to the weapon box.", new AcceptableValueRange<float>(-50f, 50f)));
            OffsetY = Config.Bind("Layout", "OffsetY", 0f, new ConfigDescription("Vertical stats offset in HUD units; positive moves up, negative down. Applies immediately; constrained to the weapon box. Large offsets may overlap the icon.", new AcceptableValueRange<float>(-50f, 50f)));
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
            var hud = SceneSingleton<CombatHUD>.i;
            if (hud) hud.RefreshSettings();
            foreach (var panel in Resources.FindObjectsOfTypeAll<PhysicalPanelPosition>())
            {
                panel.Restore();
                Destroy(panel);
            }
            foreach (var overlay in Resources.FindObjectsOfTypeAll<PhysicalWeaponOverlay>())
            {
                overlay.Hide();
                Destroy(overlay);
            }
            foreach (var overlay in Resources.FindObjectsOfTypeAll<WeaponOverlay>())
                Destroy(overlay);
            Instance = null;
        }
    }

    [HarmonyPatch(typeof(CombatHUD), "LateUpdate")]
    internal static class VanillaPanelPatch
    {
        private static void Postfix(GameObject ___topRightPanel)
        {
            var plugin = Plugin.Instance;
            if (plugin == null || !___topRightPanel) return;
            bool visible = plugin.ShowInfo.Value ? plugin.ShowVanillaPanel.Value : PlayerSettings.hudWeapons == 1;
            if (___topRightPanel.activeSelf != visible) ___topRightPanel.SetActive(visible);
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
        private string range = "";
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
            if (info && (lastInfo != info || Time.unscaledTime >= nextStatsRefresh))
            {
                lastInfo = info;
                arm = ReadArmDelay(info);
                range = RangeText(info);
                nextStatsRefresh = Time.unscaledTime + 1f;
            }
            string text = info ? StatsText.Format(plugin.ShowRange.Value ? range : "", arm, plugin.ShowArm.Value) : "";
            bool visible = plugin.ShowInfo.Value && plugin.ShowVanillaStats.Value && source && source.isActiveAndEnabled
                && info && !info.hideInDisplay && text.Length > 0;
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
                label.textWrappingMode = TextWrappingModes.NoWrap;
                label.overflowMode = TextOverflowModes.Truncate;
                label.alignment = TextAlignmentOptions.Center;
                label.enableAutoSizing = true;
                var rect = label.rectTransform;
                rect.anchorMin = new Vector2(0, 1);
                rect.anchorMax = new Vector2(1, 1);
                rect.pivot = new Vector2(0.5f, 1);
            }
            label.font = source.font;
            label.fontSharedMaterial = source.fontSharedMaterial;
            label.fontSize = source.fontSize * plugin.FontScale.Value;
            label.fontSizeMax = source.fontSize * plugin.FontScale.Value;
            label.fontSizeMin = 1f;
            label.fontStyle = source.fontStyle;
            label.color = source.color;
            layout.Apply(label.rectTransform, 1, plugin.OffsetX.Value, plugin.OffsetY.Value, plugin.NameOffsetY.Value);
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
                ? (meters / 1000f).ToString("0.##", CultureInfo.InvariantCulture) : "N/A";

        internal static string RangeText(WeaponInfo info)
        {
            // Read current definitions even while the same weapon remains selected.
            return "MIN " + Distance(info.targetRequirements.minRange, true)
                + " km  MAX " + Distance(info.targetRequirements.maxRange) + " km";
        }

        internal static string ReadArmDelay(WeaponInfo info)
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
                    return delay.ToString("0.##", CultureInfo.InvariantCulture) + "s";
            }
            return "N/A";
        }

        private void OnDisable() { if (label) label.enabled = false; layout?.Restore(); }
        private void OnDestroy() { layout?.Restore(); if (label) Destroy(label.gameObject); }
    }
}
