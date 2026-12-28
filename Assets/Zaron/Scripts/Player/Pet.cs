// Os estáticos deste arquivo se refazem sozinhos ao iniciar o jogo.
#pragma warning disable UAL0010, UAL0013
using System.Collections.Generic;
using UnityEngine;

namespace Zaron
{
    /// <summary>Fera conquistada: segue o herói, briga ao lado dele e cai para descansar quando perde a vida.</summary>
    [RequireComponent(typeof(CharacterController), typeof(Health))]
    public class Pet : MonoBehaviour
    {
        /// <summary>A que está em campo, ou null.</summary>
        public static Pet Active { get; private set; }

        public PetKind Kind { get; private set; }
        /// <summary>Transformação atual, de 0 a 3.</summary>
        public int Form { get; private set; }
        public Health Health { get { return health; } }
        public bool IsDown { get { return health.IsDead; } }
        /// <summary>Enquanto o urso ruge, todos preferem bater nele.</summary>
        public bool Taunting { get { return Time.time < tauntUntil; } }
        public bool Frenzied { get { return Time.time < frenzyUntil; } }

        PlayerController owner;
        PlayerStats stats;
        Health health;
        CharacterController body;
        Rig rig;
        EnemyAI prey;
        float nextBite, biteTime = -1f, nextGift, frenzyUntil, tauntUntil, breathUntil, nextFlame, downTime, stuck, mendTimer;
        bool bitten;
        Vector3 leapWay;
        float leapLeft, glimmer, emberTimer;

        public static Pet Call(PetKind kind, PlayerController owner, PlayerStats stats)
        {
            Dismiss();
            GameObject root = new GameObject("Fera");
            root.layer = 2; // não atrapalha o cursor
            root.transform.position = owner.transform.position - owner.transform.forward * 1.6f;
            root.transform.rotation = owner.transform.rotation;
            int form = PetKind.FormOf(stats.Bonds[kind.Index]);
            float size = kind.Scale * (1f + 0.09f * form);
            root.transform.localScale = Vector3.one * size;
            CharacterController shape = root.AddComponent<CharacterController>();
            shape.height = 1.2f / size;
            shape.radius = 0.35f / size;
            shape.center = Vector3.up * (0.62f / size);
            Rig visual = Models.CreateRig(kind.ModelOf(form), root.transform, RigStyle.Dragon);
            visual.Tint(kind.TintOf(form));
            root.AddComponent<Health>();
            Pet pet = root.AddComponent<Pet>();
            pet.Kind = kind;
            pet.Form = form;
            pet.owner = owner;
            pet.stats = stats;
            pet.rig = visual;
            pet.health.Setup(stats.PetLife(kind));
            pet.health.Died += pet.Fall;
            pet.nextGift = Time.time + 2f;
            // Não empurra nem prende o dono.
            Physics.IgnoreCollision(shape, owner.GetComponent<CharacterController>());
            Effects.Burst(root.transform.position + Vector3.up * 0.5f, kind.Element == Element.Steel ? Element.Holy : kind.Element, 1.8f);
            Sound.PlayAt(kind.Gift == PetGift.Breath ? "dragao_ataque" : kind.Gift == PetGift.Mend ? "fera_feliz" : kind.Gift == PetGift.Howl || kind.Gift == PetGift.Pack ? "uivo" : "rosnado", root.transform.position, 0.7f);
            return pet;
        }

        /// <summary>Troca de corpo no mesmo lugar, com a vida cheia.</summary>
        public void Evolve()
        {
            Vector3 place = transform.position;
            Pet next = Call(Kind, owner, stats);
            next.body.enabled = false;
            next.transform.position = place;
            next.body.enabled = true;
            Effects.Pillar(place, Kind.Element == Element.Steel ? Element.Holy : Kind.Element, 1.6f);
            Effects.Burst(place + Vector3.up * 0.6f, Element.Holy, 4f);
            Sound.Play("nivel", 0.8f);
            HitStop.Play(0.4f, 0.3f);
        }

