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
    [BepInPlugin(Id, "Weapon Range HUD", "0.1.1")]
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
            ShowRange = Config.Bind("HUD", "ShowRange", true, "Show nominal targeting range in km.");
            ShowArm = Config.Bind("HUD", "ShowArmDelay", true, "Show configured arming delay, not a live countdown.");
            OffsetX = Config.Bind("HUD", "OffsetX", 0f, "Horizontal offset from weapon name, in HUD canvas units.");
            OffsetY = Config.Bind("HUD", "OffsetY", -28f, "Vertical offset from weapon name, in HUD canvas units.");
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
        private WeaponInfo lastInfo;
        private string range = "N/A", arm = "N/A";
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
            if (!visible) { if (label) label.enabled = false; return; }

            if (!label)
            {
                // Create only a text object; never clone HUD scripts or event handlers.
                var go = new GameObject("WeaponRangeHud.Stats", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
                go.transform.SetParent(source.transform, false);
                label = go.GetComponent<TextMeshProUGUI>();
                label.raycastTarget = false;
                label.richText = false;
                label.enableWordWrapping = false;
                label.overflowMode = TextOverflowModes.Overflow;
                label.alignment = TextAlignmentOptions.TopLeft;
                var rect = label.rectTransform;
                rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
                rect.pivot = new Vector2(0, 1);
                rect.sizeDelta = new Vector2(650, 40);
            }
            if (lastInfo != info)
            {
                lastInfo = info;
                float maxRange = info.targetRequirements.maxRange;
                range = Valid(maxRange) && maxRange > 0 ? (maxRange / 1000f).ToString("0.##", CultureInfo.InvariantCulture) + " km" : "N/A";
                arm = ReadArmDelay(info);
            }
            label.font = source.font;
            label.fontSharedMaterial = source.fontSharedMaterial;
            label.fontSize = source.fontSize;
            label.fontStyle = source.fontStyle;
            label.color = source.color;
            label.rectTransform.anchoredPosition = new Vector2(plugin.OffsetX.Value, plugin.OffsetY.Value);
            string text = (plugin.ShowRange.Value ? "RNG (nom.) " + range : "")
                + (plugin.ShowRange.Value && plugin.ShowArm.Value ? "   " : "")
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

        private void OnDisable() { if (label) label.enabled = false; }
        private void OnDestroy() { if (label) Destroy(label.gameObject); }
    }
}
