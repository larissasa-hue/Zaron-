using System.Collections.Generic;
using UnityEngine;

namespace Zaron
{
    [RequireComponent(typeof(CharacterController), typeof(PlayerStats))]
    public class PlayerController : MonoBehaviour
    {
        enum Action { None, Attack, Skill, Dodge }

        [Header("Movimento")]
        public float speed = 6f;
        public float turnSpeed = 900f;

        [Header("Ataque")]
        public float attackRange = 2.3f;
        public float attackArc = 140f;
        public float attackDuration = 0.42f;
        public float hitMoment = 0.16f;
        public float aimAssistRange = 4f;
        public float criticalChance = 0.12f;
        public float furyPerHit = 9f;

        [Header("Ciclone de Cinzas")]
        public float skillCost = 40f;
        public float skillRange = 3.4f;
        public float skillDuration = 0.75f;
        public int skillHits = 3;

        [Header("Esquiva")]
        public float dodgeSpeed = 14f;
        public float dodgeDuration = 0.28f;
        public float dodgeCooldown = 0.9f;

        CharacterController body;
        PlayerStats stats;
        Health health;
        GameInput input;
        IsoCamera view;
        Rig rig;
        GameObject skillRing;
        GameObject slashTrail;

        Action action;
        float actionTime;
        int hitsDone;
        bool overhead;
        float nextDodge;
        Vector3 dodgeDirection;
        EnemyAI pointerTarget;
        bool pointerWasHeld;

        public void Setup(GameInput gameInput, IsoCamera gameCamera, Rig visual)
        {
            input = gameInput;
            view = gameCamera;
            rig = visual;
            skillRing = Effects.Arc("Ciclone", transform, 0.7f, skillRange, 320f, 0f, new Color(0.8f, 0.20f, 0.04f, 0.35f));
            skillRing.transform.localPosition = Vector3.up * 1.1f;
            skillRing.SetActive(false);
            slashTrail = Effects.Arc("Rastro", transform, 0.8f, attackRange, 75f, -75f, new Color(0.6f, 0.5f, 0.38f, 0.35f));
            slashTrail.transform.localPosition = Vector3.up * 1.15f;
            slashTrail.SetActive(false);
        }

        void Awake()
        {
            body = GetComponent<CharacterController>();
            stats = GetComponent<PlayerStats>();
            health = GetComponent<Health>();
        }

        void Update()
        {
            if (input == null) return;
            if (health.IsDead)
            {
                rig.Play(Clip.Dead);
                rig.transform.localRotation = Quaternion.Slerp(rig.transform.localRotation, Quaternion.Euler(-86f, 0f, 0f), 5f * Time.deltaTime);
                rig.transform.localPosition = Vector3.up * 0.14f;
                return;
            }

            Vector3 direction = view.Flatten(input.Move);
            bool wantsAttack = input.AttackHeld;
            ReadPointer(ref direction, ref wantsAttack);

            if (input.PotionPressed) stats.DrinkPotion();
            if (input.DodgePressed && action != Action.Dodge && Time.time >= nextDodge) StartDodge(direction);
            else if (input.SkillPressed && (action == Action.None || action == Action.Attack) && stats.SpendFury(skillCost)) Begin(Action.Skill);
            else if (wantsAttack && action == Action.None) StartAttack();

            Vector3 velocity = Vector3.zero;
            actionTime += Time.deltaTime;
            switch (action)
            {
                case Action.None:
                    velocity = direction * speed;
                    Face(direction);
                    rig.Play(Clip.Move);
                    break;
                case Action.Attack:
                    velocity = direction * (speed * 0.2f);
                    UpdateAttack();
                    break;
                case Action.Skill:
                    velocity = direction * (speed * 0.8f);
                    UpdateSkill();
                    break;
                case Action.Dodge:
                    velocity = dodgeDirection * dodgeSpeed;
                    if (actionTime >= dodgeDuration) End();
                    break;
            }
            rig.Speed = velocity.magnitude;
            body.Move((velocity + Vector3.down * 8f) * Time.deltaTime);
        }

        /// <summary>Mouse: anda até o cursor ou persegue e ataca o inimigo apontado.</summary>
        void ReadPointer(ref Vector3 direction, ref bool wantsAttack)
        {
            bool pressedNow = input.PointerHeld && !pointerWasHeld;
            pointerWasHeld = input.PointerHeld;
            if (!input.PointerHeld)
            {
                pointerTarget = null;
                return;
            }

            Vector3 point;
            if (!view.GroundPoint(input.PointerPosition, out point)) return;
            if (pressedNow || pointerTarget == null || pointerTarget.IsDead) pointerTarget = Nearest(point, 1.3f);
            if (direction.sqrMagnitude > 0.01f) return; // o teclado tem prioridade

            if (pointerTarget != null)
            {
                Vector3 toTarget = FlatOffset(pointerTarget);
                if (toTarget.magnitude <= attackRange * 0.8f + pointerTarget.Radius) wantsAttack = true;
                else direction = toTarget.normalized;
                return;
            }
            Vector3 toPoint = point - transform.position;
            toPoint.y = 0f;
            if (toPoint.magnitude > 0.35f) direction = toPoint.normalized;
        }

