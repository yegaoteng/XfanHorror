using UnityEngine;

namespace XfanHorror
{
    public static class GameConfig
    {
        public const float FloorH = 3.6f;
        public const float PlayerSpeed = 6f;
        public const float MonsterBaseSpeed = 4.2f;
        public const float BatterySeconds = 60f;

        public static int TargetFps = 60;
        public static bool ShowFps = false;
        public static float MonsterFactor = 1.1f; // 简单0.9 普通1.1 困难1.2
        public static string DifficultyName = "普通";

        public static void Load()
        {
            TargetFps = PlayerPrefs.GetInt("fps", 60);
            ShowFps = PlayerPrefs.GetInt("showFps", 0) == 1;
            MonsterFactor = PlayerPrefs.GetFloat("monsterFactor", 1.1f);
            DifficultyName = PlayerPrefs.GetString("difficulty", "普通");
            Application.targetFrameRate = TargetFps;
        }

        public static void Save()
        {
            PlayerPrefs.SetInt("fps", TargetFps);
            PlayerPrefs.SetInt("showFps", ShowFps ? 1 : 0);
            PlayerPrefs.SetFloat("monsterFactor", MonsterFactor);
            PlayerPrefs.SetString("difficulty", DifficultyName);
            PlayerPrefs.Save();
            Application.targetFrameRate = TargetFps;
        }
    }
}
