using System;
using System.Collections.Generic;
using UnityEngine;

namespace Zaron
{
    /// <summary>Persegue o jogador, avisa que vai bater e ataca.</summary>
    [RequireComponent(typeof(CharacterController), typeof(Health))]
    public class EnemyAI : MonoBehaviour
    {
        enum State { Rise, Chase, Windup, Recover, Stagger, Dead }

        const float RiseTime = 0.7f;
        const float StaggerTime = 0.22f;
        const float DeathTime = 5f; // o corpo fica um pouco e depois afunda

        static readonly List<EnemyAI> alive = new List<EnemyAI>();
        public static IReadOnlyList<EnemyAI> Alive { get { return alive; } }

        static readonly Color WindupColor = new Color(0.55f, 0.16f, 0.03f);
        static readonly Color HurtColor = new Color(0.38f, 0.32f, 0.27f);

        public EnemyKind Kind { get; private set; }
        public Health Health { get { return health; } }
        public bool IsDead { get { return health.IsDead; } }
        public float Radius { get { return 0.4f * Kind.Scale; } }

        public event Action<EnemyAI, int, bool> Hit;
        public event Action<EnemyAI> Killed;
        public event Action Slammed;

        CharacterController body;
        Health health;
        Health target;
        Transform bar;
        Transform barFill;
        Transform warning;
        Transform figure;
        Rig rig;
        int damage;
        State state;
        float stateTime;
        Vector3 push;

        public void Setup(EnemyKind kind, int power, Health player, Rig visual)
        {
            Kind = kind;
            damage = power;
            target = player;
            rig = visual;
            figure = visual.transform;
            Enter(State.Rise);
            figure.localPosition = Vector3.down * 2f;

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
            if (target == null) return;
            stateTime += Time.deltaTime;

            Vector3 toPlayer = target.transform.position - transform.position;
            toPlayer.y = 0f;
            float distance = toPlayer.magnitude;
            Vector3 velocity = Vector3.zero;
            Animate();

            switch (state)
            {
                case State.Dead:
                    float fall = Mathf.Clamp01(stateTime / 0.4f);
                    figure.localRotation = Quaternion.Euler(-86f * fall * fall, 0f, 0f);
                    figure.localPosition = Vector3.up * (0.12f * fall - 0.6f * Mathf.Clamp01(stateTime - DeathTime + 1f));
                    if (stateTime >= DeathTime) Destroy(gameObject);
                    return;

                case State.Rise: // sai do chão
                    figure.localPosition = Vector3.down * (2f * (1f - Mathf.Clamp01(stateTime / RiseTime)));
                    Face(toPlayer);
                    if (stateTime >= RiseTime) Enter(State.Chase);
                    break;

                case State.Chase:
                    if (target.IsDead) break;
                    Face(toPlayer);
                    if (distance <= Kind.AttackRange) StartWindup();
                    else velocity = (toPlayer / distance + Separation()).normalized * Kind.Speed;
                    break;

                case State.Windup:
                    // Não gira durante o aviso: dá para escapar andando ou esquivando.
                    if (stateTime >= Kind.Windup) Strike(toPlayer, distance);
                    break;

                case State.Recover:
                    if (stateTime >= Kind.Recover) Enter(State.Chase);
                    break;

                case State.Stagger:
                    if (stateTime >= StaggerTime) Enter(State.Chase);
                    break;
            }

            rig.Speed = velocity.magnitude;
            push = Vector3.MoveTowards(push, Vector3.zero, 30f * Time.deltaTime);
            body.Move((velocity + push + Vector3.down * 5f) * Time.deltaTime);
        }

        void LateUpdate()
        {
            Camera view = Camera.main;
            if (bar != null && view != null) bar.rotation = view.transform.rotation;
        }

        void Animate()
        {
            switch (state)
            {
                case State.Windup: rig.Play(Clip.Windup, stateTime / Kind.Windup); break;
                case State.Recover: rig.Play(Clip.Strike, stateTime / Kind.Recover); break;
                case State.Stagger: rig.Play(Clip.Stagger); break;
                case State.Dead: rig.Play(Clip.Dead); break;
                default: rig.Play(Clip.Move); break;
            }
        }

        void StartWindup()
        {
            Enter(State.Windup);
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
            if (reached) target.TakeDamage(damage);
            if (!slam) return;
            Effects.Dust(transform.position + transform.forward * (1.2f * Kind.Scale), Kind.SlamRadius, 26);
            if (Slammed != null) Slammed();
        }

        public void TakeHit(int amount, bool critical, Vector3 direction)
        {
            if (!health.TakeDamage(amount)) return;
            if (Hit != null) Hit(this, amount, critical);
            Vector3 wound = transform.position + Vector3.up * (1.2f * Kind.Scale) - direction * Radius;
            Effects.Blood(wound, direction, critical ? 1.6f : 1f);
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

            // Grandes não recuam. Golpe já anunciado não é interrompido: é preciso esquivar.
            if (Kind.SlamRadius > 0f || state == State.Windup || state == State.Rise) return;
            push = direction * 6f;
            Enter(State.Stagger);
            rig.Flash(HurtColor, false);
        }

        void OnDied()
        {
            alive.Remove(this);
            body.enabled = false;
            Enter(State.Dead);
            Effects.Stain(transform.position - transform.forward * Kind.Scale, 2.2f * Kind.Scale);
            if (Killed != null) Killed(this);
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
