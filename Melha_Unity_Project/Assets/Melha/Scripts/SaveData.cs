using UnityEngine;

namespace Melha
{
    /// <summary>Progress and settings, kept between sessions.</summary>
    public static class SaveData
    {
        public const int LevelCount = 4;
        public static int Stars(int level) => PlayerPrefs.GetInt("melha_stars_" + level, 0);
        public static bool AllOpen;                 // teacher mode: every level open until the game closes
        public static int Unlocked => AllOpen ? LevelCount : Mathf.Clamp(PlayerPrefs.GetInt("melha_unlocked", 1), 1, LevelCount);
        public static int TotalStars { get { int n = 0; for (int i = 1; i <= LevelCount; i++) n += Stars(i); return n; } }

        public static void Finish(int level, int stars)
        {
            if (stars > Stars(level)) PlayerPrefs.SetInt("melha_stars_" + level, stars);
            if (level < LevelCount && level + 1 > PlayerPrefs.GetInt("melha_unlocked", 1)) PlayerPrefs.SetInt("melha_unlocked", level + 1);
            PlayerPrefs.Save();
        }

        public static bool Music { get => PlayerPrefs.GetInt("melha_music", 1) == 1; set { PlayerPrefs.SetInt("melha_music", value ? 1 : 0); PlayerPrefs.Save(); } }
        public static bool Sound { get => PlayerPrefs.GetInt("melha_sound", 1) == 1; set { PlayerPrefs.SetInt("melha_sound", value ? 1 : 0); PlayerPrefs.Save(); } }
    }
}
