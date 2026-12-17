using UnityEngine;

namespace DuskDrift
{
    /// <summary>Temporary stand-in: the menus thread owns the real GameSettings (Master, Music, Sfx volumes). Same API.</summary>
    public static class GameSettings
    {
        public static float Master = 1f, Music = 1f, Sfx = 1f;
        public static event System.Action Changed;
    }
}
