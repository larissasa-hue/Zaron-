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
        const float DeathTime = 0.45f;

        static readonly List<EnemyAI> alive = new List<EnemyAI>();
        public static IReadOnlyList<EnemyAI> Alive { get { return alive; } }

        static readonly Color WindupColor = new Color(0.85f, 0.35f, 0.05f);
        static readonly Color HurtColor = new Color(0.95f, 0.9f, 0.85f);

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
        Renderer skin;
        Transform bar;
        Transform barFill;
        Transform warning;
        Transform figure;
        int damage;
        State state;
        float stateTime;
        Vector3 push;

        public void Setup(EnemyKind kind, int power, Health player, Transform visual, Renderer bodyRenderer)
        {
            Kind = kind;
            damage = power;
            target = player;
            figure = visual;
            skin = bodyRenderer;
            Enter(State.Rise, kind.Skin);
            figure.localPosition = Vector3.down * 2f;

            if (!kind.Boss) // a vida do chefe aparece no topo da tela
            {
                bar = new GameObject("Barra de vida").transform;
                bar.SetParent(transform, false);
                bar.localPosition = Vector3.up * 2.6f;
                bar.localScale = new Vector3(1.1f, 0.1f, 0.05f);
                Shapes.CreateGlow(PrimitiveType.Cube, "Fundo", bar, Vector3.zero, Vector3.one, new Color(0.05f, 0.02f, 0.02f));
                barFill = Shapes.CreateGlow(PrimitiveType.Cube, "Vida", bar, Vector3.back, Vector3.one, new Color(0.8f, 0.08f, 0.08f)).transform;
                bar.gameObject.SetActive(false);
            }
            if (kind.SlamRadius > 0f)
            {
                float size = kind.SlamRadius * 2f / kind.Scale;
                warning = Shapes.CreateGlow(PrimitiveType.Cylinder, "Aviso", transform, Vector3.up * 0.04f,
                    new Vector3(size, 0.005f, size), new Color(0.9f, 0.05f, 0.02f, 0.35f)).transform;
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

            switch (state)
            {
                case State.Dead:
                    figure.localRotation = Quaternion.Euler(-90f * Mathf.Clamp01(stateTime / 0.25f), 0f, 0f);
                    figure.localPosition = Vector3.down * Mathf.Clamp01(stateTime / DeathTime - 0.5f);
                    if (stateTime >= DeathTime) Destroy(gameObject);
                    return;

                case State.Rise: // sai do chão
                    figure.localPosition = Vector3.down * (2f * (1f - Mathf.Clamp01(stateTime / RiseTime)));
                    Face(toPlayer);
                    if (stateTime >= RiseTime) Enter(State.Chase, Kind.Skin);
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
                    if (stateTime >= Kind.Recover) Enter(State.Chase, Kind.Skin);
                    break;

                case State.Stagger:
                    if (stateTime >= StaggerTime) Enter(State.Chase, Kind.Skin);
                    break;
            }

            push = Vector3.MoveTowards(push, Vector3.zero, 30f * Time.deltaTime);
            body.Move((velocity + push + Vector3.down * 5f) * Time.deltaTime);
        }

        void LateUpdate()
        {
            Camera view = Camera.main;
            if (bar != null && view != null) bar.rotation = view.transform.rotation;
        }

        void StartWindup()
        {
            Enter(State.Windup, WindupColor);
            figure.localRotation = Quaternion.Euler(-18f, 0f, 0f);
            if (warning != null) warning.gameObject.SetActive(true);
        }

        void Strike(Vector3 toPlayer, float distance)
        {
            bool slam = Kind.SlamRadius > 0f;
            bool reached = slam
                ? distance <= Kind.SlamRadius
                : distance <= Kind.AttackRange + 0.4f && Vector3.Angle(transform.forward, toPlayer) < 70f;
            Enter(State.Recover, Kind.Skin);
            figure.localRotation = Quaternion.Euler(22f, 0f, 0f);
            if (reached) target.TakeDamage(damage);
            if (slam && Slammed != null) Slammed();
        }

        public void TakeHit(int amount, bool critical, Vector3 direction)
        {
            if (!health.TakeDamage(amount)) return;
            if (Hit != null) Hit(this, amount, critical);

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
            Enter(State.Stagger, HurtColor);
        }

        void OnDied()
        {
            alive.Remove(this);
            body.enabled = false;
            Enter(State.Dead, Kind.Skin);
            if (Killed != null) Killed(this);
        }

        void Enter(State next, Color color)
        {
            state = next;
            stateTime = 0f;
            Shapes.Paint(skin, color);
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
