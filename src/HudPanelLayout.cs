using System;
using System.Collections.Generic;
using HarmonyLib;
using TMPro;
using UnityEngine;

namespace WeaponRangeHud
{
    // Own only the geometry changed by this mod; restore it when the overlay hides.
    internal sealed class HudPanelLayout
    {
        private sealed class Geometry
        {
            internal readonly RectTransform Rect;
            private readonly Vector2 min, max, position, size;
            internal Geometry(RectTransform rect)
            {
                Rect = rect;
                min = rect.anchorMin; max = rect.anchorMax;
                position = rect.anchoredPosition; size = rect.sizeDelta;
            }
            internal void Restore()
            {
                if (!Rect) return;
                Rect.anchorMin = min; Rect.anchorMax = max;
                Rect.sizeDelta = size; Rect.anchoredPosition = position;
            }
        }

        private readonly RectTransform weapon, cm, capacitor;
        private readonly List<Geometry> originals = new List<Geometry>();
        private bool expanded;
        private float appliedHeight;
        internal float OriginalHeight { get; private set; }
        internal RectTransform Weapon => weapon;

        internal HudPanelLayout(WeaponStatus status)
        {
            var hud = SceneSingleton<CombatHUD>.i;
            var root = ((GameObject)AccessTools.Field(typeof(CombatHUD), "topRightPanel").GetValue(hud)).transform;
            weapon = ((GameObject)AccessTools.Field(typeof(WeaponStatus), "weaponPanel").GetValue(status)).GetComponent<RectTransform>();
            cm = ((GameObject)AccessTools.Field(typeof(CombatHUD), "countermeasureBackground").GetValue(hud)).GetComponent<RectTransform>();
            var charge = root.GetComponentInChildren<ChargeIndicator>(true);
            if (!weapon || !cm || !charge) throw new InvalidOperationException("HUD panel layout: weapon, CM or capacitor panel missing.");
            var bar = (UnityEngine.UI.Image)AccessTools.Field(typeof(ChargeIndicator), "chargeBar").GetValue(charge);
            var readout = (TMP_Text)AccessTools.Field(typeof(ChargeIndicator), "readout").GetValue(charge);
            // Move the shared bar/readout container, rather than the charge text alone.
            var common = bar.transform;
            while (common && !readout.transform.IsChildOf(common)) common = common.parent;
            capacitor = common as RectTransform;
            if (!capacitor || capacitor == root || !capacitor.IsChildOf(root)
                || weapon == cm || capacitor.IsChildOf(weapon) || capacitor.IsChildOf(cm))
                throw new InvalidOperationException("HUD panel layout: cannot isolate capacitor container safely.");
        }

        internal void Apply(float height, RectTransform stats)
        {
            if (expanded && Mathf.Approximately(height, appliedHeight)) return;
            Restore();
            originals.Clear();
            OriginalHeight = weapon.rect.height;
            originals.Add(new Geometry(weapon));
            originals.Add(new Geometry(cm));
            originals.Add(new Geometry(capacitor));
            expanded = true;
            var displacement = weapon.TransformVector(new Vector3(0, height, 0));
            Expand(weapon, height, stats);
            Expand(cm, cm.InverseTransformVector(displacement).y, stats);
            capacitor.position -= displacement;
            appliedHeight = height;
        }

        private void Expand(RectTransform panel, float height, RectTransform stats)
        {
            var children = new List<RectTransform>();
            var positions = new List<Vector3>();
            var sizes = new List<Vector2>();
            foreach (Transform child in panel)
            {
                var rect = child as RectTransform;
                if (!rect || rect == stats) continue;
                originals.Add(new Geometry(rect));
                children.Add(rect); positions.Add(rect.position); sizes.Add(rect.rect.size);
            }
            // Change the bottom edge only. Preserve icon/name/ammo geometry even
            // when their anchors would otherwise follow the new lower edge.
            panel.offsetMin -= new Vector2(0, height);
            for (int i = 0; i < children.Count; i++)
            {
                children[i].SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, sizes[i].x);
                children[i].SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, sizes[i].y);
                children[i].position = positions[i];
            }
        }

        internal void Restore()
        {
            if (!expanded) return;
            foreach (var original in originals) original.Restore();
            expanded = false;
        }
    }
}
