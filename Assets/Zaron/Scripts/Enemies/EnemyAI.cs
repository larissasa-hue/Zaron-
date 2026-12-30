// Os estáticos deste arquivo se refazem sozinhos ao iniciar o jogo.
#pragma warning disable UAL0010, UAL0013
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Zaron
{
    /// <summary>Dom dos campeões, inimigos mais fortes que sempre soltam item.</summary>
    public enum EliteTrait { None, Swift, Burning, Vampire, Armored, Split }

    /// <summary>Persegue o jogador, avisa que vai bater e ataca.</summary>
    [RequireComponent(typeof(CharacterController), typeof(Health))]
    public class EnemyAI : MonoBehaviour
    {
        enum State { Rise, Chase, Windup, Recover, Stagger, Special, Dead, Yield }

        const float SpecialTime = 1.1f;

        const float RiseTime = 0.7f;
        const float StaggerTime = 0.22f;
        const float DeathTime = 5f; // o corpo fica um pouco e depois afunda

        static readonly List<EnemyAI> alive = new List<EnemyAI>();
        public static IReadOnlyList<EnemyAI> Alive { get { return alive; } }

        /// <summary>Cópia da lista, segura para laços em que inimigos morrem.</summary>
        public static List<EnemyAI> Snapshot() { return new List<EnemyAI>(alive); }

        /// <summary>O mais próximo do ponto, contando a partir da borda do corpo.</summary>
        public static EnemyAI Nearest(Vector3 point, float maxDistance)
        {
            EnemyAI best = null;
            foreach (EnemyAI enemy in alive)
            {
                Vector3 offset = enemy.transform.position - point;
                offset.y = 0f;
                float distance = offset.magnitude - enemy.Radius;
                if (distance >= maxDistance) continue;
                maxDistance = distance;
                best = enemy;
            }
            return best;
        }

        static readonly Color FrostColor = new Color(0.10f, 0.35f, 0.75f);
        static readonly Color WindupColor = new Color(0.55f, 0.16f, 0.03f);
        static readonly Color HurtColor = new Color(0.38f, 0.32f, 0.27f);

        public EnemyKind Kind { get; private set; }
        public Health Health { get { return health; } }
        public bool IsDead { get { return health.IsDead; } }
        public float Radius { get { return 0.4f * Kind.Scale * Kind.Girth; } }

        public EliteTrait Elite { get; private set; }
        static readonly string[] traitNames = { "", "Veloz", "Ardente", "Sanguinário", "Blindado", "Partido" };
        public static readonly string[] TraitTexts =
        {
            "", "Anda e bate mais rápido.", "Ao morrer, deixa um fogo no chão: afaste-se.", "Recupera vida quando acerta você.", "Recebe 40% menos dano.", "Ao morrer, vira dois."
        };
        static readonly Color[] traitColors =
        {
            Color.white, new Color(0.95f, 0.85f, 0.25f), new Color(1f, 0.32f, 0.06f), new Color(0.80f, 0.05f, 0.12f), new Color(0.45f, 0.60f, 0.85f), new Color(0.55f, 0.25f, 0.90f)
        };
        public static string TraitName(EliteTrait trait) { return traitNames[(int)trait]; }
        public string Title { get { return Elite == EliteTrait.None ? Kind.Title : Kind.Title + " " + traitNames[(int)Elite]; } }

        public event Action<EnemyAI> Struck;
        public event Action<EnemyAI, int, bool> Hit;
        public event Action<EnemyAI> Killed;
        /// <summary>A fera cansou e deitou.</summary>
        public event Action<EnemyAI> Yielded;
        public bool Tamed { get { return state == State.Yield; } }
        public event Action Slammed;

        CharacterController body;
        Health health;
        Health hero; // o jogador
        Health target; // em quem ele está de olho agora: o jogador ou a fera dele
        Transform bar;
        Transform barFill;
        Transform warning;
        Transform figure;
        Rig rig;
        int damage;
        State state;
        float stateTime;
        Vector3 push;
        float staggerTime;
        float chillUntil;
        bool chilled;
        System.Action special;
        // Último golpe recebido: decide como o corpo cai.
        Vector3 blow;
        bool heavyBlow;
        bool shattered;

        public void Setup(EnemyKind kind, int power, Health player, Rig visual)
        {
            Kind = kind;
            damage = power;
            hero = target = player;
            rig = visual;
            rig.Tint(kind.Tint);
            figure = visual.transform;
            Enter(State.Rise);
            figure.localPosition = Vector3.down * 2f;
            if (!kind.Straw && (kind.Boss || UnityEngine.Random.value < 0.4f)) Growl(kind.Boss ? 1f : 0.55f);

            if (!kind.Boss) // a vida do chefe aparece no topo da tela
            {
                bar = new GameObject("Barra de vida").transform;
                bar.SetParent(transform, false);
                bar.localPosition = Vector3.up * 2.35f;
                bar.localScale = new Vector3(0.95f, 0.07f, 0.05f);
                Shapes.CreateGlow(PrimitiveType.Cube, "Fundo", bar, Vector3.zero, Vector3.one, new Color(0.05f, 0.02f, 0.02f));
                barFill = Shapes.CreateGlow(PrimitiveType.Cube, "Vida", bar, Vector3.back, Vector3.one, new Color(0.8f, 0.08f, 0.08f)).transform;
                bar.gameObject.SetActive(false);
            }
            if (kind.SlamRadius > 0f)
            {
                warning = Effects.Disc("Aviso", transform, kind.SlamRadius / kind.Scale, new Color(0.42f, 0.012f, 0.006f, 0.8f)).transform;
                warning.localPosition = Vector3.up * 0.06f;
                warning.gameObject.SetActive(false);
            }
        }

        /// <summary>Vira campeão: círculo colorido no chão e um dom.</summary>
        public void Promote(EliteTrait trait)
        {
            Elite = trait;
            Color color = traitColors[(int)trait];
            color.a = 0.75f;
            Effects.Disc("Campeão", transform, 0.95f * Kind.Girth, color).transform.localPosition = Vector3.up * 0.09f;
        }

        void Awake()
        {
            body = GetComponent<CharacterController>();
            health = GetComponent<Health>();
            health.Died += OnDied;
        }

        void OnEnable() { alive.Add(this); }
        void OnDisable() { alive.Remove(this); }

        void Update()
        {
            if (hero == null) return;
            if (state == State.Yield)
            {
                rig.Speed = 0f;
                rig.Play(Clip.Dead);
                figure.localPosition = Vector3.down * 0.16f;
                return;
            }
            if (state == State.Chase || target == null) Choose();
            // Congelado: os pequenos param, os grandes ficam lentos.
            float pace = 1f;
            if (chilled && state != State.Dead)
            {
                if (Time.time < chillUntil) pace = Kind.SlamRadius > 0f ? 0.45f : 0f;
                else
                {
                    chilled = false;
                    rig.Flash(state == State.Windup ? WindupColor : Color.black, state == State.Windup);
                }
            }
            if (Elite == EliteTrait.Swift) pace *= 1.4f;
            rig.Pace = pace;
            stateTime += Time.deltaTime * pace;

            Vector3 toPlayer = target.transform.position - transform.position;
            toPlayer.y = 0f;
            float distance = toPlayer.magnitude;
            Vector3 velocity = Vector3.zero;
            Animate();

            switch (state)
            {
                case State.Dead:
                    // O corpo é jogado na direção do golpe e escorrega até parar.
                    if (push.sqrMagnitude > 0.01f)
                    {
                        float edge = Places.HalfSize;
                        Vector3 place = transform.position + push * Time.deltaTime;
                        place.x = Mathf.Clamp(place.x, -edge, edge);
                        place.z = Mathf.Clamp(place.z, -edge, edge);
                        transform.position = place;
                        push = Vector3.MoveTowards(push, Vector3.zero, 16f * Time.deltaTime);
                    }
                    float fall = Mathf.Clamp01(stateTime / 0.4f);
                    // Quem anda em quatro patas tomba de lado.
                    figure.localRotation = Kind.Style == RigStyle.Dragon ? Quaternion.Euler(0f, 0f, 80f * fall * fall) : Quaternion.Euler(-86f * fall * fall, 0f, 0f);
                    figure.localPosition = Vector3.up * (0.12f * fall - 0.6f * Mathf.Clamp01(stateTime - DeathTime + 1f));
                    if (stateTime >= (shattered ? 1f : DeathTime)) Destroy(gameObject);
                    return;

                case State.Rise: // sai do chão
                    figure.localPosition = Vector3.down * (2f * (1f - Mathf.Clamp01(stateTime / RiseTime)));
                    Face(toPlayer);
                    if (stateTime >= RiseTime) Enter(State.Chase);
                    break;

                case State.Chase:
                    if (target.IsDead || Kind.Straw) break;
                    Face(toPlayer);
                    if (distance <= Kind.AttackRange) StartWindup();
                    else velocity = (toPlayer / distance + Separation()).normalized * Kind.Speed;
                    break;

                case State.Windup:
                    // Não gira durante o aviso: dá para escapar andando ou esquivando.
                    if (stateTime >= Kind.Windup) Strike(toPlayer, distance);
                    break;

                case State.Special:
                    if (special != null && stateTime >= SpecialTime * 0.45f)
                    {
                        System.Action effect = special;
                        special = null;
                        effect();
                    }
                    if (stateTime >= SpecialTime) Enter(State.Chase);
                    break;

                case State.Recover:
                    if (stateTime >= Kind.Recover) Enter(State.Chase);
                    break;

                case State.Stagger:
                    if (stateTime >= staggerTime) Enter(State.Chase);
                    break;
            }

            // Pode ter morrido agora, no próprio golpe, pelos espinhos ou pela armadura do jogador.
            if (state == State.Dead || state == State.Yield) return;
            rig.Speed = velocity.magnitude;
            push = Vector3.MoveTowards(push, Vector3.zero, 30f * Time.deltaTime);
            body.Move((velocity * pace + push + Vector3.down * 5f) * Time.deltaTime);
        }

        /// <summary>Escolhe entre o jogador e a fera dele. O urso rugindo chama todos para si.</summary>
        void Choose()
        {
            target = hero;
            Pet pet = Pet.Active;
            if (pet == null || pet.IsDown || Kind.Beast >= 0) return;
            float toPet = (pet.transform.position - transform.position).magnitude, toHero = (hero.transform.position - transform.position).magnitude;
            if (hero.IsDead || pet.Taunting && toPet < 10f || !Kind.Boss && toPet < toHero * 0.7f) target = pet.Health;
        }

        void LateUpdate()
        {
            Camera view = Camera.main;
            if (bar != null && view != null) bar.rotation = view.transform.rotation;
        }

        /// <summary>O chefe para, ergue os braços e solta o golpe especial.</summary>
        public bool BeginSpecial(System.Action effect)
        {
            if (state != State.Chase || target.IsDead) return false;
            Enter(State.Special);
            special = effect;
            Growl(1f);
            Barks.Enemy(this, 0.7f);
            rig.Flash(WindupColor, true);
            return true;
        }

        void Animate()
        {
            switch (state)
            {
                case State.Windup: rig.Play(Clip.Windup, stateTime / Kind.Windup); break;
                case State.Recover: rig.Play(Clip.Strike, stateTime / Kind.Recover); break;
                case State.Stagger: rig.Play(Clip.Stagger); break;
                case State.Special: rig.Play(Clip.Invoke, stateTime / SpecialTime); break;
                case State.Dead: rig.Play(Clip.Dead); break;
                default: rig.Play(Clip.Move); break;
            }
        }

        void StartWindup()
        {
            Enter(State.Windup);
            Sound.PlayAt(Kind.Voice == "fera" ? "mordida" : Kind.Voice == "sombra" ? "fantasma" : (Kind.Voice == "chefe" ? "bruto" : Kind.Voice) + "_ataque", transform.position, 0.6f);
            Barks.Enemy(this, Kind.Boss ? 0.35f : 0.12f);
            rig.Flash(WindupColor, true);
            if (warning != null) warning.gameObject.SetActive(true);
        }

        void Strike(Vector3 toPlayer, float distance)
        {
            bool slam = Kind.SlamRadius > 0f;
            bool reached = slam
                ? distance <= Kind.SlamRadius
                : distance <= Kind.AttackRange + 0.4f && Vector3.Angle(transform.forward, toPlayer) < 70f;
            Enter(State.Recover);
            // O golpe em área também pega quem não era o alvo.
            if (slam && target != hero && Flat(hero.transform.position) <= Kind.SlamRadius) hero.TakeDamage(damage);
            else if (slam && target == hero && Pet.Active != null && Flat(Pet.Active.transform.position) <= Kind.SlamRadius) Pet.Active.Health.TakeDamage(damage);
            if (reached && target != null && target.TakeDamage(damage))
            {
                if (Elite == EliteTrait.Vampire) health.Heal(Mathf.CeilToInt(health.Max * 0.12f));
                if (Struck != null && target == hero) Struck(this);
            }
            if (!slam) return;
            Sound.PlayAt("impacto", transform.position, 0.8f);
            Effects.Dust(transform.position + transform.forward * (1.2f * Kind.Scale), Kind.SlamRadius, 26);
            if (Slammed != null) Slammed();
        }

        float Flat(Vector3 point)
        {
            Vector3 offset = point - transform.position;
            offset.y = 0f;
            return offset.magnitude;
        }

        /// <summary>A fera deita e espera. Não conta mais como inimiga.</summary>
        void Yield()
        {
            Enter(State.Yield);
            alive.Remove(this);
            body.enabled = false;
            push = Vector3.zero;
            if (bar != null) bar.gameObject.SetActive(false);
            Sound.PlayAt("fera_feliz", transform.position, 0.8f);
            if (Yielded != null) Yielded(this);
        }

        public void TakeHit(int amount, bool critical, Vector3 direction, Element element)
        {
            if (state == State.Yield) return;
            // Fera não morre: o golpe mais forte só a deixa por um fio.
            if (Kind.Beast >= 0) amount = Mathf.Min(amount, health.Current - 1);
            if (Elite == EliteTrait.Armored) amount = Mathf.Max(1, Mathf.RoundToInt(amount * 0.6f));
            blow = direction;
            // Despedaça com crítico, com muito dano sobrando ou congelado.
            heavyBlow = critical || amount > health.Max * 0.8f || chilled && Time.time < chillUntil;
            if (!health.TakeDamage(amount)) return;
            if (Hit != null) Hit(this, amount, critical);
            if (critical) Sound.PlayAt("critico", transform.position, 0.7f);
            else Sound.PlayAnyAt("acerto", 3, transform.position, 0.6f);
            Vector3 wound = transform.position + Vector3.up * (1.2f * Kind.Scale) - direction * Radius;
            if (Kind.Straw) Effects.Sparks(wound, new Color(0.9f, 0.68f, 0.30f, 1f), 12);
            else if (element == Element.Steel) Effects.Blood(wound, direction, critical ? 1.6f : 1f);
            else Effects.Trail(wound, element, 0.8f * Kind.Scale);
            Effects.Sparks(wound, critical ? new Color(1.6f, 0.8f, 0.2f, 1f) : new Color(1.1f, 0.7f, 0.4f, 0.8f), critical ? 9 : 4);
            if (state != State.Windup) rig.Flash(HurtColor, false);

            if (bar != null)
            {
                float fraction = health.Fraction;
                bar.gameObject.SetActive(!health.IsDead);
                barFill.localScale = new Vector3(fraction, 1f, 1f);
                barFill.localPosition = new Vector3((fraction - 1f) * 0.5f, 0f, -1f);
            }
            if (health.IsDead) return;
            if (Kind.Beast >= 0 && health.Fraction <= 0.25f)
            {
                Yield();
                return;
            }

            // Grandes não recuam. Golpe já anunciado não é interrompido: é preciso esquivar.
            if (Kind.SlamRadius > 0f || state == State.Windup || state == State.Rise) return;
            if (!Kind.Straw) push = direction * 6f;
            staggerTime = StaggerTime;
            Enter(State.Stagger);
            rig.Flash(HurtColor, false);
        }

        /// <summary>Gelo: para os pequenos e deixa os grandes lentos.</summary>
        public void Chill(float seconds)
        {
            if (IsDead || state == State.Yield) return;
            chilled = true;
            chillUntil = Time.time + seconds;
            rig.Flash(FrostColor, true);
        }

        /// <summary>Puxado por um poder. Chefes não saem do lugar, e os grandes vão devagar.</summary>
        public void Drag(Vector3 step)
        {
            if (IsDead || Kind.Boss || Kind.Straw || state == State.Rise || state == State.Yield) return;
            body.Move(step * (Kind.SlamRadius > 0f ? 0.4f : 1f));
        }

        /// <summary>Atordoa por mais tempo e cancela o golpe, menos no chefe.</summary>
        public void Stun(float seconds)
        {
            if (IsDead || Kind.Boss || state == State.Rise || state == State.Yield) return;
            staggerTime = seconds;
            Enter(State.Stagger);
            rig.Flash(HurtColor, false);
        }

        void OnDied()
        {
            alive.Remove(this);
            body.enabled = false;
            if (Kind.Straw)
            {
                Sound.PlayAt("impacto", transform.position, 0.6f);
                Effects.Dust(transform.position, 1f, 14);
                Enter(State.Dead);
                if (Killed != null) Killed(this);
                return;
            }
            Sound.PlayAt(Kind.Voice == "chefe" ? "chefe" : Kind.Voice == "dragao" ? "dragao_choro" : Kind.Voice == "sombra" ? "fantasma" : Kind.Voice == "fera" ? "fera_feliz" : Kind.Voice + "_morte", transform.position, Kind.Boss ? 1f : 0.6f);
            Enter(State.Dead);
            push = blow * (heavyBlow ? 9f : 5f) / Kind.Scale;
            // Só os pequenos se despedaçam: o corpo some e os pedaços voam.
            shattered = heavyBlow && Kind.SlamRadius <= 0f;
            if (shattered)
            {
                figure.gameObject.SetActive(false);
                bool frozen = chilled && Time.time < chillUntil;
                Fragment.Burst(transform.position, blow, Kind.Scale, frozen);
                Effects.Blood(transform.position + Vector3.up * Kind.Scale, blow, frozen ? 0.4f : 2f);
                Sound.PlayAt(frozen ? "gelo" : "despedacar", transform.position, 0.7f);
            }
            if (Kind.Boss) HitStop.Play(1.1f, 0.25f);
            else if (Kind.SlamRadius > 0f || Elite != EliteTrait.None) HitStop.Play(0.09f, 0.08f);
            Effects.Stain(transform.position - transform.forward * Kind.Scale, 2.2f * Kind.Scale);
            if (Killed != null) Killed(this);
        }

        void Growl(float volume)
        {
            if (Kind.Voice == "oco") Sound.PlayAnyAt("oco", 3, transform.position, volume);
            else if (Kind.Voice == "bruto") Sound.PlayAnyAt("bruto", 2, transform.position, volume);
            else Sound.PlayAt(Kind.Voice == "fera" ? "rosnado" : Kind.Voice == "sombra" ? "fantasma" : Kind.Voice, transform.position, volume);
        }

        void Enter(State next)
        {
            state = next;
            stateTime = 0f;
            rig.Flash(Color.black, false);
            figure.localRotation = Quaternion.identity;
            if (next != State.Rise) figure.localPosition = Vector3.zero;
            if (warning != null) warning.gameObject.SetActive(false);
        }

        void Face(Vector3 direction)
        {
            if (direction.sqrMagnitude < 0.01f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation,
                Quaternion.LookRotation(direction), 420f * Time.deltaTime);
        }

        /// <summary>Evita que os inimigos andem uns dentro dos outros.</summary>
        Vector3 Separation()
        {
            Vector3 result = Vector3.zero;
            foreach (EnemyAI other in alive)
            {
                if (other == this) continue;
                Vector3 away = transform.position - other.transform.position;
                away.y = 0f;
                float distance = away.magnitude;
                float space = Radius + other.Radius + 0.6f;
                if (distance > 0.01f && distance < space) result += away / distance * (space - distance);
            }
            return result;
        }
    }
}
