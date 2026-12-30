using System;
using UnityEngine;

namespace Zaron
{
    /// <summary>Decide quando o chefe usa o golpe especial. Fica mais rápido com menos da metade da vida.</summary>
    public class BossBrain : MonoBehaviour
    {
        EnemyAI body;
        PlayerStats player;
        Action<Vector3> summon;
        int damage;
        float wait = 5f;

        public void Setup(EnemyAI enemy, PlayerStats target, int power, Action<Vector3> callHelp)
        {
            body = enemy;
            player = target;
            damage = Mathf.RoundToInt(power * 0.55f);
            summon = callHelp;
        }

        void Update()
        {
            if (body == null || body.IsDead) return;
            wait -= Time.deltaTime;
            if (wait > 0f) return;
            if (body.BeginSpecial(Release)) wait = body.Health.Fraction < 0.5f ? 5f : 7.5f;
        }

        void Release()
        {
            Vector3 center = body.transform.position;
            switch (body.Kind.Power)
            {
                case BossPower.Summon:
                    Effects.Burst(center + Vector3.up * 2f, Element.Ice, 4f);
                    if (EnemyAI.Alive.Count < 10)
                    {
                        for (int i = 0; i < 3; i++) summon(center);
                    }
                    break;

                case BossPower.Volley:
                    int count = body.Health.Fraction < 0.5f ? 14 : 10;
                    float turn = UnityEngine.Random.Range(0f, 360f);
                    for (int i = 0; i < count; i++)
                    {
                        Vector3 way = Quaternion.Euler(0f, turn + i * 360f / count, 0f) * Vector3.forward;
                        HostileOrb.Launch(center + way * 1.4f + Vector3.up * 1.1f, way * 6.5f, damage, player);
                    }
                    break;

                case BossPower.Breath:
                    // Rajada em linha reta; com menos da metade da vida, três rajadas em leque.
                    Sound.PlayAt("sopro", center, 1f);
                    Vector3 aim = player.transform.position - center;
                    aim.y = 0f;
                    aim = aim.sqrMagnitude > 0.1f ? aim.normalized : body.transform.forward;
                    int fans = body.Health.Fraction < 0.5f ? 1 : 0;
                    for (int fan = -fans; fan <= fans; fan++)
                    {
                        Vector3 way = Quaternion.Euler(0f, fan * 32f, 0f) * aim;
                        for (int i = 0; i < 6; i++) HostileBlast.Cast(center + way * (3f + i * 2.4f), 1.7f, 0.75f + i * 0.13f, damage, player);
                    }
                    break;

                case BossPower.Eruption:
                    int blasts = body.Health.Fraction < 0.5f ? 7 : 5;
                    for (int i = 0; i < blasts; i++)
                    {
                        // A primeira nasce onde o jogador está; as outras, em volta.
                        Vector3 spread = i == 0 ? Vector3.zero : new Vector3(UnityEngine.Random.Range(-5f, 5f), 0f, UnityEngine.Random.Range(-5f, 5f));
                        HostileBlast.Cast(player.transform.position + spread, 2f, 1f + i * 0.14f, damage, player);
                    }
                    break;
            }
        }
    }
}
