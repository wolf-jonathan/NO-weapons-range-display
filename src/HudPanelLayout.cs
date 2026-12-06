using System;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WeaponRangeHud
{
    // Move only the weapon name. All original panel geometry stays untouched.
    internal sealed class HudPanelLayout
    {
        internal RectTransform Weapon { get; }
        private readonly TMP_Text name;
        private readonly Image icon;
        private Vector2 originalPosition;
        private bool moved;

        internal HudPanelLayout(WeaponStatus status, TMP_Text source)
        {
            Weapon = ((GameObject)AccessTools.Field(typeof(WeaponStatus), "weaponPanel").GetValue(status)).GetComponent<RectTransform>();
            name = source;
            icon = (Image)AccessTools.Field(typeof(WeaponStatus), "weaponImage").GetValue(status);
            if (!Weapon || !name || !icon || !name.transform.IsChildOf(Weapon))
                throw new InvalidOperationException("Weapon HUD layout: weapon name is outside the weapon panel.");
        }

        internal void Apply(RectTransform stats, int lines, float offsetX, float offsetY, float nameOffsetY)
        {
            if (!moved)
            {
                originalPosition = name.rectTransform.anchoredPosition;
                moved = true;
            }
            float padding = name.fontSize * 0.12f;
            name.rectTransform.anchoredPosition = originalPosition;
            name.ForceMeshUpdate();
            var originalName = InPanel(name.transform, name.textBounds.min, name.textBounds.max);
            var iconRect = icon.GetPixelAdjustedRect();
            var sprite = icon.overrideSprite ? icon.overrideSprite : icon.sprite;
            // Match Image's aspect-preserving sprite rectangle, not an oversized
            // container that may extend behind the original weapon name.
            if (icon.preserveAspect && sprite && sprite.rect.width > 0 && sprite.rect.height > 0)
            {
                float aspect = sprite.rect.width / sprite.rect.height;
                var oldSize = iconRect.size;
                if (iconRect.width / iconRect.height > aspect) iconRect.width = iconRect.height * aspect;
                else iconRect.height = iconRect.width / aspect;
                iconRect.position += Vector2.Scale(oldSize - iconRect.size, icon.rectTransform.pivot);
            }
            var iconBounds = InPanel(icon.transform, iconRect.min, iconRect.max);
            float nameShift = LayoutMath.NameShift(iconBounds.min.y, iconBounds.max.y, originalName.min.y,
                originalName.max.y, Weapon.rect.yMin, Weapon.rect.yMax, padding) - name.fontSize * 0.2f + nameOffsetY;
            nameShift = Mathf.Clamp(nameShift, Weapon.rect.yMin + padding - originalName.min.y,
                Weapon.rect.yMax - padding - originalName.max.y);
            var shift = Weapon.TransformVector(new Vector3(iconBounds.center.x - originalName.center.x, nameShift, 0));
            name.rectTransform.anchoredPosition = originalPosition
                + (Vector2)name.rectTransform.parent.InverseTransformVector(shift);
            name.ForceMeshUpdate();
            // The original name area below the icon now belongs to the stats.
            float available = LayoutMath.StatsSpace(originalName.max.y, Weapon.rect.yMin, padding);
            // Use the gap below the icon as well as the old name line. Increasing
            // only fontSizeMax would still shrink text into the old height.
            float limit = Mathf.Max(1f, iconBounds.center.y - name.fontSize * 0.8f - Weapon.rect.yMin - padding * 2);
            available = Mathf.Min(limit, available + name.fontSize * 1.1f);
            float height = Mathf.Min(available, name.fontSize * 1.05f * lines);
            float x = Mathf.Clamp(offsetX, -Weapon.rect.width * 0.1f, Weapon.rect.width * 0.1f);
            float y = LayoutMath.StatsOffsetY(offsetY, height, Weapon.rect.height, padding);
            stats.anchorMin = Vector2.zero;
            stats.anchorMax = Vector2.right;
            stats.pivot = new Vector2(0.5f, 0);
            stats.sizeDelta = new Vector2(-2 * (padding + Mathf.Abs(x)), height);
            stats.anchoredPosition = new Vector2(x, padding + y);
        }

        private Bounds InPanel(Transform source, Vector3 min, Vector3 max)
        {
            var bounds = new Bounds(Weapon.InverseTransformPoint(source.TransformPoint(min)), Vector3.zero);
            bounds.Encapsulate(Weapon.InverseTransformPoint(source.TransformPoint(max)));
            bounds.Encapsulate(Weapon.InverseTransformPoint(source.TransformPoint(new Vector3(min.x, max.y, min.z))));
            bounds.Encapsulate(Weapon.InverseTransformPoint(source.TransformPoint(new Vector3(max.x, min.y, min.z))));
            return bounds;
        }

        internal void Restore()
        {
            if (!moved) return;
            if (name) name.rectTransform.anchoredPosition = originalPosition;
            moved = false;
        }
    }
}
