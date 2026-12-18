using System;
using System.Reflection;
using HarmonyLib;
using NuclearOption.PhysicalHUD;
using TMPro;
using UnityEngine;

namespace WeaponRangeHud
{
    [HarmonyPatch(typeof(PhysicalWeaponIndicator), "Initialize")]
    internal static class PhysicalWeaponPatch
    {
        private static void Postfix(PhysicalWeaponIndicator __instance)
        {
            if (Plugin.Instance == null) return;
            if (!__instance.GetComponent<PhysicalPanelPosition>())
                __instance.gameObject.AddComponent<PhysicalPanelPosition>();
            if (!__instance.GetComponent<PhysicalWeaponOverlay>())
                __instance.gameObject.AddComponent<PhysicalWeaponOverlay>();
        }
    }

    [HarmonyPatch(typeof(PhysicalCounterMeasureIndicator), "Initialize")]
    internal static class PhysicalCountermeasurePatch
    {
        private static void Postfix(PhysicalCounterMeasureIndicator __instance)
        {
            if (Plugin.Instance != null && !__instance.GetComponent<PhysicalPanelPosition>())
                __instance.gameObject.AddComponent<PhysicalPanelPosition>();
        }
    }

    // Docking owns the app transform. Offset its visual children so the game's
    // cached docking positions and rotations continue to work without modification.
    [DefaultExecutionOrder(1000)]
    public sealed class PhysicalPanelPosition : MonoBehaviour
    {
        private Transform[] children;
        private Vector3[] originalPositions;
        private Vector3 originalIconPosition;
        private Quaternion originalRotation;
        private Vector3 originalScale;
        private bool weapon;
        private bool failed;

        private void Awake()
        {
            try
            {
                var indicator = GetComponent<PhysicalWeaponIndicator>();
                weapon = indicator;
                var type = weapon ? typeof(PhysicalWeaponIndicator) : typeof(PhysicalCounterMeasureIndicator);
                var app = GetComponent(type);
                var field = AccessTools.Field(type, weapon ? "weaponImageRenderer" : "counterImage");
                var icon = (MeshRenderer)field.GetValue(app);
                if (!icon || !transform.parent || !icon.transform.IsChildOf(transform))
                    throw new InvalidOperationException("Physical HUD icon hierarchy could not be resolved.");
                originalIconPosition = transform.parent.InverseTransformPoint(icon.transform.position);
                originalRotation = transform.localRotation;
                originalScale = transform.localScale;
                children = new Transform[transform.childCount];
                originalPositions = new Vector3[children.Length];
                for (int i = 0; i < children.Length; i++)
                {
                    children[i] = transform.GetChild(i);
                    originalPositions[i] = children[i].localPosition;
                }
            }
            catch (Exception ex)
            {
                failed = true;
                Plugin.Instance.Report(new InvalidOperationException("Cannot position physical HUD panels.", ex));
            }
        }

        private void LateUpdate()
        {
            if (failed || Plugin.Instance == null) return;
            try
            {
                var plugin = Plugin.Instance;
                if (!plugin.ShowInfo.Value || !plugin.PanelsAtTop.Value)
                {
                    Restore();
                    return;
                }
                // App axes stay aligned with its parent during HUD/visor docking.
                // Use local coordinates, avoiding the animated app world position.
                var delta = new Vector3((weapon ? 1 : -1) * plugin.PanelHorizontal.Value - originalIconPosition.x,
                    plugin.PanelHeight.Value - originalIconPosition.y, 0);
                var shift = Quaternion.Inverse(originalRotation) * delta;
                shift = new Vector3(shift.x / originalScale.x, shift.y / originalScale.y, shift.z / originalScale.z);
                for (int i = 0; i < children.Length; i++)
                    if (children[i]) children[i].localPosition = originalPositions[i] + shift;
            }
            catch (Exception ex)
            {
                failed = true;
                Restore();
                Plugin.Instance.Report(new InvalidOperationException("Physical HUD panel positioning failed.", ex));
            }
        }

        internal void Restore()
        {
            if (children == null) return;
            for (int i = 0; i < children.Length; i++)
                if (children[i]) children[i].localPosition = originalPositions[i];
        }

        private void OnDisable() => Restore();
        private void OnDestroy() => Restore();
    }

    [DefaultExecutionOrder(1100)]
    public sealed class PhysicalWeaponOverlay : MonoBehaviour
    {
        private static readonly FieldInfo NameField = AccessTools.Field(typeof(PhysicalWeaponIndicator), "weaponNameText");
        private static readonly FieldInfo AmmoField = AccessTools.Field(typeof(PhysicalWeaponIndicator), "weaponAmmoText");
        private static readonly FieldInfo IconField = AccessTools.Field(typeof(PhysicalWeaponIndicator), "weaponImageRenderer");
        private static readonly FieldInfo StationField = AccessTools.Field(typeof(PhysicalWeaponIndicator), "activeStation");
        private PhysicalWeaponIndicator indicator;
        private TextMeshPro source;
        private TextMeshPro ammo;
        private MeshRenderer icon;
        private TextMeshPro label;
        private WeaponInfo lastInfo;
        private string range = "";
        private string arm = "N/A";
        private float nextRefresh;
        private bool failed;
        private bool reported;

