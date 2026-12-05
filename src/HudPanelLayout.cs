using System;
using HarmonyLib;
using TMPro;
using UnityEngine;

namespace WeaponRangeHud
{
    // Move only the weapon name. All original panel geometry stays untouched.
    internal sealed class HudPanelLayout
    {
        internal RectTransform Weapon { get; }
        private readonly TMP_Text name;
        private Vector2 originalPosition;
        private bool moved;

        internal HudPanelLayout(WeaponStatus status, TMP_Text source)
        {
            Weapon = ((GameObject)AccessTools.Field(typeof(WeaponStatus), "weaponPanel").GetValue(status)).GetComponent<RectTransform>();
            name = source;
            if (!Weapon || !name || !name.transform.IsChildOf(Weapon))
                throw new InvalidOperationException("Weapon HUD layout: weapon name is outside the weapon panel.");
        }

        internal void Apply(RectTransform stats, int lines, float offsetX, float offsetY)
        {
            if (!moved)
            {
                originalPosition = name.rectTransform.anchoredPosition;
                moved = true;
            }
            float padding = name.fontSize * 0.12f;
            name.rectTransform.anchoredPosition = originalPosition;
            name.ForceMeshUpdate();
            float nameTop = Weapon.InverseTransformPoint(name.transform.TransformPoint(name.textBounds.max)).y;
            float rise = Mathf.Min(name.fontSize * 0.9f, Mathf.Max(0, Weapon.rect.yMax - nameTop - padding));
            var shift = Weapon.TransformVector(new Vector3(0, rise, 0));
            name.rectTransform.anchoredPosition = originalPosition
                + (Vector2)name.rectTransform.parent.InverseTransformVector(shift);
            name.ForceMeshUpdate();
            // Use actual glyph bounds so the new readout stays below the name,
            // rather than relying on the source text object's anchor/pivot.
            float nameBottom = Weapon.InverseTransformPoint(name.transform.TransformPoint(name.textBounds.min)).y;
            float available = Mathf.Max(1f, nameBottom - Weapon.rect.yMin - padding * 2);
            float height = Mathf.Min(available, name.fontSize * 0.8f * lines);
            float x = Mathf.Clamp(offsetX, -Weapon.rect.width * 0.1f, Weapon.rect.width * 0.1f);
            float y = Mathf.Clamp(offsetY, 0, Mathf.Max(0, available - height));
            stats.anchorMin = Vector2.zero;
            stats.anchorMax = Vector2.right;
            stats.pivot = new Vector2(0.5f, 0);
            stats.sizeDelta = new Vector2(-2 * (padding + Mathf.Abs(x)), height);
            stats.anchoredPosition = new Vector2(x, padding + y);
        }

        internal void Restore()
        {
            if (!moved) return;
            if (name) name.rectTransform.anchoredPosition = originalPosition;
            moved = false;
        }
    }
}
