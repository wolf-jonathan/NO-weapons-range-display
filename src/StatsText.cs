namespace WeaponRangeHud
{
    internal static class StatsText
    {
        internal static string Format(string range, string arm, bool showArm)
        {
            bool hasArm = showArm && !string.IsNullOrEmpty(arm) && arm != "N/A";
            return (range ?? "") + (hasArm ? (string.IsNullOrEmpty(range) ? "" : "  ") + "ARM " + arm : "");
        }
    }
}