        void Begin(Action next)
        {
            End();
            action = next;
            actionTime = 0f;
            hitsDone = 0;
            skillRing.SetActive(next == Action.Skill);
        }

        void End()
        {
            if (action == Action.Dodge) health.Invulnerable = false;
            action = Action.None;
            rig.transform.localRotation = Quaternion.identity;
            skillRing.SetActive(false);
            slashTrail.SetActive(false);
        }

        void StartDodge(Vector3 direction)
        {
            Begin(Action.Dodge);
            dodgeDirection = direction.sqrMagnitude > 0.01f ? direction.normalized : transform.forward;
            transform.rotation = Quaternion.LookRotation(dodgeDirection);
            rig.Play(Clip.Dodge);
            Effects.Dust(transform.position, 0.5f, 5);
            nextDodge = Time.time + dodgeCooldown;
            health.Invulnerable = true;
        }

        void StartAttack()
        {
            Begin(Action.Attack);
            overhead = !overhead; // alterna corte lateral e golpe de cima
            EnemyAI target = pointerTarget != null ? pointerTarget : Nearest(transform.position, aimAssistRange);
            if (target == null) return;
            Vector3 offset = FlatOffset(target);
            if (offset.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(offset);
        }

        void UpdateAttack()
        {
            if (hitsDone == 0 && actionTime >= hitMoment)
            {
                hitsDone = 1;
                int hits = HitEnemies(attackRange, attackArc, 1f);
                if (hits > 0) stats.AddFury(furyPerHit);
            }
            rig.Play(overhead ? Clip.Overhead : Clip.Slash, actionTime / attackDuration);
            slashTrail.SetActive(!overhead && actionTime > hitMoment && actionTime < hitMoment + 0.13f);
            if (actionTime >= attackDuration) End();
        }

        void UpdateSkill()
        {
            float step = skillDuration / skillHits;
            if (hitsDone < skillHits && actionTime >= step * (hitsDone + 0.5f))
            {
                hitsDone++;
                HitEnemies(skillRange, 360f, 0.8f);
            }
            rig.Play(Clip.Spin);
            rig.transform.localRotation = Quaternion.Euler(0f, actionTime * -1300f, 0f);
            skillRing.transform.localRotation = rig.transform.localRotation;
            if (actionTime >= skillDuration) End();
        }

        int HitEnemies(float range, float arc, float power)
        {
            int hits = 0;
            // Cópia da lista: um inimigo que morre sai de Alive durante o laço.
            foreach (EnemyAI enemy in new List<EnemyAI>(EnemyAI.Alive))
            {
                Vector3 offset = FlatOffset(enemy);
                if (offset.magnitude > range + enemy.Radius) continue;
                if (Vector3.Angle(transform.forward, offset) > arc * 0.5f) continue;

                bool critical = Random.value < criticalChance;
                float amount = stats.Damage * power * Random.Range(0.85f, 1.15f) * (critical ? 2f : 1f);
                enemy.TakeHit(Mathf.Max(1, Mathf.RoundToInt(amount)), critical, offset.normalized);
                hits++;
                if (critical) view.Shake(0.25f);
            }
            if (hits > 0) view.Shake(0.1f);
            return hits;
        }

        EnemyAI Nearest(Vector3 point, float maxDistance)
        {
            EnemyAI best = null;
            foreach (EnemyAI enemy in EnemyAI.Alive)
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

        void Face(Vector3 direction)
        {
            if (direction.sqrMagnitude < 0.01f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation,
                Quaternion.LookRotation(direction), turnSpeed * Time.deltaTime);
        }

        Vector3 FlatOffset(EnemyAI enemy)
        {
            Vector3 offset = enemy.transform.position - transform.position;
            offset.y = 0f;
            return offset;
        }

        public void Respawn(Vector3 position)
        {
            body.enabled = false; // o CharacterController ignora teleporte se estiver ligado
            transform.SetPositionAndRotation(position, Quaternion.identity);
            body.enabled = true;
            pointerTarget = null;
            rig.transform.localPosition = Vector3.zero;
            rig.Play(Clip.Move);
            End();
            stats.OnRespawn();
        }
    }
}