        /// <summary>Quanto mais evoluída, mais brilho deixa no ar.</summary>
        void Shine(float step)
        {
            if (Form == 0) return;
            glimmer += step * 5f * Form;
            if (glimmer < 1f) return;
            glimmer = 0f;
            Element light = Kind.Element == Element.Steel ? Kind.Gift == PetGift.Pounce ? Element.Holy : Element.Ice : Kind.Element;
            Effects.Trail(transform.position + new Vector3(Random.Range(-0.4f, 0.4f), Random.Range(0.2f, 1f), Random.Range(-0.4f, 0.4f)), light, 0.16f + 0.06f * Form);
        }

        /// <summary>Aura de brasas do urso.</summary>
        void Smolder(float step)
        {
            const float reach = 2.8f;
            emberTimer += step;
            Vector2 ring = Random.insideUnitCircle * reach;
            Effects.Trail(transform.position + new Vector3(ring.x, 0.15f, ring.y), Element.Fire, 0.22f);
            if (emberTimer < 1f) return;
            emberTimer = 0f;
            foreach (EnemyAI enemy in EnemyAI.Snapshot())
            {
                Vector3 offset = enemy.transform.position - transform.position;
                if (offset.magnitude < reach + enemy.Radius) owner.PetStrike(enemy, stats.PetForce(Kind) * 0.4f, Element.Fire, offset.normalized);
            }
        }

        public static void Dismiss()
        {
            if (Active == null) return;
            GameObject gone = Active.gameObject; // desativar já zera Active
            gone.SetActive(false);
            Destroy(gone);
            Active = null;
        }

        void Awake()
        {
            body = GetComponent<CharacterController>();
            health = GetComponent<Health>();
        }

        void OnEnable() { Active = this; }
        void OnDisable() { if (Active == this) Active = null; }

        /// <summary>Aparece ao lado do herói depois de uma viagem.</summary>
        public void Rejoin()
        {
            body.enabled = false;
            transform.position = owner.transform.position - owner.transform.forward * 1.6f;
            body.enabled = true;
            prey = null;
            leapLeft = 0f;
            stuck = 0f;
        }

        void Fall()
        {
            rig.Play(Clip.Dead);
            downTime = 0f;
            stats.PetFell();
            Sound.PlayAt("fera_feliz", transform.position, 0.4f);
        }

        void Update()
        {
            if (Time.timeScale == 0f) return;
            float step = Time.deltaTime;
            if (IsDown)
            {
                downTime += step;
                rig.Play(Clip.Dead);
                rig.Speed = 0f;
                rig.transform.localRotation = Quaternion.Euler(0f, 0f, 80f * Mathf.Clamp01(downTime / 0.4f));
                if (downTime < 1.6f) return;
                Effects.Burst(transform.position + Vector3.up * 0.4f, Element.Holy, 1.4f);
                Dismiss();
                return;
            }

            Shine(step);
            if (Kind.Gift == PetGift.Guard && Form >= 2) Smolder(step);
            // Longe da briga, recupera o fôlego.
            mendTimer += step;
            if (mendTimer > 1f)
            {
                mendTimer = 0f;
                if (prey == null) health.Heal(Mathf.CeilToInt(health.Max * 0.04f));
            }

            Vector3 home = owner.transform.position - transform.position;
            home.y = 0f;
            if (home.magnitude > 17f || stuck > 2.5f)
            {
                Rejoin();
                Effects.Dust(transform.position, 0.6f, 6);
                return;
            }
            Choose(home.magnitude);
            Vector3 velocity = leapLeft > 0f ? Leap(step) : prey != null ? Hunt(step) : Follow(home);
            if (Time.time < breathUntil) Breathe();

            Vector3 before = transform.position;
            rig.Speed = velocity.magnitude;
            body.Move((velocity + Vector3.down * 6f) * step);
            Vector3 moved = transform.position - before;
            moved.y = 0f;
            // Preso atrás de uma parede enquanto o dono anda: volta sozinha.
            stuck = velocity.magnitude > 1f && moved.magnitude < velocity.magnitude * step * 0.2f ? stuck + step : 0f;
        }