        private void Awake()
        {
            try
            {
                indicator = GetComponent<PhysicalWeaponIndicator>();
                source = (TextMeshPro)NameField.GetValue(indicator);
                ammo = (TextMeshPro)AmmoField.GetValue(indicator);
                icon = (MeshRenderer)IconField.GetValue(indicator);
                if (!source || !ammo || !icon) throw new InvalidOperationException("Physical weapon text or icon is missing.");
                Plugin.Instance.ReportOverlay("Attached weapon stats to PhysicalWeaponIndicator.");
            }
            catch (Exception ex)
            {
                failed = true;
                Plugin.Instance.Report(new InvalidOperationException("Cannot attach physical weapon range display.", ex));
            }
        }

        private void LateUpdate()
        {
            if (failed || Plugin.Instance == null) return;
            try { Refresh(); }
            catch (Exception ex)
            {
                failed = true;
                Hide();
                Plugin.Instance.Report(new InvalidOperationException("Physical weapon range display failed.", ex));
            }
        }

        private void Refresh()
        {
            var plugin = Plugin.Instance;
            var station = (WeaponStation)StationField.GetValue(indicator);
            var info = station?.WeaponInfo;
            if (!plugin.ShowInfo.Value || !indicator.isActiveAndEnabled || !source || !source.isActiveAndEnabled
                || !source.renderer.enabled || !info || info.hideInDisplay || station.Cargo)
            {
                Hide();
                return;
            }
            if (lastInfo != info || Time.unscaledTime >= nextRefresh)
            {
                lastInfo = info;
                range = WeaponOverlay.RangeText(info);
                arm = WeaponOverlay.ReadArmDelay(info);
                nextRefresh = Time.unscaledTime + 1f;
            }
            string text = StatsText.Format(plugin.PhysicalShowRange.Value ? range : "", arm, plugin.PhysicalShowArm.Value);
            if (text.Length == 0) { Hide(); return; }
            if (!label)
            {
                var go = new GameObject("WeaponRangeHud.PhysicalStats", typeof(RectTransform), typeof(TextMeshPro));
                go.layer = source.gameObject.layer;
                go.transform.SetParent(source.transform, false);
                label = go.GetComponent<TextMeshPro>();
                label.richText = false;
                label.textWrappingMode = TextWrappingModes.NoWrap;
                label.overflowMode = TextOverflowModes.Truncate;
                label.alignment = TextAlignmentOptions.Bottom;
                label.enableAutoSizing = true;
                label.raycastTarget = false;
                label.renderer.sortingLayerID = source.renderer.sortingLayerID;
                label.renderer.sortingOrder = source.renderer.sortingOrder;
                label.renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                label.renderer.receiveShadows = false;
            }
            label.font = source.font;
            label.fontSharedMaterial = source.fontSharedMaterial;
            label.color = source.color;
            label.fontStyle = source.fontStyle;
            label.fontSizeMax = source.fontSize * plugin.PhysicalFontScale.Value;
            label.fontSizeMin = source.fontSize * 0.3f;
            label.fontSize = label.fontSizeMax;
            var rect = label.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0, 0.5f);
            rect.sizeDelta = new Vector2(source.rectTransform.rect.width, source.rectTransform.rect.height);
            if (plugin.RangePlacement.Value == PhysicalRangePlacement.BelowInfo)
            {
                label.alignment = TextAlignmentOptions.TopLeft;
                rect.pivot = new Vector2(0, 1);
                float infoBottom = source.transform.InverseTransformPoint(
                    ammo.transform.TransformPoint(new Vector3(0, ammo.textBounds.min.y, 0))).y;
                rect.anchoredPosition = new Vector2(source.rectTransform.rect.xMin + plugin.PhysicalOffsetX.Value * 0.1f,
                    infoBottom - source.fontSize * 0.04f + plugin.PhysicalOffsetY.Value * 0.1f);
            }
            else
            {
                label.alignment = TextAlignmentOptions.Bottom;
                rect.pivot = new Vector2(0.5f, 0);
                // Project the icon bounds into the text's coordinates so the line
                // stays centered above the artwork through scaling and docking.
                var iconToText = source.transform.worldToLocalMatrix * icon.transform.localToWorldMatrix;
                var bounds = icon.localBounds;
                var center = iconToText.MultiplyPoint3x4(bounds.center);
                var horizontalExtent = iconToText.MultiplyVector(new Vector3(bounds.extents.x, 0, 0));
                var verticalExtent = iconToText.MultiplyVector(new Vector3(0, bounds.extents.y, 0));
                var depthExtent = iconToText.MultiplyVector(new Vector3(0, 0, bounds.extents.z));
                float iconTop = center.y + Mathf.Abs(horizontalExtent.y)
                    + Mathf.Abs(verticalExtent.y) + Mathf.Abs(depthExtent.y);
                rect.anchoredPosition = new Vector2(center.x + plugin.PhysicalOffsetX.Value * 0.1f,
                    iconTop + source.fontSize * 0.04f + plugin.PhysicalOffsetY.Value * 0.1f);
            }
            if (label.text != text) label.text = text;
            label.enabled = true;
            label.renderer.enabled = true;
            if (!reported)
            {
                reported = true;
                Plugin.Instance.ReportOverlay("Physical weapon stats populated: " + text);
            }
        }

        internal void Hide()
        {
            if (label) { label.enabled = false; label.renderer.enabled = false; }
        }

        private void OnDisable() => Hide();
        private void OnDestroy() { if (label) Destroy(label.gameObject); }
    }
}
