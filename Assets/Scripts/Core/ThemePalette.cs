using UnityEngine;

namespace DuskDrift
{
    /// <summary>
    /// The whole look of the game lives here. Tweak these in the GameBootstrap inspector
    /// to reskin the game (try a pastel daytime or a neon night palette).
    /// </summary>
    [System.Serializable]
    public class ThemePalette
    {
        [Header("World")]
        public Color ground   = Hex("#1F1B33");
        public Color offRoad  = Hex("#2C2650");
        public Color wall     = Hex("#0F0C1D");
        public Color road     = Hex("#4B4573");
        public Color curbA    = Hex("#FF6B6B");
        public Color curbB    = Hex("#FFF1E0");
        public Color laneLine = Hex("#FFD166");

        [Header("Decor (trees / bushes)")]
        public Color[] decor = { Hex("#7BDFF2"), Hex("#B388EB"), Hex("#F7A072"), Hex("#06D6A0") };

        [Header("Cars (first one is the player)")]
        public Color[] cars = { Hex("#FF8C42"), Hex("#06D6A0"), Hex("#4CC9F0"), Hex("#EF476F"), Hex("#FFD166"), Hex("#C77DFF"), Hex("#90BE6D"), Hex("#F15BB5") };

        [Header("Effects")]
        public Color skid  = new Color(0.04f, 0.03f, 0.09f, 0.55f);
        public Color flame = Hex("#FFD166");
        public Color uiText = Hex("#FFF1E0");

        public static Color Hex(string html)
        {
            return ColorUtility.TryParseHtmlString(html, out var c) ? c : Color.magenta;
        }
    }
}