        /// <summary>O inimigo mais perto dela, desde que o herói não fique para trás.</summary>
        void Choose(float distanceHome)
        {
            if (prey != null && (prey.IsDead || prey.Tamed || (prey.transform.position - owner.transform.position).magnitude > 13f)) prey = null;
            if (distanceHome > 12f) prey = null;
            else if (prey == null) prey = EnemyAI.Nearest(transform.position, 9f);
        }

        Vector3 Follow(Vector3 home)
        {
            biteTime = -1f;
            rig.Play(Clip.Move);
            // Cura do dono também fora da briga.
            if (Kind.Gift == PetGift.Mend && Time.time >= nextGift) Gift(null);
            float distance = home.magnitude;
            if (distance < 2.3f) return Vector3.zero;
            Face(home, 500f);
            return home / distance * Mathf.Min(Kind.Pace * 1.25f, (distance - 1.8f) * 4f);
        }

        Vector3 Hunt(float step)
        {
            Vector3 offset = prey.transform.position - transform.position;
            offset.y = 0f;
            float distance = offset.magnitude - prey.Radius;
            if (Time.time >= nextGift && Time.time >= breathUntil && Gift(offset)) return Vector3.zero;
            if (biteTime >= 0f)
            {
                biteTime += step * (Time.time < frenzyUntil ? 2f : 1f);
                rig.Play(biteTime < 0.2f ? Clip.Windup : Clip.Strike, biteTime < 0.2f ? biteTime / 0.2f : (biteTime - 0.2f) / 0.35f);
                Face(offset, 700f);
                if (!bitten && biteTime >= 0.24f)
                {
                    bitten = true;
                    if (distance <= Kind.Reach + 0.7f)
                    {
                        Vector3 spot = prey.transform.position;
                        EnemyAI main = prey;
                        Bite(prey, 1f);
                        if (Kind.Gift == PetGift.Pack && Form >= 2 && Frenzied)
                        {
                            foreach (EnemyAI other in EnemyAI.Snapshot()) if (other != main && (other.transform.position - spot).magnitude < 2.2f + other.Radius) Bite(other, 0.7f);
                        }
                    }
                }
                if (biteTime >= 0.55f) biteTime = -1f;
                return Vector3.zero;
            }
            rig.Play(Clip.Move);
            Face(offset, 700f);
            if (distance <= Kind.Reach)
            {
                if (Time.time < nextBite || Time.time < breathUntil) return Vector3.zero;
                nextBite = Time.time + Kind.Every * (Time.time < frenzyUntil ? 0.5f : 1f);
                biteTime = 0f;
                bitten = false;
                return Vector3.zero;
            }
            return offset.normalized * (Kind.Pace * (Time.time < frenzyUntil ? 1.3f : 1f));
        }

        void Bite(EnemyAI enemy, float force)
        {
            Vector3 way = enemy.transform.position - transform.position;
            way.y = 0f;
            Sound.PlayAt("mordida", transform.position, 0.5f);
            owner.PetStrike(enemy, stats.PetForce(Kind) * force, Kind.Element, way.normalized);
        }

