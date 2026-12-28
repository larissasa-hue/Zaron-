using UnityEngine;

namespace Zaron
{
    public enum Element { Steel, Fire, Ice, Lightning, Holy, Spirit }

    /// <summary>Raio, centelha ou fantasma lançado pelo jogador.</summary>
    public class Projectile : MonoBehaviour
    {
        PlayerController owner;
        EnemyAI target;
        Element element;
        Vector3 direction;
        float speed, power, splash, homing, life, trail;
        bool ghost;

        public static void Launch(PlayerController owner, Vector3 position, Vector3 direction, EnemyAI target,
            Element element, float speed, float power, float splash, float homing, bool ghost)
        {
            GameObject item = new GameObject("Magia");
            item.transform.SetPositionAndRotation(position, Quaternion.LookRotation(direction));
            Projectile shot = item.AddComponent<Projectile>();
            shot.owner = owner;
            shot.target = target;
            shot.element = element;
            shot.direction = direction;
            shot.speed = speed;
            shot.power = power;
            shot.splash = splash;
            shot.homing = homing;
            shot.ghost = ghost;
            shot.life = ghost ? 3f : 1.1f;
            if (ghost) Models.Create("Fantasma", item.transform, Vector3.down * 0.9f, 0f, 0.8f);
        }

        void Update()
        {
            life -= Time.deltaTime;
            if (homing > 0f)
            {
                if (target == null || target.IsDead) target = EnemyAI.Nearest(transform.position, 12f);
                if (target != null)
                {
                    Vector3 wanted = target.transform.position - transform.position;
                    wanted.y = 0f;
                    if (wanted.sqrMagnitude > 0.01f)
                    {
                        transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(wanted), homing * Time.deltaTime);
                        direction = transform.forward;
                    }
                }
            }
            transform.position += direction * (speed * Time.deltaTime);

            trail += Time.deltaTime * (ghost ? 22f : 70f);
            while (trail > 1f)
            {
                trail -= 1f;
                Effects.Trail(transform.position, element, ghost ? 0.7f : 0.5f);
            }

            EnemyAI hit = EnemyAI.Nearest(transform.position, 0.45f);
            if (hit != null) Impact(hit);
            else if (life <= 0f || Mathf.Abs(transform.position.x) > Places.HalfSize || Mathf.Abs(transform.position.z) > Places.HalfSize) Impact(null);
        }

        void Impact(EnemyAI hit)
        {
            Effects.Burst(transform.position, element, Mathf.Max(0.9f, splash));
            if (splash > 0f) owner.Blast(transform.position, splash, power, element);
            else if (hit != null) owner.Strike(hit, power, element, direction);
            if (element == Element.Lightning && hit != null) Chain(hit);
            Destroy(gameObject);
        }

