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
        Transform weapon;
        Transform figure;
        GameObject skillRing;

        Action action;
        float actionTime;
        int hitsDone;
        float nextDodge;
        Vector3 dodgeDirection;
        EnemyAI pointerTarget;
        bool pointerWasHeld;

        public void Setup(GameInput gameInput, IsoCamera gameCamera, Transform visual, Transform weaponPivot)
        {
            input = gameInput;
            view = gameCamera;
            figure = visual;
            weapon = weaponPivot;
            skillRing = Shapes.CreateGlow(PrimitiveType.Cylinder, "Ciclone", transform, Vector3.up * 0.06f,
                new Vector3(skillRange * 2f, 0.01f, skillRange * 2f), new Color(1f, 0.42f, 0.1f, 0.28f));
            skillRing.SetActive(false);
        }

        void Awake()
        {
            body = GetComponent<CharacterController>();
            stats = GetComponent<PlayerStats>();
            health = GetComponent<Health>();
        }

        void Update()
        {
            if (input == null || health.IsDead) return;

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
            weapon.localRotation = Quaternion.Euler(20f, 25f, 0f);
            figure.localRotation = Quaternion.identity;
            skillRing.SetActive(false);
        }

        void StartDodge(Vector3 direction)
        {
            Begin(Action.Dodge);
            dodgeDirection = direction.sqrMagnitude > 0.01f ? direction.normalized : transform.forward;
            transform.rotation = Quaternion.LookRotation(dodgeDirection);
            figure.localRotation = Quaternion.Euler(25f, 0f, 0f);
            nextDodge = Time.time + dodgeCooldown;
            health.Invulnerable = true;
        }

        void StartAttack()
        {
            Begin(Action.Attack);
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
            weapon.localRotation = Quaternion.Euler(0f, Mathf.Lerp(95f, -110f, actionTime / (attackDuration * 0.7f)), 0f);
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
            weapon.localRotation = Quaternion.identity;
            figure.localRotation = Quaternion.Euler(0f, actionTime * -1300f, 0f);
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
            End();
            stats.OnRespawn();
        }
    }
}