        /// <summary>O dom da fera. Devolve false quando não há motivo para gastar.</summary>
        bool Gift(Vector3? toward)
        {
            float every = Kind.GiftEvery;
            Vector3 center = transform.position;
            switch (Kind.Gift)
            {
                case PetGift.Howl:
                    if (toward == null || toward.Value.magnitude > 5f) return false;
                    Sound.PlayAt("uivo", center, 0.6f);
                    float howl = Form >= 1 ? 7f : 5.2f;
                    Effects.Burst(center + Vector3.up * 0.7f, Element.Spirit, howl - 0.7f);
                    foreach (EnemyAI enemy in EnemyAI.Snapshot())
                    {
                        if ((enemy.transform.position - center).magnitude > howl) continue;
                        Bite(enemy, 0.8f);
                        enemy.Stun(Form == 3 ? 2.5f : Form >= 1 ? 2f : 1.5f);
                    }
                    if (Form >= 2) owner.ReleaseGhosts(Form == 3 ? 6 : 3);
                    break;
                case PetGift.Pack:
                    if (toward == null || toward.Value.magnitude > 4f) return false;
                    Sound.PlayAt("rosnado", center, 0.7f);
                    frenzyUntil = Time.time + (Form >= 1 ? 6f : 4f);
                    rig.Flash(new Color(0.55f, 0.06f, 0.03f), false);
                    break;
                case PetGift.Mend:
                    if (stats.Health.Fraction > 0.7f) return false;
                    Sound.PlayAt("luz", center, 0.5f);
                    Effects.Pillar(owner.transform.position, Element.Spirit, 0.8f);
                    stats.Heal(Form == 3 ? 0.25f : 0.12f + 0.04f * Form);
                    if (Form >= 2)
                    {
                        Effects.Burst(owner.transform.position + Vector3.up * 0.6f, Element.Ice, 4f);
                        foreach (EnemyAI enemy in EnemyAI.Snapshot()) if ((enemy.transform.position - owner.transform.position).magnitude < 4.5f) enemy.Chill(2.5f);
                    }
                    if (Form == 3) stats.Shield(6f);
                    health.Heal(health.Max / 5);
                    break;
                case PetGift.Pounce:
                    if (toward == null || toward.Value.magnitude < 3f || toward.Value.magnitude > (Form >= 1 ? 12f : 9f)) return false;
                    Sound.PlayAt("rosnado", center, 0.7f);
                    leapWay = toward.Value;
                    leapLeft = 0.36f;
                    every = Form >= 1 ? 4.5f : 6f;
                    break;
                case PetGift.Guard:
                    if (toward == null || toward.Value.magnitude > 4f) return false;
                    Sound.PlayAt("bruto_ataque", center, 0.7f);
                    Sound.PlayAt("impacto", center, 0.6f);
                    Effects.Burst(center + Vector3.up * 0.4f, Element.Fire, 3.4f);
                    Effects.Dust(center, 3f, 14);
                    tauntUntil = Time.time + (Form >= 1 ? 7f : 5f);
                    if (Form == 3) stats.Shield(7f);
                    foreach (EnemyAI enemy in EnemyAI.Snapshot()) if ((enemy.transform.position - center).magnitude <= 3.8f + enemy.Radius) Bite(enemy, 1.4f);
                    every = 10f;
                    break;
                case PetGift.Foxfire:
                    if (toward == null || toward.Value.magnitude > 9f) return false;
                    Sound.PlayAt("fogo", center, 0.5f);
                    int tails = 1 + 2 * Form;
                    for (int i = 0; i < tails; i++)
                    {
                        Vector3 way = Quaternion.Euler(0f, 180f + (i - (tails - 1) * 0.5f) * 24f, 0f) * transform.forward;
                        PetFlame.Launch(owner, center + way * 0.7f + Vector3.up * 1.1f, way, stats.PetForce(Kind) * (tails == 1 ? 1.8f : 1f), Form);
                    }
                    every = 6f;
                    break;
                default:
                    if (toward == null || toward.Value.magnitude > 6f) return false;
                    Sound.PlayAt("sopro", center, 0.6f);
                    breathUntil = Time.time + 1.5f;
                    if (Form == 3)
                    {
                        List<EnemyAI> marks = EnemyAI.Snapshot();
                        for (int i = 0; i < 3 && marks.Count > 0; i++)
                        {
                            EnemyAI mark = marks[Random.Range(0, marks.Count)];
                            marks.Remove(mark);
                            if ((mark.transform.position - center).magnitude < 12f) FallingSpell.Cast(owner, mark.transform.position, Element.Fire, 2.4f, 1.4f, 0.4f + 0.25f * i);
                        }
                    }
                    break;
            }
            nextGift = Time.time + every * (1f - 0.12f * Form);
            return true;
        }

