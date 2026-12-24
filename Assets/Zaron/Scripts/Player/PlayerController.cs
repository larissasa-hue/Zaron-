using System.Collections.Generic;
using UnityEngine;

namespace Zaron
{
    [RequireComponent(typeof(CharacterController), typeof(Health))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Movimento")]
        public float speed = 5.5f;
        public float turnSpeed = 720f;

        [Header("Ataque")]
        public int damage = 25;
        public float attackRange = 2.4f;
        public float attackArc = 130f;
        public float attackDuration = 0.45f;
        public float hitMoment = 0.18f;
        [Tooltip("Vira sozinho para o inimigo mais próximo dentro desta distância.")]
        public float aimAssistRange = 4f;

        [Header("Esquiva")]
        public float dodgeSpeed = 13f;
        public float dodgeDuration = 0.28f;
        public float dodgeCooldown = 0.9f;

        CharacterController body;
        Health health;
        GameInput input;
        ThirdPersonCamera view;
        Transform weapon;

        float attackTime = -1f; // negativo = não está atacando
        bool hitDone;
        float dodgeTime = -1f;
        float nextDodge;
        Vector3 dodgeDirection;
        float fallSpeed;

        public void Setup(GameInput gameInput, ThirdPersonCamera gameCamera, Transform weaponPivot)
        {
            input = gameInput;
            view = gameCamera;
            weapon = weaponPivot;
        }

        void Awake()
        {
            body = GetComponent<CharacterController>();
            health = GetComponent<Health>();
        }

        void Update()
        {
            if (input == null || health.IsDead) return;

            Vector3 direction = Quaternion.Euler(0f, view.Yaw, 0f) * new Vector3(input.Move.x, 0f, input.Move.y);

            if (input.DodgePressed && dodgeTime < 0f && Time.time >= nextDodge) StartDodge(direction);
            if (input.AttackHeld && attackTime < 0f && dodgeTime < 0f) StartAttack();

            Vector3 velocity;
            if (dodgeTime >= 0f)
            {
                velocity = dodgeDirection * dodgeSpeed;
                dodgeTime += Time.deltaTime;
                if (dodgeTime >= dodgeDuration)
                {
                    dodgeTime = -1f;
                    health.Invulnerable = false;
                }
            }
            else if (attackTime >= 0f)
            {
                velocity = direction * (speed * 0.25f);
                UpdateAttack();
            }
            else
            {
                velocity = direction * speed;
                if (direction.sqrMagnitude > 0.01f)
                {
                    transform.rotation = Quaternion.RotateTowards(transform.rotation,
                        Quaternion.LookRotation(direction), turnSpeed * Time.deltaTime);
                }
            }

            fallSpeed = body.isGrounded ? -2f : fallSpeed - 20f * Time.deltaTime;
            velocity.y = fallSpeed;
            body.Move(velocity * Time.deltaTime);
        }

        void StartDodge(Vector3 direction)
        {
            CancelAttack();
            dodgeDirection = direction.sqrMagnitude > 0.01f ? direction.normalized : transform.forward;
            transform.rotation = Quaternion.LookRotation(dodgeDirection);
            dodgeTime = 0f;
            nextDodge = Time.time + dodgeCooldown;
            health.Invulnerable = true;
        }

        void StartAttack()
        {
            attackTime = 0f;
            hitDone = false;

            EnemyAI target = null;
            float best = aimAssistRange;
            foreach (EnemyAI enemy in EnemyAI.Alive)
            {
                float distance = FlatOffset(enemy).magnitude;
                if (distance < best)
                {
                    best = distance;
                    target = enemy;
                }
            }
            if (target != null && best > 0.01f)
            {
                transform.rotation = Quaternion.LookRotation(FlatOffset(target));
            }
        }

        void UpdateAttack()
        {
            attackTime += Time.deltaTime;
            if (!hitDone && attackTime >= hitMoment)
            {
                hitDone = true;
                HitEnemies();
            }
            weapon.localRotation = Quaternion.Euler(0f, Mathf.Lerp(80f, -100f, attackTime / attackDuration), 0f);
            if (attackTime >= attackDuration) CancelAttack();
        }

        void CancelAttack()
        {
            attackTime = -1f;
            weapon.localRotation = Quaternion.identity;
        }

        void HitEnemies()
        {
            // Cópia da lista: um inimigo que morre sai de Alive durante o laço.
            foreach (EnemyAI enemy in new List<EnemyAI>(EnemyAI.Alive))
            {
                Vector3 offset = FlatOffset(enemy);
                if (offset.magnitude > attackRange) continue;
                if (Vector3.Angle(transform.forward, offset) > attackArc * 0.5f) continue;
                enemy.TakeHit(damage, offset.normalized);
            }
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
            dodgeTime = -1f;
            fallSpeed = 0f;
            CancelAttack();
            health.Refill();
        }
    }
}
