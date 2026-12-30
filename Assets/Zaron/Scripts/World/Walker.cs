// Os estáticos deste arquivo se refazem sozinhos ao iniciar o jogo.
#pragma warning disable UAL0010, UAL0013
using System.Collections.Generic;
using UnityEngine;

namespace Zaron
{
    /// <summary>Morador que passeia entre dois pontos e para de vez em quando.</summary>
    public class Walker : MonoBehaviour
    {
        const float Pace = 1.25f;

        Rig rig;
        Vector3 from, to;
        float wait;
        /// <summary>Falas que ainda faltam nesta conversa.</summary>
        string[] lines;
        int nextLine;
        float lineAt;
        Walker partner;
        Hud screen;

        static readonly List<Walker> all = new List<Walker>();
        void OnEnable() { all.Add(this); }
        void OnDisable() { all.Remove(this); }

        /// <summary>O passante mais próximo que não esteja conversando.</summary>
        public static Walker Near(Vector3 position, Walker except)
        {
            Walker best = null;
            float closest = 16f;
            foreach (Walker walker in all)
            {
                float distance = (walker.transform.position - position).magnitude;
                if (walker == except || walker.lines != null || distance >= closest) continue;
                closest = distance;
                best = walker;
            }
            return best;
        }

        public void Chat(Walker other, Hud hud)
        {
            partner = other;
            screen = hud;
            lines = Barks.Street();
            nextLine = 0;
            lineAt = 0f;
            wait = other.wait = 2.8f * lines.Length;
        }

        public static void Place(Transform world, string model, Color tint, Vector3 from, Vector3 to)
        {
            GameObject item = new GameObject("Passante");
            item.transform.SetParent(world, false);
            item.transform.position = Vector3.Lerp(from, to, Random.Range(0.1f, 0.9f));
            Walker walker = item.AddComponent<Walker>();
            walker.rig = Models.CreateRig(model, item.transform, RigStyle.Caster);
            walker.rig.Tint(tint);
            walker.from = from;
            walker.to = to;
        }

        void Update()
        {
            wait -= Time.deltaTime;
            if (lines != null) SayNext();
            if (wait > 0f)
            {
                rig.Speed = 0f;
                return;
            }
            Vector3 way = to - transform.position;
            way.y = 0f;
            if (way.magnitude < 0.3f)
            {
                Vector3 swap = from;
                from = to;
                to = swap;
                wait = Random.Range(1.5f, 5f);
                return;
            }
            rig.Speed = Pace;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(way), 160f * Time.deltaTime);
            transform.position += way.normalized * (Pace * Time.deltaTime);
        }

        void SayNext()
        {
            lineAt -= Time.deltaTime;
            if (lineAt > 0f) return;
            if (nextLine >= lines.Length || partner == null)
            {
                lines = null;
                return;
            }
            Walker who = nextLine % 2 == 0 ? this : partner;
            screen.Speak(who.transform, 2.4f, lines[nextLine++], Ui.Parchment);
            Sound.PlayAnyAt(nextLine % 2 == 0 ? "fala_f" : "fala_m", 4, who.transform.position, 0.35f);
            lineAt = 2.8f;
        }
    }
}
