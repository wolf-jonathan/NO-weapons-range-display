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
