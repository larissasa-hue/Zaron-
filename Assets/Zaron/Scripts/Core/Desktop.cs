using UnityEngine;

namespace Zaron
{
    /// <summary>O que só existe no computador: tela cheia, qualidade e fechar o jogo.</summary>
    public static class Desktop
    {
        static readonly string[] names = { "leve", "equilibrada", "máxima" };

        public static bool Here { get { return !Application.isMobilePlatform; } }
        public static string QualityName { get { return names[Quality]; } }
        public static bool Full { get { return Screen.fullScreen; } }

        /// <summary>0 para computador fraco, 2 para placa de vídeo boa. Fica guardado entre partidas.</summary>
        public static int Quality
        {
            get { return Mathf.Clamp(PlayerPrefs.GetInt("zaron-qualidade", 1), 0, 2); }
            private set { PlayerPrefs.SetInt("zaron-qualidade", value); }
        }

        public static void NextQuality()
        {
            Quality = (Quality + 1) % 3;
            Apply();
        }

        /// <summary>Sombras, serrilhado e luzes conforme a escolha. Não vale para celular, que tem os seus números.</summary>
        public static void Apply()
        {
            if (!Here) return;
            int level = Quality;
            QualitySettings.antiAliasing = level == 0 ? 0 : level == 1 ? 4 : 8;
            QualitySettings.shadowResolution = level == 0 ? ShadowResolution.Medium : ShadowResolution.VeryHigh;
            QualitySettings.shadowCascades = level == 0 ? 2 : 4;
            QualitySettings.shadowDistance = level == 0 ? 30f : level == 1 ? 45f : 60f;
            QualitySettings.pixelLightCount = level == 0 ? 3 : level == 1 ? 5 : 8;
        }

        /// <summary>Alterna entre tela cheia e janela. Também na tecla F11.</summary>
        public static void ToggleScreen()
        {
            if (!Here) return;
            if (Screen.fullScreen) Screen.SetResolution(1280, 720, FullScreenMode.Windowed);
            else Screen.SetResolution(Screen.currentResolution.width, Screen.currentResolution.height, FullScreenMode.FullScreenWindow);
        }

        public static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
