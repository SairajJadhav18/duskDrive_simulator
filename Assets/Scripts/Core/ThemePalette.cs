using UnityEngine;

namespace DuskDrift
{
    /// <summary>HUD and effect colours for a level. (The road and sky colours live in RoadStyle / LevelTheme.)</summary>
    [System.Serializable]
    public class ThemePalette
    {
        public Color curbA = Hex("#FF6B6B");
        public Color curbB = Hex("#FFF1E0");
        public Color laneLine = Hex("#FFD166");
        public Color skid = new Color(0.04f, 0.03f, 0.09f, 0.55f);
        public Color flame = Hex("#FFD166");
        public Color uiText = Hex("#FFF1E0");

        [Header("Cars (first one is the player's default)")]
        public Color[] cars = { Hex("#FF8C42"), Hex("#06D6A0"), Hex("#4CC9F0"), Hex("#EF476F"), Hex("#FFD166"), Hex("#C77DFF"), Hex("#90BE6D"), Hex("#F15BB5") };

        public static Color Hex(string html)
        {
            return ColorUtility.TryParseHtmlString(html, out var c) ? c : Color.magenta;
        }
    }
}
