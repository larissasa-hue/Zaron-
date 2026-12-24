using System.Collections.Generic;
using UnityEngine;

namespace Zaron
{
    /// <summary>Persegue o jogador, avisa que vai bater (fica laranja) e ataca.</summary>
    [RequireComponent(typeof(CharacterController), typeof(Health))]
    public class EnemyAI : MonoBehaviour
    {
        enum State { Chase, Windup, Recover, Stagger, Dead }

        static readonly List<EnemyAI> alive = new List<EnemyAI>();
        public static IReadOnlyList<EnemyAI> Alive { get { return alive; } }

        public float speed = 3.2f;
        public int damage = 12;
        public float attackRange = 1.9f;
        public float windupTime = 0.55f;
        public float recoverTime = 0.8f;
        public float staggerTime = 0.25f;

        static readonly Color NormalColor = new Color(0.45f, 0.08f, 0.10f);
        static readonly Color WindupColor = new Color(1.00f, 0.50f, 0.05f);
        static readonly Color HurtColor = Color.white;

        CharacterController body;
        Health health;
        Health target;
        Renderer skin;
        Transform barFill;
        Transform bar;
        State state;
        float stateTime;
        Vector3 push;

        public void Setup(Health player, Renderer bodyRenderer, Transform healthBar, Transform healthFill)
        {
            target = player;
            skin = bodyRenderer;
            bar = healthBar;
            barFill = healthFill;
            Shapes.Paint(skin, NormalColor);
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

            if (state == State.Dead)
            {
                transform.localScale = Vector3.one * Mathf.Clamp01(1f - stateTime / 0.4f);
                if (stateTime >= 0.4f) Destroy(gameObject);
                return;
            }

            Vector3 toPlayer = target.transform.position - transform.position;
            toPlayer.y = 0f;
            float distance = toPlayer.magnitude;
            Vector3 velocity = Vector3.zero;

            switch (state)
            {
                case State.Chase:
                    if (target.IsDead) break;
                    Face(toPlayer);
                    if (distance <= attackRange) Enter(State.Windup, WindupColor);
                    else velocity = (toPlayer / distance + Separation()).normalized * speed;
                    break;

                case State.Windup:
                    // Não gira durante o aviso: dá para escapar andando ou esquivando.
                    if (stateTime < windupTime) break;
                    if (distance <= attackRange + 0.4f && Vector3.Angle(transform.forward, toPlayer) < 70f)
                    {
                        target.TakeDamage(damage);
                    }
                    Enter(State.Recover, NormalColor);
                    break;

                case State.Recover:
                    if (stateTime >= recoverTime) Enter(State.Chase, NormalColor);
                    break;

                case State.Stagger:
                    if (stateTime >= staggerTime) Enter(State.Chase, NormalColor);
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

        public void TakeHit(int amount, Vector3 direction)
        {
            if (!health.TakeDamage(amount)) return;
            float fraction = health.Fraction;
            barFill.localScale = new Vector3(fraction, 1f, 1f);
            barFill.localPosition = new Vector3((fraction - 1f) * 0.5f, 0f, -0.1f);
            push = direction * 7f;
            // O golpe já anunciado não é interrompido: o jogador precisa esquivar.
            if (!health.IsDead && state != State.Windup) Enter(State.Stagger, HurtColor);
        }

        void OnDied()
        {
            alive.Remove(this);
            body.enabled = false;
            bar.gameObject.SetActive(false);
            Enter(State.Dead, HurtColor);
        }

        void Enter(State next, Color color)
        {
            state = next;
            stateTime = 0f;
            Shapes.Paint(skin, color);
        }

        void Face(Vector3 direction)
        {
            if (direction.sqrMagnitude < 0.01f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation,
                Quaternion.LookRotation(direction), 540f * Time.deltaTime);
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
                if (distance > 0.01f && distance < 1.6f) result += away / distance * (1.6f - distance);
            }
            return result;
        }
    }
}
