using UnityEngine;

namespace Zaron
{
    /// <summary>
    /// Poder que dura no chão ou em volta do herói: tempestade, solo sagrado, totem, corvos, lâminas, vórtice e portão.
    /// Cada tipo liga só as partes que usa.
    /// </summary>
    public class PowerZone : MonoBehaviour
    {
        PlayerController owner;
        PlayerStats stats;
        AbilityKind kind;
        Element element;
        float force, radius, left, tick, sparkle;
        Transform[] orbit = new Transform[0];

        bool Follows { get { return kind == AbilityKind.Storm || kind == AbilityKind.Ravens || kind == AbilityKind.Blades || kind == AbilityKind.DawnShield; } }
        bool Pulls { get { return kind == AbilityKind.Vortex || kind == AbilityKind.DeadGate; } }

        public static void Open(PlayerController owner, PlayerStats stats, AbilityKind kind, Vector3 point, float force)
        {
            point.y = 0f;
            PowerZone zone = new GameObject("Poder").AddComponent<PowerZone>();
            zone.transform.position = point;
            zone.owner = owner;
            zone.stats = stats;
            zone.kind = kind;
            zone.force = force;
            zone.Build();
        }

        void Build()
        {
            switch (kind)
            {
                case AbilityKind.Storm: element = Element.Lightning; radius = 7f; left = 5f; break;
                case AbilityKind.Vortex: element = Element.Lightning; radius = 5.5f; left = 3f; break;
                case AbilityKind.HolyGround: element = Element.Holy; radius = 4.2f; left = 7f; break;
                case AbilityKind.DawnShield: element = Element.Holy; radius = 1.9f; left = 6f; break;
                case AbilityKind.Totem: element = Element.Spirit; radius = 11f; left = 9f; break;
                case AbilityKind.Ravens: element = Element.Spirit; radius = 2.9f; left = 7f; break;
                case AbilityKind.DeadGate: element = Element.Spirit; radius = 5.5f; left = 4f; break;
                default: element = Element.Steel; radius = 2.7f; left = 8f; break; // lâminas
            }
            Color color = Effects.ColorOf(element);
            color.a = 0.55f;
            if (kind != AbilityKind.Totem && kind != AbilityKind.Blades && kind != AbilityKind.Storm) Effects.Disc("Área", transform, radius, color).transform.localPosition = Vector3.up * 0.08f;
            if (kind == AbilityKind.Totem)
            {
                Models.Create("Menir", transform, Vector3.zero, 0f, 0.85f);
                Effects.Pool("Brilho", transform, 1.8f, color).transform.localPosition = Vector3.up * 0.07f;
            }
            else if (kind == AbilityKind.Vortex) Effects.Pool("Olho", transform, 2.6f, new Color(0.7f, 0.6f, 1.4f, 0.9f)).transform.localPosition = Vector3.up * 0.1f;
            else if (kind == AbilityKind.DeadGate) Models.Create("Portal", transform, Vector3.zero, 205f, 0.75f);
            else if (kind == AbilityKind.Blades) Orbit(stats.Weapon != null && stats.Weapon.Slot == ItemSlot.Weapon ? Icons.ModelOf(stats.Weapon) : "Item02", 3, 1.05f);
            else if (kind == AbilityKind.Ravens) Orbit("Fantasma", 4, 0.42f);
            Effects.Burst(transform.position + Vector3.up * 0.5f, element, Mathf.Min(3.5f, radius));
        }

        void Orbit(string model, int count, float size)
        {
            orbit = new Transform[count];
            for (int i = 0; i < count; i++) orbit[i] = Models.Create(model, transform, Vector3.zero, 0f, size).transform;
        }

        void Update()
        {
            float step = Time.deltaTime;
            left -= step;
            if (Follows) transform.position = new Vector3(owner.transform.position.x, 0f, owner.transform.position.z);
            Turn();
            Sparkle(step);
            if (Pulls) Pull(step);
            tick -= step;
            if (tick <= 0f) Act();
            if (left > 0f && !stats.IsDead) return;
            if (kind == AbilityKind.Vortex)
            {
                Effects.Burst(transform.position + Vector3.up * 0.6f, element, 5f);
                Sound.PlayAt("explosao", transform.position, 0.9f);
                owner.Blast(transform.position, 5f, 2.8f * force, element);
                owner.ShakeView(0.45f);
            }
            Destroy(gameObject);
        }

