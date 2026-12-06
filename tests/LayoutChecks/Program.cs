using System;
using WeaponRangeHud;

// Synthetic geometry reproduces an icon rectangle with transparent vertical
// padding. The panel and icon rect span 0..125, while the stock name is 5..25.
float shift = LayoutMath.NameShift(0, 125, 5, 25, 0, 125, 2);
if (Math.Abs(shift - 95) > 0.001f)
    throw new Exception("Padded icon: name must mirror around the icon center and remain inside the panel.");
float space = LayoutMath.StatsSpace(25, 0, 2);
if (Math.Abs(space - 21) > 0.001f)
    throw new Exception("Padded icon: statistics must retain the original name area, not collapse to one pixel.");
// A tight sprite rect with the same center must give the same name placement.
if (Math.Abs(LayoutMath.NameShift(50, 75, 5, 25, 0, 125, 2) - shift) > 0.001f)
    throw new Exception("Name placement changed with transparent icon padding.");
// Parent pivots translate coordinates but should not change relative layout.
if (Math.Abs(LayoutMath.NameShift(-62.5f, 62.5f, -57.5f, -37.5f, -62.5f, 62.5f, 2) - shift) > 0.001f)
    throw new Exception("Name placement depends on panel pivot.");
if (Math.Abs(LayoutMath.NameShift(0, 190, 5, 25, 0, 100, 2) - 73) > 0.001f)
    throw new Exception("Mirrored name must be clamped inside the panel.");
Console.WriteLine("PASS: padded/tight icon placement, visible stats area, pivot invariance, and containment.");
if (Math.Abs(LayoutMath.StatsOffsetY(5, 12, 100, 2) - 5) > 0.001f)
    throw new Exception("OffsetY must move the text even when it fills the original stats area.");
if (LayoutMath.StatsOffsetY(500, 12, 100, 2) != 86 || LayoutMath.StatsOffsetY(-500, 12, 100, 2) != -2)
    throw new Exception("OffsetY must keep text inside the panel at both extremes.");
if (StatsText.Format("MIN 0 MAX 2 km", "N/A", true) != "MIN 0 MAX 2 km"
    || StatsText.Format("", "N/A", true) != ""
    || StatsText.Format("", null, true) != ""
    || StatsText.Format("", "0s*", true) != "ARM 0s*"
    || StatsText.Format("MIN 0 MAX 2 km", "2s*", true) != "MIN 0 MAX 2 km  ARM 2s*"
    || StatsText.Format("MIN 0 MAX 2 km", "2s*", false) != "MIN 0 MAX 2 km")
    throw new Exception("Unavailable ARM must be omitted; valid zero delays and user toggles must be preserved.");
Console.WriteLine("PASS: Y-offset movement and containment; optional ARM text and toggles.");
