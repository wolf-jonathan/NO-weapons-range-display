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
    public enum PhysicalRangePlacement { AboveIcon, BelowInfo }

    [BepInPlugin(Id, "Weapon Range HUD", "0.3.1")]
    public sealed class Plugin : BaseUnityPlugin
    {
        internal const string Id = "com.jwolf.nuclearoption.weaponrangehud";
        internal static Plugin Instance;
        internal ConfigEntry<bool> ShowInfo, PhysicalShowRange, PhysicalShowArm, VanillaShowRange, VanillaShowArm;
        internal ConfigEntry<bool> ShowVanillaPanel, ShowVanillaStats;
        internal ConfigEntry<float> PhysicalOffsetX, PhysicalOffsetY, PhysicalFontScale;
        internal ConfigEntry<float> VanillaOffsetX, VanillaOffsetY, VanillaFontScale, VanillaNameOffsetY;
        internal ConfigEntry<PhysicalRangePlacement> RangePlacement;
        internal ConfigEntry<bool> PanelsAtTop;
        internal ConfigEntry<float> PanelHorizontal, PanelHeight;
        private Harmony harmony;

        private void Awake()
        {
            Instance = this;
            Configure();
            harmony = new Harmony(Id);
            try
            {
                harmony.PatchAll();
                Logger.LogInfo("Weapon Range HUD loaded; HUD-only patch installed.");
            }
            catch (Exception ex) { Logger.LogError(ex); harmony.UnpatchSelf(); }
        }

        private void Configure()
        {
            bool saveOnChange = Config.SaveOnConfigSet;
            Config.SaveOnConfigSet = false;
            // Bind the former entries to read saved values before moving them.
            var enabled = Config.Bind("HUD", "Enabled", true);
            var range = Config.Bind("HUD", "ShowRange", true);
            var arm = Config.Bind("HUD", "ShowArmDelay", true);
            var panel = Config.Bind("HUD", "ShowVanillaPanel", true);
            var stats = Config.Bind("HUD", "ShowVanillaStats", true);
            var top = Config.Bind("Layout", "PanelsAtTop", true);
            var horizontal = Config.Bind("Layout", "PanelHorizontal", 22f);
            var height = Config.Bind("Layout", "PanelHeight", 17f);
            var offsetX = Config.Bind("Layout", "OffsetX", 0f);
            var offsetY = Config.Bind("Layout", "OffsetY", 0f);
            var font = Config.Bind("Layout", "FontScale", 0.95f);
            var nameOffset = Config.Bind("Layout", "NameOffsetY", 0f);

            ShowInfo = BindMigrated("General", "Enabled", enabled.Value, true, "Enable this mod's display changes. Applies immediately.");
            PhysicalShowRange = BindMigrated("Physical HUD", "ShowRange", range.Value, true, "Show MIN/MAX targeting limits on the physical HUD, in km.");
            PhysicalShowArm = BindMigrated("Physical HUD", "ShowArmDelay", arm.Value, true, "Show supported configured arming delays on the physical HUD.");
            RangePlacement = Config.Bind("Physical HUD", "RangePlacement", PhysicalRangePlacement.AboveIcon, "Place the statistics above the weapon icon or below the native weapon name and ammunition text. Applies immediately.");
            PhysicalOffsetX = BindMigrated("Physical HUD", "OffsetX", offsetX.Value, 0f, new ConfigDescription("Horizontal statistics offset. Each setting unit is 0.1 physical HUD units.", new AcceptableValueRange<float>(-50f, 50f)));
            PhysicalOffsetY = BindMigrated("Physical HUD", "OffsetY", offsetY.Value, 0f, new ConfigDescription("Vertical statistics offset. Positive moves up. Each setting unit is 0.1 physical HUD units.", new AcceptableValueRange<float>(-50f, 50f)));
            PhysicalFontScale = BindMigrated("Physical HUD", "FontScale", font.Value, 0.95f, new ConfigDescription("Physical HUD statistics font size relative to the native weapon name. Auto-shrinks to fit.", new AcceptableValueRange<float>(0.3f, 1f)));
            PanelsAtTop = BindMigrated("Physical HUD", "PanelsAtTop", top.Value, true, "Place weapon and countermeasure icons symmetrically at the top. Disable to restore stock positions.");
            PanelHorizontal = BindMigrated("Physical HUD", "PanelHorizontal", horizontal.Value, 22f, new ConfigDescription("Distance of each top icon from the HUD center, in physical HUD units.", new AcceptableValueRange<float>(10f, 40f)));
            PanelHeight = BindMigrated("Physical HUD", "PanelHeight", height.Value, 17f, new ConfigDescription("Height of both top icons above the HUD center, in physical HUD units.", new AcceptableValueRange<float>(5f, 30f)));

            ShowVanillaPanel = BindMigrated("Vanilla Panel", "ShowPanel", panel.Value, true, "Show the vanilla top-right weapon and countermeasure panel alongside the physical HUD. Disabling this mod restores the game's visibility setting.");
            ShowVanillaStats = BindMigrated("Vanilla Panel", "ShowStats", stats.Value, true, "Show additional statistics on the visible vanilla panel.");
            VanillaShowRange = BindMigrated("Vanilla Panel", "ShowRange", range.Value, true, "Show MIN/MAX targeting limits on the vanilla panel, in km.");
            VanillaShowArm = BindMigrated("Vanilla Panel", "ShowArmDelay", arm.Value, true, "Show supported configured arming delays on the vanilla panel.");
            VanillaOffsetX = BindMigrated("Vanilla Panel", "OffsetX", offsetX.Value, 0f, new ConfigDescription("Horizontal statistics offset in canvas HUD units, constrained to the weapon box.", new AcceptableValueRange<float>(-50f, 50f)));
            VanillaOffsetY = BindMigrated("Vanilla Panel", "OffsetY", offsetY.Value, 0f, new ConfigDescription("Vertical statistics offset in canvas HUD units. Positive moves up. Constrained to the weapon box.", new AcceptableValueRange<float>(-50f, 50f)));
            VanillaFontScale = BindMigrated("Vanilla Panel", "FontScale", font.Value, 0.95f, new ConfigDescription("Vanilla statistics font size relative to the weapon name. Auto-shrinks to fit.", new AcceptableValueRange<float>(0.3f, 1f)));
            VanillaNameOffsetY = BindMigrated("Vanilla Panel", "NameOffsetY", nameOffset.Value, 0f, new ConfigDescription("Additional vanilla weapon-name offset in canvas HUD units. Positive moves up.", new AcceptableValueRange<float>(-20f, 20f)));

            foreach (var entry in new ConfigEntryBase[] { enabled, range, arm, panel, stats, top, horizontal, height, offsetX, offsetY, font, nameOffset })
                Config.Remove(entry.Definition);
            Config.SaveOnConfigSet = saveOnChange;
            Config.Save();
        }

        private ConfigEntry<T> BindMigrated<T>(string section, string key, T previousValue, T defaultValue, string description)
            => BindMigrated(section, key, previousValue, defaultValue, new ConfigDescription(description));

        private ConfigEntry<T> BindMigrated<T>(string section, string key, T previousValue, T defaultValue, ConfigDescription description)
        {
            // Read the migrated or independently saved value, then bind with the
            // factory default so Configuration Manager's Reset stays meaningful.
            var migrated = Config.Bind(section, key, previousValue, description);
            T savedValue = migrated.Value;
            Config.Remove(migrated.Definition);
            var entry = Config.Bind(section, key, defaultValue, description);
            entry.Value = savedValue;
            return entry;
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
            string text = info ? StatsText.Format(plugin.VanillaShowRange.Value ? range : "", arm, plugin.VanillaShowArm.Value) : "";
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
            label.fontSize = source.fontSize * plugin.VanillaFontScale.Value;
            label.fontSizeMax = source.fontSize * plugin.VanillaFontScale.Value;
            label.fontSizeMin = 1f;
            label.fontStyle = source.fontStyle;
            label.color = source.color;
            layout.Apply(label.rectTransform, 1, plugin.VanillaOffsetX.Value, plugin.VanillaOffsetY.Value, plugin.VanillaNameOffsetY.Value);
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