        /// <summary>Um pulso do poder: dano, cura ou disparo.</summary>
        void Act()
        {
            Vector3 place = transform.position;
            switch (kind)
            {
                case AbilityKind.Storm:
                    tick = 0.28f;
                    EnemyAI victim = Pick();
                    if (victim == null) break;
                    Vector3 hit = victim.transform.position;
                    Effects.Lightning(hit + new Vector3(Random.Range(-1.5f, 1.5f), 8f, Random.Range(-1.5f, 1.5f)), hit + Vector3.up * 0.3f);
                    Sound.PlayAt("raio", hit, 0.35f);
                    owner.Strike(victim, 0.75f * force, element, Vector3.zero);
                    break;
                case AbilityKind.HolyGround:
                    tick = 0.5f;
                    owner.Blast(place, radius, 0.42f * force, element);
                    if ((owner.transform.position - place).magnitude < radius) stats.Heal(0.02f);
                    break;
                case AbilityKind.DawnShield:
                    tick = 0.5f;
                    owner.Blast(place, radius, 0.45f * force, element);
                    break;
                case AbilityKind.Totem:
                    tick = 0.6f;
                    EnemyAI target = EnemyAI.Nearest(place, radius);
                    if (target == null) break;
                    Vector3 from = place + Vector3.up * 1.4f, way = target.transform.position - place;
                    way.y = 0f;
                    if (way.sqrMagnitude < 0.01f) way = Vector3.forward;
                    Sound.PlayAt("fantasma", place, 0.25f);
                    Projectile.Launch(owner, from, way.normalized, target, element, 13f, 0.7f * force, 0f, 420f, false);
                    break;
                case AbilityKind.Ravens:
                case AbilityKind.Blades:
                    tick = 0.35f;
                    owner.Blast(place, radius, (kind == AbilityKind.Blades ? 0.5f : 0.45f) * force, element);
                    break;
                case AbilityKind.DeadGate:
                    tick = 0.4f;
                    Vector3 side = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward;
                    Projectile.Launch(owner, place + side * 0.6f + Vector3.up * 1.1f, side, null, element, 9f, 0.9f * force, 1.2f, 300f, true);
                    break;
                default: // vórtice
                    tick = 0.4f;
                    owner.Blast(place, radius, 0.3f * force, element);
                    break;
            }
        }

        /// <summary>Um inimigo qualquer dentro da área, para os raios não caírem sempre no mesmo.</summary>
        EnemyAI Pick()
        {
            EnemyAI chosen = null;
            int seen = 0;
            foreach (EnemyAI enemy in EnemyAI.Snapshot())
            {
                if (enemy.IsDead || (enemy.transform.position - transform.position).magnitude > radius + enemy.Radius) continue;
                if (Random.Range(0, ++seen) == 0) chosen = enemy;
            }
            return chosen;
        }

        void Pull(float step)
        {
            foreach (EnemyAI enemy in EnemyAI.Snapshot())
            {
                Vector3 toCenter = transform.position - enemy.transform.position;
                toCenter.y = 0f;
                if (toCenter.magnitude < radius + 1.5f && toCenter.magnitude > 0.7f) enemy.Drag(toCenter.normalized * (5.5f * step));
            }
        }

        void Turn()
        {
            for (int i = 0; i < orbit.Length; i++)
            {
                float angle = left * -230f + i * 360f / orbit.Length;
                Quaternion way = Quaternion.Euler(0f, angle, 0f);
                orbit[i].localPosition = way * Vector3.forward * (radius * 0.72f) + Vector3.up * (1.05f + 0.15f * Mathf.Sin(left * 5f + i));
                orbit[i].localRotation = Quaternion.Euler(0f, angle + 90f, 0f);
            }
        }

        void Sparkle(float step)
        {
            sparkle += step * (Pulls ? 130f : kind == AbilityKind.Blades ? 60f : 24f);
            while (sparkle > 1f)
            {
                sparkle -= 1f;
                float angle = Random.Range(0f, 6.28f);
                Vector3 way = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle));
                Vector3 place = transform.position + way * (radius * (kind == AbilityKind.Totem ? 0.06f : Mathf.Sqrt(Random.value)));
                if (Pulls)
                {
                    // Três braços em espiral que giram para dentro.
                    float reach = Mathf.Sqrt(Random.value);
                    Quaternion arm = Quaternion.Euler(0f, Random.Range(0, 3) * 120f + reach * 210f + left * 300f, 0f);
                    Effects.Trail(transform.position + arm * Vector3.forward * (radius * reach) + Vector3.up * (0.3f + 0.9f * (1f - reach)), element, 0.45f + 0.65f * (1f - reach));
                }
                else if (kind == AbilityKind.Blades) Effects.Trail(orbit[Random.Range(0, orbit.Length)].TransformPoint(Vector3.forward * Random.Range(0.2f, 1f)), Element.Fire, 0.30f);
                else Effects.Trail(place + Vector3.up * Random.Range(0.1f, kind == AbilityKind.Totem ? 2.6f : 1f), element, 0.35f);
            }
        }
    }
}
