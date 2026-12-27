// Os estáticos deste arquivo se refazem sozinhos ao iniciar o jogo.
#pragma warning disable UAL0010, UAL0013
using UnityEngine;

namespace Zaron
{
    /// <summary>Trava ou desacelera o tempo por um instante quando o golpe é forte. É o que dá peso ao combate.</summary>
    public static class HitStop
    {
        static float until;
        static bool active;

        public static void Reset() { active = false; }

        /// <summary>scale 0.05 quase congela; 0.3 é câmera lenta. Menus e conversas têm prioridade.</summary>
        public static void Play(float seconds, float scale)
        {
            if (Ui.Modal != null || Time.timeScale == 0f) return;
            // Um golpe comum não corta a câmera lenta de um chefe.
            if (active && until > Time.unscaledTime + seconds) return;
            active = true;
            until = Time.unscaledTime + seconds;
            Time.timeScale = scale;
        }

        /// <summary>Chamado a cada quadro pelo jogo.</summary>
        public static void Tick()
        {
            if (!active) return;
            if (Ui.Modal != null)
            {
                active = false; // o menu cuida do tempo a partir daqui
                return;
            }
            if (Time.unscaledTime < until) return;
            active = false;
            Time.timeScale = 1f;
        }
    }
}
