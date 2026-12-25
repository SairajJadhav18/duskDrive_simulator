using UnityEngine;

namespace DuskDrift
{
    /// <summary>
    /// Player settings, saved in PlayerPrefs. Audio code should read Music and Sfx (0..1) from here and
    /// multiply them into its own volumes; Master is applied to AudioListener.volume by Apply().
    /// Subscribe to Changed to react live while the settings screen is open.
    /// </summary>
    public static class GameSettings
    {
        const string Prefix = "DuskDrift.Settings.";

        static float master = 0.8f, music = 0.7f, sfx = 0.9f, mouseSens = 1f;
        static bool mouseSteer = true, loaded;

        public static event System.Action Changed;

        public static float Master { get { Load(); return master; } set { Set(ref master, Mathf.Clamp01(value), "Master"); } }
        public static float Music { get { Load(); return music; } set { Set(ref music, Mathf.Clamp01(value), "Music"); } }
        public static float Sfx { get { Load(); return sfx; } set { Set(ref sfx, Mathf.Clamp01(value), "Sfx"); } }

        /// <summary>1 = default. Higher means the car reaches full lock with the cursor closer to the centre.</summary>
        public static float MouseSensitivity { get { Load(); return mouseSens; } set { Set(ref mouseSens, Mathf.Clamp(value, 0.5f, 2f), "MouseSens"); } }
        public const float MouseSensMin = 0.5f, MouseSensMax = 2f;

        public static bool MouseSteer
        {
            get { Load(); return mouseSteer; }
            set { Load(); if (mouseSteer == value) return; mouseSteer = value; PlayerPrefs.SetInt(Prefix + "MouseSteer", value ? 1 : 0); Commit(); }
        }

        public const int NameMax = 10;
        static string driverName = "YOU";

        /// <summary>The player's driver name: shown in standings, name tags and results. Kept between sessions; not touched by ResetToDefaults.</summary>
        public static string DriverName
        {
            get { Load(); return driverName; }
            set
            {
                Load();
                string clean = CleanName(value);
                if (clean == driverName) return;
                driverName = clean;
                PlayerPrefs.SetString(Prefix + "DriverName", clean);
                Commit();
            }
        }

        /// <summary>Upper case, letters, digits, space, dash, underscore and dot only, trimmed, at most NameMax long; "YOU" if empty.</summary>
        public static string CleanName(string raw)
        {
            var sb = new System.Text.StringBuilder();
            foreach (char c in (raw ?? "").ToUpperInvariant())
            {
                if (sb.Length >= NameMax) break;
                if ((c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == ' ' || c == '-' || c == '_' || c == '.') sb.Append(c);
            }
            string s = sb.ToString().Trim();
            return s.Length == 0 ? "YOU" : s;
        }

        static void Load()
        {
            if (loaded) return;
            loaded = true;
            master = PlayerPrefs.GetFloat(Prefix + "Master", master);
            music = PlayerPrefs.GetFloat(Prefix + "Music", music);
            sfx = PlayerPrefs.GetFloat(Prefix + "Sfx", sfx);
            mouseSens = PlayerPrefs.GetFloat(Prefix + "MouseSens", mouseSens);
            mouseSteer = PlayerPrefs.GetInt(Prefix + "MouseSteer", 1) != 0;
            driverName = CleanName(PlayerPrefs.GetString(Prefix + "DriverName", "YOU"));
        }

        static void Set(ref float field, float v, string key)
        {
            Load();
            if (Mathf.Approximately(field, v)) return;
            field = v;
            PlayerPrefs.SetFloat(Prefix + key, v);
            Commit();
        }

        static void Commit()
        {
            Apply();
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        /// <summary>Pushes the master volume to the audio listener. Call once at start-up.</summary>
        public static void Apply() { Load(); AudioListener.volume = master; }

        public static void ResetToDefaults()
        {
            Load();
            master = 0.8f; music = 0.7f; sfx = 0.9f; mouseSens = 1f; mouseSteer = true;
            PlayerPrefs.SetFloat(Prefix + "Master", master); PlayerPrefs.SetFloat(Prefix + "Music", music);
            PlayerPrefs.SetFloat(Prefix + "Sfx", sfx); PlayerPrefs.SetFloat(Prefix + "MouseSens", mouseSens);
            PlayerPrefs.SetInt(Prefix + "MouseSteer", 1);
            Commit();
        }
    }
}
