using System;

namespace WeaponRangeHud
{
    internal static class LayoutMath
    {
        internal static float NameShift(float iconMin, float iconMax, float nameMin, float nameMax,
            float panelMin, float panelMax, float padding)
        {
            float nameCenter = (nameMin + nameMax) * 0.5f;
            float halfHeight = (nameMax - nameMin) * 0.5f;
            float mirroredCenter = iconMin + iconMax - nameCenter;
            // Icon rectangles may include transparent padding. Their center is
            // stable; treating their outer edges as visible pixels is unsafe.
            float lower = panelMin + padding + halfHeight;
            float upper = panelMax - padding - halfHeight;
            float center = lower <= upper ? Math.Max(lower, Math.Min(upper, mirroredCenter))
                : (panelMin + panelMax) * 0.5f;
            return center - nameCenter;
        }

        internal static float StatsSpace(float nameMax, float panelMin, float padding)
            => Math.Max(1, nameMax - panelMin - padding * 2);

        internal static float StatsOffsetY(float offset, float height, float panelHeight, float padding)
            => Math.Max(-padding, Math.Min(Math.Max(-padding, panelHeight - height - padding), offset));
    }
}