        Vector3 Leap(float step)
        {
            leapLeft -= step;
            rig.Play(Clip.Windup, 0.6f);
            float phase = 1f - Mathf.Clamp01(leapLeft / 0.36f);
            rig.transform.localPosition = Vector3.up * (Mathf.Sin(phase * Mathf.PI) * 1.1f / Kind.Scale);
            if (leapLeft <= 0f)
            {
                rig.transform.localPosition = Vector3.zero;
                Effects.Dust(transform.position, 1.2f, 8);
                if (prey != null && (prey.transform.position - transform.position).magnitude < 3f + prey.Radius)
                {
                    EnemyAI main = prey;
                    Bite(main, 3f);
                    if (Form >= 2)
                    {
                        Effects.Burst(transform.position + Vector3.up * 0.5f, Element.Holy, 3f);
                        foreach (EnemyAI other in EnemyAI.Snapshot()) if (other != main && (other.transform.position - transform.position).magnitude < 3.2f + other.Radius) Bite(other, 1.2f);
                    }
                    if (Form == 3 && main.IsDead) nextGift = Time.time;
                }
                return Vector3.zero;
            }
            return leapWay / 0.36f * 0.85f;
        }

        void Breathe()
        {
            float length = Form >= 1 ? 7f : 5f;
            rig.Play(Clip.Invoke, 0.65f);
            Vector3 mouth = transform.position + Vector3.up * 0.75f;
            for (int i = 0; i < 2; i++)
            {
                Vector3 way = Quaternion.Euler(0f, Random.Range(-24f, 24f), 0f) * transform.forward;
                float reach = Random.Range(0.6f, length);
                Effects.Trail(mouth + way * reach, Element.Fire, 0.35f + reach / length);
            }
            if (Form >= 2 && Random.value < 0.12f) Effects.Lightning(mouth, mouth + Quaternion.Euler(0f, Random.Range(-20f, 20f), 0f) * transform.forward * length);
            if (Time.time < nextFlame) return;
            nextFlame = Time.time + 0.3f;
            foreach (EnemyAI enemy in EnemyAI.Snapshot())
            {
                Vector3 offset = enemy.transform.position - transform.position;
                offset.y = 0f;
                if (offset.magnitude <= length + enemy.Radius && Vector3.Angle(transform.forward, offset) < 32f) owner.PetStrike(enemy, stats.PetForce(Kind) * (Form >= 2 ? 1f : 0.7f), Form >= 2 ? Element.Lightning : Element.Fire, offset.normalized);
            }
        }

        void Face(Vector3 way, float rate)
        {
            if (way.sqrMagnitude < 0.01f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(way), rate * Time.deltaTime);
        }
    }

    /// <summary>Chama azul da raposa: sai para trás, dá a volta e persegue o inimigo mais perto.</summary>
    public class PetFlame : MonoBehaviour
    {
        PlayerController owner;
        Vector3 way;
        float force, life = 3f, trail;
        int form;

        public static void Launch(PlayerController owner, Vector3 from, Vector3 way, float force, int form)
        {
            PetFlame flame = new GameObject("Chama").AddComponent<PetFlame>();
            flame.transform.position = from;
            flame.owner = owner;
            flame.way = way;
            flame.force = force;
            flame.form = form;
        }

        void Update()
        {
            float step = Time.deltaTime;
            life -= step;
            EnemyAI target = EnemyAI.Nearest(transform.position, 14f);
            if (target != null)
            {
                Vector3 wanted = target.transform.position - transform.position;
                wanted.y = 0f;
                if (wanted.sqrMagnitude > 0.01f) way = Vector3.RotateTowards(way, wanted.normalized, 7f * step, 0f);
            }
            transform.position += way * (9f * step);
            trail += step * 40f;
            while (trail > 1f)
            {
                trail -= 1f;
                Effects.Trail(transform.position, Element.Ice, 0.5f);
            }
            EnemyAI hit = EnemyAI.Nearest(transform.position, 0.5f);
            if (hit == null && life > 0f) return;
            Effects.Burst(transform.position, Element.Ice, 1f);
            if (hit != null)
            {
                owner.PetStrike(hit, force, Element.Ice, way);
                if (form >= 2) hit.Chill(1.5f);
                if (form == 3) owner.GetComponent<PlayerStats>().AddFury(3f);
            }
            Destroy(gameObject);
        }
    }
}