        /// <summary>O raio salta para os inimigos próximos.</summary>
        void Chain(EnemyAI from)
        {
            int jumps = 0;
            foreach (EnemyAI enemy in EnemyAI.Snapshot())
            {
                if (jumps == owner.ChainJumps) return;
                if (enemy == from || enemy.IsDead) continue;
                Vector3 offset = enemy.transform.position - from.transform.position;
                if (offset.magnitude > 4.5f) continue;
                Effects.Lightning(from.transform.position + Vector3.up * 1.2f, enemy.transform.position + Vector3.up * 1.2f);
                owner.Strike(enemy, power * 0.55f, element, offset.normalized);
                jumps++;
            }
        }
    }

    /// <summary>Magia que marca o chão e cai depois de um instante: meteoro e julgamento.</summary>
    public class FallingSpell : MonoBehaviour
    {
        PlayerController owner;
        Element element;
        float radius, power, delay, total;

        public static void Cast(PlayerController owner, Vector3 point, Element element, float radius, float power, float delay)
        {
            point.y = 0f;
            GameObject item = new GameObject("Magia em área");
            item.transform.position = point;
            FallingSpell spell = item.AddComponent<FallingSpell>();
            spell.owner = owner;
            spell.element = element;
            spell.radius = radius;
            spell.power = power;
            spell.delay = spell.total = delay;
            Color color = Effects.ColorOf(element);
            color.a = 0.6f;
            Effects.Disc("Alvo", item.transform, radius, color).transform.localPosition = Vector3.up * 0.08f;
        }

        void Update()
        {
            delay -= Time.deltaTime;
            if (element == Element.Fire)
            {
                // O meteoro desce na diagonal, deixando rastro de fogo.
                Vector3 sky = new Vector3(-5f, 13f, 3f) * Mathf.Clamp01(delay / total);
                Vector3 place = transform.position + sky + Vector3.up * 0.4f;
                Effects.Trail(place, element, 1.6f);
                Effects.Trail(place, element, 1.1f);
            }
            if (delay > 0f) return;

            if (element == Element.Holy) Effects.Pillar(transform.position, element, radius * 0.6f);
            Effects.Burst(transform.position + Vector3.up * 0.4f, element, radius * 1.3f);
            Sound.PlayAt(element == Element.Fire ? "explosao" : element == Element.Steel ? "impacto" : "luz", transform.position, 0.8f);
            Effects.Dust(transform.position, radius, 12);
            owner.Blast(transform.position, radius, power, element);
            owner.ShakeView(0.35f);
            Destroy(gameObject);
        }
    }

    /// <summary>Esfera lançada por um chefe contra o jogador.</summary>
    public class HostileOrb : MonoBehaviour
    {
        PlayerStats player;
        Vector3 velocity;
        int damage;
        float life = 3.2f;
        float trail;

        public static void Launch(Vector3 position, Vector3 velocity, int damage, PlayerStats player)
        {
            HostileOrb orb = new GameObject("Esfera").AddComponent<HostileOrb>();
            orb.transform.position = position;
            orb.velocity = velocity;
            orb.damage = damage;
            orb.player = player;
            Sound.PlayAt("fantasma", position, 0.5f);
        }

        void Update()
        {
            life -= Time.deltaTime;
            transform.position += velocity * Time.deltaTime;
            trail += Time.deltaTime * 26f;
            while (trail > 1f)
            {
                trail -= 1f;
                Effects.Trail(transform.position, Element.Spirit, 0.8f);
            }
            Vector3 offset = player.transform.position - transform.position;
            offset.y = 0f;
            bool hit = offset.magnitude < 0.75f;
            if (hit) player.Health.TakeDamage(damage);
            if (!hit && life > 0f) return;
            Effects.Burst(transform.position, Element.Spirit, 0.9f);
            Destroy(gameObject);
        }
    }

    /// <summary>Jato de fogo que sai do chão depois do aviso.</summary>
    public class HostileBlast : MonoBehaviour
    {
        PlayerStats player;
        float radius, delay;
        int damage;

        public static void Cast(Vector3 point, float radius, float delay, int damage, PlayerStats player)
        {
            point.y = 0f;
            HostileBlast blast = new GameObject("Erupção").AddComponent<HostileBlast>();
            blast.transform.position = point;
            blast.radius = radius;
            blast.delay = delay;
            blast.damage = damage;
            blast.player = player;
            Effects.Disc("Aviso", blast.transform, radius, new Color(0.6f, 0.05f, 0.01f, 0.8f)).transform.localPosition = Vector3.up * 0.07f;
        }

        void Update()
        {
            delay -= Time.deltaTime;
            if (delay > 0f) return;
            Sound.PlayAt("fogo", transform.position, 0.8f);
            Effects.Pillar(transform.position, Element.Fire, radius * 0.7f);
            Effects.Burst(transform.position + Vector3.up * 0.3f, Element.Fire, radius);
            Vector3 offset = player.transform.position - transform.position;
            offset.y = 0f;
            if (offset.magnitude <= radius) player.Health.TakeDamage(damage);
            Destroy(gameObject);
        }
    }
}
