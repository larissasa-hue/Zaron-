using System.Collections.Generic;
using UnityEngine;

namespace Zaron
{
    [RequireComponent(typeof(CharacterController), typeof(PlayerStats))]
    public class PlayerController : MonoBehaviour
    {
        enum Action { None, Attack, Spin, Cast, Power, Ability, Dash, Breath, Dodge }

        [Header("Movimento")]
        public float speed = 6f;
        public float turnSpeed = 900f;

        [Header("Ataque")]
        public float attackArc = 140f;
        public float criticalChance = 0.12f;
        public float furyPerHit = 9f;

        [Header("Ciclone do Guerreiro")]
        public float spinRange = 3.4f;
        public float spinDuration = 0.75f;
        public int spinHits = 3;

        [Header("Magias")]
        public float castDuration = 0.5f;
        public float castMoment = 0.22f;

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
        HeroClass hero;
        GameObject spinRing;
        GameObject slashTrail;

        Action action;
        float actionTime;
        int hitsDone;
        bool overhead;
        float nextDodge;
        Vector3 dodgeDirection;
        EnemyAI pointerTarget;
        bool pointerWasHeld;
        float auraTimer;
        float stride;
        bool lowWarned;
        /// <summary>Ligado durante os efeitos que nascem de um golpe, para um não disparar o outro sem fim.</summary>
        bool echo;
        int strikes, combo;

        // Poderes que se abrem com o nível
        readonly float[] ready = new float[Ability.Count];
        int slot;
        Vector3 dashWay;
        float dashSpeed, dashTime;
        readonly HashSet<EnemyAI> trampled = new HashSet<EnemyAI>();
        float skinReady;
        /// <summary>Multiplica a duração e os cortes do Ciclone com o talento.</summary>
        float SpinTime { get { return spinDuration * (stats.Rank(TalentKind.SkillExtra) > 0 ? 1.6f : 1f); } }
        int SpinCuts { get { return spinHits + 2 * stats.Rank(TalentKind.SkillExtra); } }

        public void Setup(GameInput gameInput, IsoCamera gameCamera, Rig visual)
        {
            input = gameInput;
            view = gameCamera;
            rig = visual;
            hero = stats.Hero;
            stats.GearChanged += ShowGear;
            health.Damaged += OnHurt;
            spinRing = Effects.Arc("Ciclone", transform, 0.7f, spinRange, 320f, 0f, new Color(0.8f, 0.20f, 0.04f, 0.35f));
            spinRing.transform.localPosition = Vector3.up * 1.1f;
            spinRing.SetActive(false);
            slashTrail = Effects.Arc("Rastro", transform, 0.8f, 2.3f, 75f, -75f, new Color(0.6f, 0.5f, 0.38f, 0.35f));
            slashTrail.transform.localPosition = Vector3.up * 1.15f;
            slashTrail.SetActive(false);
        }

        /// <summary>Mostra a arma equipada. Com machado da forja, ele vai na mão e a arma vai nas costas.</summary>
        void ShowGear()
        {
            string gear = stats.Weapon != null ? Icons.ModelOf(stats.Weapon) : null;
            if (stats.AxeRank > 0) rig.SetWeapon("Machado" + stats.AxeRank);
            else if (gear != null) rig.SetWeapon(gear);
            if (stats.AxeRank > 0 && gear != null) rig.SetSpare(gear);
            if (stats.WingRank > 0) rig.SetWings("Asa" + stats.WingRank);
        }

        void Awake()
        {
            body = GetComponent<CharacterController>();
            stats = GetComponent<PlayerStats>();
            health = GetComponent<Health>();
        }

        void Update()
        {
            if (input == null || Time.timeScale == 0f) return;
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
            if (input.PowerElixirPressed) stats.DrinkPowerElixir();
            if (input.StoneElixirPressed) stats.DrinkStoneElixir();

            bool free = action == Action.None || action == Action.Attack;
            if (input.DodgePressed && action != Action.Dodge && Time.time >= nextDodge) StartDodge(direction);
            else if (input.SkillPressed && free && stats.SpendFury(stats.SkillCost))
            {
                Skills++;
                StartSkill();
            }
            else if (input.PowerPressed && free && stats.SpendFury(hero.PowerCost))
            {
                Powers++;
                Begin(Action.Power);
            }
            else if (input.AbilityPressed >= 0 && free) TryAbility(input.AbilityPressed);
            else if (wantsAttack && action == Action.None) StartAttack();

            float pace = speed * stats.SpeedFactor;
            Vector3 velocity = Vector3.zero;
            actionTime += Time.deltaTime * (action == Action.Dodge || action == Action.Dash ? 1f : stats.HasteFactor);
            switch (action)
            {
                case Action.None:
                    velocity = direction * pace;
                    Face(direction);
                    rig.Play(Clip.Move);
                    break;
                case Action.Attack:
                    velocity = direction * (pace * (hero.Ranged ? 0.35f : 0.2f));
                    UpdateAttack();
                    break;
                case Action.Spin:
                    velocity = direction * (pace * 0.8f);
                    UpdateSpin();
                    break;
                case Action.Cast:
                    rig.Play(Clip.CastUp, actionTime / castDuration);
                    if (hitsDone == 0 && actionTime >= castMoment) CastSkill();
                    if (actionTime >= castDuration) End();
                    break;
                case Action.Power:
                    rig.Play(Clip.Invoke, actionTime / castDuration);
                    if (hitsDone == 0 && actionTime >= castMoment) CastPower();
                    if (actionTime >= castDuration) End();
                    break;
                case Action.Ability:
                    rig.Play(hero.Ranged ? Clip.CastUp : Clip.Overhead, actionTime / castDuration);
                    if (hitsDone == 0 && actionTime >= castMoment) CastAbility();
                    if (actionTime >= castDuration) End();
                    break;
                case Action.Dash:
                    velocity = dashWay * dashSpeed;
                    Trample();
                    if (actionTime >= dashTime) EndDash();
                    break;
                case Action.Breath:
                    velocity = direction * (pace * 0.3f);
                    Breathe();
                    break;
                case Action.Dodge:
                    velocity = dodgeDirection * dodgeSpeed;
                    if (actionTime >= dodgeDuration) End();
                    break;
            }
            Aura();
            rig.Speed = velocity.magnitude;
            Steps(velocity.magnitude);
            body.Move((velocity + Vector3.down * 8f) * Time.deltaTime);
        }

        /// <summary>Som dos passos e aviso falado de vida baixa.</summary>
        void Steps(float pace)
        {
            stride += action == Action.Dodge ? 0f : pace * Time.deltaTime;
            if (stride > 2.1f)
            {
                stride = 0f;
                Sound.PlayAny("passo", 2, 0.35f);
            }
            bool low = health.Fraction < 0.3f;
            if (low && !lowWarned) Barks.Hero(stats, HeroMoment.Hurt, 1f);
            if (low || health.Fraction > 0.6f) lowWarned = low;
        }

        /// <summary>Lanterna dos Mortos: fantasmas em todas as direções.</summary>
        public void ReleaseGhosts(int count)
        {
            Sound.Play("fantasma");
            for (int i = 0; i < count; i++)
            {
                Vector3 way = Quaternion.Euler(0f, i * 360f / count, 0f) * transform.forward;
                Projectile.Launch(this, transform.position + way + Vector3.up * 1.1f, way, null, Element.Spirit, 8.5f, 1.5f, 1.3f, 260f, true);
            }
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
            if (pressedNow || pointerTarget == null || pointerTarget.IsDead) pointerTarget = EnemyAI.Nearest(point, 1.3f);
            if (direction.sqrMagnitude > 0.01f) return; // o teclado tem prioridade

            if (pointerTarget != null)
            {
                Vector3 toTarget = FlatOffset(pointerTarget);
                if (toTarget.magnitude <= hero.AttackRange * 0.8f + pointerTarget.Radius) wantsAttack = true;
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
            spinRing.SetActive(next == Action.Spin);
        }

        void End()
        {
            if (action == Action.Dodge || action == Action.Dash) health.Invulnerable = false;
            action = Action.None;
            rig.transform.localRotation = Quaternion.identity;
            spinRing.SetActive(false);
            slashTrail.SetActive(false);
        }

        /// <summary>Quantas vezes usou cada coisa. Odra zera e confere nas aulas.</summary>
        public int Skills, Powers, Dodges;

        void StartDodge(Vector3 direction)
        {
            Dodges++;
            Begin(Action.Dodge);
            dodgeDirection = direction.sqrMagnitude > 0.01f ? direction.normalized : transform.forward;
            transform.rotation = Quaternion.LookRotation(dodgeDirection);
            rig.Play(Clip.Dodge);
            Effects.Dust(transform.position, 0.5f, 5);
            Sound.Play(stats.WingRank > 0 ? "bater_asas" : "esquiva", 0.7f);
            nextDodge = Time.time + dodgeCooldown * (1f - 0.18f * stats.WingRank);
            health.Invulnerable = true;
            if (stats.Has(LegendPower.DeadWind)) ReleaseGhosts(2);
        }

        void StartAttack()
        {
            Begin(Action.Attack);
            overhead = !overhead; // alterna corte lateral e golpe de cima
            if (!hero.Ranged) Sound.PlayAny("golpe", 3, 0.7f);
            if (Random.value < 0.25f) Sound.Play(stats.Female || hero.Id == HeroId.Priestess ? "esforco_f" : "esforco_m", 0.35f);
            FaceTarget(hero.Ranged ? hero.AttackRange + 1f : 4f);
        }

        EnemyAI FaceTarget(float range)
        {
            EnemyAI target = pointerTarget != null && !pointerTarget.IsDead ? pointerTarget : EnemyAI.Nearest(transform.position, range);
            if (target == null) return null;
            Vector3 offset = FlatOffset(target);
            if (offset.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(offset);
            return target;
        }

        void UpdateAttack()
        {
            if (hitsDone == 0 && actionTime >= hero.HitMoment)
            {
                hitsDone = 1;
                if (hero.Ranged) Shoot();
                else
                {
                    if (Swing(hero.AttackRange, attackArc, 1f) > 0) stats.AddFury(furyPerHit * stats.EnergyFactor);
                    if (stats.Rank(TalentKind.AttackExtra) > 0 && ++combo % 3 == 0) Wave();
                }
            }
            if (hero.Ranged) rig.Play(Clip.Cast, actionTime / hero.AttackDuration);
            else
            {
                rig.Play(overhead ? Clip.Overhead : Clip.Slash, actionTime / hero.AttackDuration);
                slashTrail.SetActive(!overhead && actionTime > hero.HitMoment && actionTime < hero.HitMoment + 0.13f);
            }
            if (actionTime >= hero.AttackDuration) End();
        }

        /// <summary>Terceiro Corte: onda que corre à frente do guerreiro.</summary>
        void Wave()
        {
            Vector3 center = transform.position + transform.forward * 3.2f;
            Effects.Dust(center, 2.2f, 14);
            Effects.Burst(center + Vector3.up * 0.4f, Element.Fire, 1.8f);
            Sound.Play("impacto", 0.5f);
            view.Shake(0.2f);
            Blast(center, 2.6f, 0.9f, Element.Steel);
        }

        void Shoot()
        {
            EnemyAI target = FaceTarget(hero.AttackRange + 1f);
            Vector3 from = transform.position + transform.forward * 0.9f + Vector3.up * 1.25f;
            Sound.Play(hero.Id == HeroId.Mage ? "raio" : hero.Id == HeroId.Priestess ? "luz" : "fantasma", 0.4f);
            switch (hero.Id)
            {
                case HeroId.Mage:
                    Projectile.Launch(this, from, transform.forward, target, Element.Lightning, 21f, 1f, 0f, 120f, false);
                    break;
                case HeroId.Priestess:
                    Projectile.Launch(this, from, transform.forward, target, Element.Holy, 17f, 0.9f, stats.Rank(TalentKind.AttackExtra) > 0 ? 3f : 1.7f, 120f, false);
                    break;
                default:
                    if (stats.Rank(TalentKind.AttackExtra) > 0)
                    {
                        for (int side = -1; side <= 1; side += 2) Projectile.Launch(this, from, Quaternion.Euler(0f, side * 16f, 0f) * transform.forward, target, Element.Spirit, 12f, 0.8f, 0f, 420f, false);
                    }
                    else Projectile.Launch(this, from, transform.forward, target, Element.Spirit, 12f, 1.15f, 0f, 420f, false);
                    break;
            }
        }

        void StartSkill()
        {
            Begin(hero.Id == HeroId.Warrior ? Action.Spin : Action.Cast);
            Sound.Play(hero.Id == HeroId.Warrior ? "golpe3" : hero.Id == HeroId.Mage ? "fogo" : hero.Id == HeroId.Priestess ? "luz" : "fantasma", 0.8f);
            Barks.Hero(stats, HeroMoment.Skill, 0.3f);
            if (hero.Ranged) FaceTarget(12f);
        }

        void UpdateSpin()
        {
            float step = SpinTime / SpinCuts;
            if (hitsDone < SpinCuts && actionTime >= step * (hitsDone + 0.5f))
            {
                hitsDone++;
                Swing(spinRange, 360f, 0.8f * stats.SkillFactor);
                Sound.PlayAny("golpe", 3, 0.5f);
            }
            rig.Play(Clip.Spin);
            rig.transform.localRotation = Quaternion.Euler(0f, actionTime * -1300f, 0f);
            spinRing.transform.localRotation = rig.transform.localRotation;
            if (actionTime >= SpinTime) End();
        }

        void CastSkill()
        {
            hitsDone = 1;
            float force = stats.SkillFactor;
            bool twice = stats.Rank(TalentKind.SkillExtra) > 0;
            switch (hero.Id)
            {
                case HeroId.Mage:
                    Vector3 sky = AimPoint();
                    FallingSpell.Cast(this, sky, Element.Fire, 3.3f, 2.5f * force, 0.55f);
                    if (twice) FallingSpell.Cast(this, sky + new Vector3(Random.Range(-1.2f, 1.2f), 0f, Random.Range(-1.2f, 1.2f)), Element.Fire, 3.3f, 2f * force, 1f);
                    break;
                case HeroId.Priestess:
                    Vector3 spot = AimPoint();
                    FallingSpell.Cast(this, spot, Element.Holy, 3.1f, 2.1f * force, 0.35f);
                    if (twice) FallingSpell.Cast(this, spot, Element.Holy, 3.1f, 1.7f * force, 0.8f);
                    break;
                case HeroId.Shaman:
                    int half = twice ? 4 : 2;
                    for (int i = -half; i <= half; i++)
                    {
                        Vector3 way = Quaternion.Euler(0f, i * 38f, 0f) * transform.forward;
                        Projectile.Launch(this, transform.position + way + Vector3.up * 1.1f, way, null, Element.Spirit, 8.5f, 1.15f * force, 1.3f, 260f, true);
                    }
                    break;
            }
        }

        void CastPower()
        {
            hitsDone = 1;
            Sound.Play(hero.Id == HeroId.Mage ? "gelo" : hero.Id == HeroId.Priestess ? "luz" : hero.Id == HeroId.Shaman ? "fantasma" : "impacto", 0.9f);
            Barks.Hero(stats, HeroMoment.Power, 0.6f);
            Vector3 center = transform.position + Vector3.up * 0.8f;
            switch (hero.Id)
            {
                case HeroId.Mage:
                    Effects.Burst(center, Element.Ice, 4.6f);
                    Blast(transform.position, 4.6f, stats.Rank(TalentKind.PowerExtra) > 0 ? 2.7f : 0.9f, Element.Ice);
                    foreach (EnemyAI enemy in EnemyAI.Snapshot())
                    {
                        if (FlatOffset(enemy).magnitude <= 4.6f + enemy.Radius) enemy.Chill(2.6f);
                    }
                    break;
                case HeroId.Priestess:
                    Effects.Pillar(transform.position, Element.Holy, 1.3f);
                    stats.StartBlessing();
                    stats.Heal(0.35f);
                    if (stats.Rank(TalentKind.PowerExtra) > 0)
                    {
                        Effects.Burst(center, Element.Holy, 4.5f);
                        Blast(transform.position, 4.5f, 2f, Element.Holy);
                    }
                    break;
                case HeroId.Shaman:
                    Effects.Burst(center, Element.Spirit, 2.6f);
                    stats.StartRite();
                    if (stats.Rank(TalentKind.PowerExtra) > 0) ReleaseGhosts(8);
                    break;
                default:
                    Effects.Dust(transform.position, 4.5f, 22);
                    Effects.Burst(center, Element.Fire, 1.6f);
                    view.Shake(0.5f);
                    stats.StartShout();
                    if (stats.Rank(TalentKind.PowerExtra) > 0) stats.StartWar();
                    stats.Heal(0.12f);
                    foreach (EnemyAI enemy in EnemyAI.Snapshot())
                    {
                        if (FlatOffset(enemy).magnitude <= 5f + enemy.Radius) enemy.Stun(1.4f);
                    }
                    break;
            }
        }

        // ---------- poderes que se abrem com o nível ----------

        public bool IsOpen(int index) { return stats.Level >= Ability.Levels[index]; }

        /// <summary>Quanto falta para o poder voltar, de 1 (acabou de usar) a 0 (pronto).</summary>
        public float Waiting(int index) { return Mathf.Clamp01((ready[index] - Time.time) / Ability.Of(hero.Id, index).Cooldown); }

        void TryAbility(int index)
        {
            if (!IsOpen(index))
            {
                stats.Warn(Ability.Of(hero.Id, index).Name + " se abre no nível " + Ability.Levels[index] + ".");
                return;
            }
            if (Time.time < ready[index]) return;
            Ability ability = Ability.Of(hero.Id, index);
            if (!stats.SpendFury(ability.Cost))
            {
                stats.Warn("Falta " + hero.Resource + ".");
                return;
            }
            slot = index;
            ready[index] = Time.time + ability.Cooldown * (stats.Has(LegendPower.NightCrown) ? 0.65f : 1f) * (1f - 0.01f * stats.Boon(PetGift.Foxfire));
            Barks.Hero(stats, HeroMoment.Skill, 0.35f);
            switch (ability.Kind)
            {
                case AbilityKind.Charge: StartDash(18f, 0.42f); break;
                case AbilityKind.WolfLeap: StartDash(20f, 0.36f); break;
                case AbilityKind.VoidStep: Blink(); break;
                case AbilityKind.DragonBreath:
                    Begin(Action.Breath);
                    FaceAim();
                    Sound.Play("dragao_ataque", 0.6f);
                    break;
                default:
                    Begin(Action.Ability);
                    FaceAim();
                    break;
            }
        }

        /// <summary>Vira para o cursor. No toque e sem cursor, vira para o inimigo mais perto.</summary>
        void FaceAim()
        {
            Vector3 way = AimPoint() - transform.position;
            way.y = 0f;
            if (way.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(way);
        }

        void CastAbility()
        {
            hitsDone = 1;
            Ability ability = Ability.Of(hero.Id, slot);
            float force = stats.SkillFactor;
            switch (ability.Kind)
            {
                case AbilityKind.Quake:
                    for (int i = 0; i < 4; i++) FallingSpell.Cast(this, transform.position + transform.forward * (2f + i * 2.4f), Element.Steel, 1.7f + 0.25f * i, 1.7f * force, 0.10f + 0.16f * i);
                    break;
                case AbilityKind.IceLance: Pierce(Element.Ice, 12f, 1.3f, 2.2f * force); break;
                case AbilityKind.SunSpear: Pierce(Element.Holy, 13f, 1.2f, 2.3f * force); break;
                case AbilityKind.StarRain:
                    Vector3 center = AimPoint();
                    for (int i = 0; i < 10; i++)
                    {
                        Vector3 spread = Quaternion.Euler(0f, i * 137f, 0f) * Vector3.forward * (i == 0 ? 0f : 1.2f + 0.36f * i);
                        FallingSpell.Cast(this, center + spread, Element.Holy, 1.9f, 1.25f * force, 0.35f + 0.17f * i);
                    }
                    break;
                case AbilityKind.HolyGround:
                case AbilityKind.Totem:
                    Sound.Play(ability.Kind == AbilityKind.Totem ? "impacto" : "luz", 0.8f);
                    PowerZone.Open(this, stats, ability.Kind, transform.position + transform.forward * (ability.Kind == AbilityKind.Totem ? 1.8f : 0f), force);
                    break;
                case AbilityKind.Vortex:
                case AbilityKind.DeadGate:
                    Sound.Play(ability.Kind == AbilityKind.Vortex ? "raio" : "ritual", 0.9f);
                    PowerZone.Open(this, stats, ability.Kind, AimPoint(), force);
                    break;
                default:
                    if (ability.Kind == AbilityKind.DawnShield) stats.StartDawn();
                    Sound.Play(hero.Id == HeroId.Mage ? "raio" : hero.Id == HeroId.Priestess ? "luz" : hero.Id == HeroId.Shaman ? "fantasma" : "golpe3", 0.8f);
                    PowerZone.Open(this, stats, ability.Kind, transform.position, force);
                    break;
            }
        }

        /// <summary>Raio que atravessa todos em linha reta.</summary>
        void Pierce(Element element, float length, float width, float power)
        {
            Sound.Play(element == Element.Ice ? "gelo" : "luz", 0.8f);
            for (float at = 0.8f; at < length; at += 0.45f) Effects.Trail(transform.position + transform.forward * at + Vector3.up * 1.1f, element, 1.5f - 0.6f * at / length);
            Effects.Burst(transform.position + transform.forward * length + Vector3.up, element, 1.6f);
            foreach (EnemyAI enemy in EnemyAI.Snapshot())
            {
                Vector3 offset = FlatOffset(enemy);
                float along = Vector3.Dot(offset, transform.forward);
                if (along < 0f || along > length + enemy.Radius) continue;
                if ((offset - transform.forward * along).magnitude > width + enemy.Radius) continue;
                Strike(enemy, power, element, transform.forward);
                if (element == Element.Ice) enemy.Chill(2.8f);
            }
            view.Shake(0.25f);
        }

        void StartDash(float rate, float time)
        {
            Begin(Action.Dash);
            FaceAim();
            dashWay = transform.forward;
            dashSpeed = rate;
            dashTime = time;
            trampled.Clear();
            health.Invulnerable = true;
            Sound.Play(hero.Id == HeroId.Shaman ? "fantasma" : "golpe3", 0.8f);
            Effects.Dust(transform.position, 1f, 10);
        }

        void Trample()
        {
            rig.Play(hero.Id == HeroId.Warrior ? Clip.Dodge : Clip.Slash, actionTime / dashTime);
            Element element = hero.Id == HeroId.Warrior ? Element.Fire : Element.Spirit;
            Effects.Trail(transform.position + Vector3.up * 0.8f, element, 1.3f);
            foreach (EnemyAI enemy in EnemyAI.Snapshot())
            {
                Vector3 offset = FlatOffset(enemy);
                if (trampled.Contains(enemy) || offset.magnitude > 1.7f + enemy.Radius) continue;
                trampled.Add(enemy);
                Strike(enemy, 1.7f * stats.SkillFactor, hero.Id == HeroId.Warrior ? Element.Steel : Element.Spirit, offset.normalized);
                enemy.Stun(0.9f);
                if (hero.Id == HeroId.Shaman) stats.Heal(0.04f);
            }
        }

        void EndDash()
        {
            End();
            if (hero.Id != HeroId.Warrior) return;
            Effects.Dust(transform.position, 2.6f, 16);
            Sound.Play("impacto", 0.7f);
            view.Shake(0.35f);
            Blast(transform.position + transform.forward, 2.6f, 1.2f * stats.SkillFactor, Element.Steel);
        }

        /// <summary>Passo do Vazio. Usa a colisão normal: não atravessa paredes.</summary>
        void Blink()
        {
            Vector3 point;
            Vector3 way = transform.forward * 7f;
            if (!input.UsingTouch && view.GroundPoint(input.PointerPosition, out point)) way = point - transform.position;
            else if (input.Move.sqrMagnitude > 0.01f) way = view.Flatten(input.Move).normalized * 7f;
            way.y = 0f;
            way = Vector3.ClampMagnitude(way, 9f);
            VoidBurst();
            for (int i = 0; i < 12; i++) body.Move(way / 12f);
            if (way.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(way);
            VoidBurst();
            Sound.Play("portal", 0.7f);
            End();
        }

        void VoidBurst()
        {
            Effects.Burst(transform.position + Vector3.up * 0.8f, Element.Lightning, 2.8f);
            Blast(transform.position, 2.9f, 1.3f * stats.SkillFactor, Element.Lightning);
        }

        void Breathe()
        {
            const float length = 6.5f, time = 1.9f;
            rig.Play(Clip.Invoke, 0.55f);
            Vector3 mouth = transform.position + Vector3.up * 1.4f;
            for (int i = 0; i < 3; i++)
            {
                Vector3 way = Quaternion.Euler(0f, Random.Range(-28f, 28f), 0f) * transform.forward;
                float reach = Random.Range(0.8f, length);
                Effects.Trail(mouth + way * reach + Vector3.down * (0.8f * reach / length), Element.Fire, 0.5f + 1.3f * reach / length);
            }
            if (actionTime >= 0.24f * (hitsDone + 1))
            {
                hitsDone++;
                FaceAim();
                Swing(length, 62f, 0.62f * stats.SkillFactor, Element.Fire);
                Sound.Play("fogo", 0.4f);
            }
            if (actionTime >= time) End();
        }

        /// <summary>Onde a magia em área cai: no cursor, se houver inimigo perto dele; senão, no alvo mais próximo.</summary>
        Vector3 AimPoint()
        {
            Vector3 point;
            if (!input.UsingTouch && view.GroundPoint(input.PointerPosition, out point))
            {
                Vector3 reach = point - transform.position;
                reach.y = 0f;
                if (reach.magnitude <= 13f && EnemyAI.Nearest(point, 3f) != null) return point;
            }
            EnemyAI target = EnemyAI.Nearest(transform.position, 12f);
            return target != null ? target.transform.position : transform.position + transform.forward * 5f;
        }

        /// <summary>Golpe de espada em arco. Devolve quantos inimigos acertou.</summary>
        int Swing(float range, float arc, float power, Element element = Element.Steel)
        {
            int hits = 0;
            foreach (EnemyAI enemy in EnemyAI.Snapshot())
            {
                Vector3 offset = FlatOffset(enemy);
                if (offset.magnitude > range + enemy.Radius) continue;
                if (Vector3.Angle(transform.forward, offset) > arc * 0.5f) continue;
                Strike(enemy, power, element, offset.normalized);
                hits++;
            }
            if (hits > 0) view.Shake(0.1f);
            return hits;
        }

        /// <summary>Dano em todos dentro do círculo.</summary>
        public void Blast(Vector3 center, float radius, float power, Element element)
        {
            foreach (EnemyAI enemy in EnemyAI.Snapshot())
            {
                Vector3 offset = enemy.transform.position - center;
                offset.y = 0f;
                if (offset.magnitude <= radius + enemy.Radius) Strike(enemy, power, element, offset.normalized);
            }
        }

        public void Strike(EnemyAI enemy, float power, Element element, Vector3 direction)
        {
            bool critical = Random.value < criticalChance + stats.CriticalBonus;
            float amount = stats.Damage * power * Random.Range(0.85f, 1.15f) * (critical ? stats.CriticalPower : 1f);
            if (enemy.Elite != EliteTrait.None || enemy.Kind.SlamRadius > 0f) amount *= 1f + 0.01f * stats.Bonus(AffixKind.Hunter);
            enemy.TakeHit(Mathf.Max(1, Mathf.RoundToInt(amount)), critical, direction, element);
            if (critical) view.Shake(0.25f);
            if (hero.Id == HeroId.Priestess) stats.Heal(0.012f);
            if (critical) HitStop.Play(0.045f, 0.05f);
            if (!enemy.IsDead && !enemy.Kind.Boss && enemy.Health.Fraction < 0.15f && stats.Has(LegendPower.SandThirst)) enemy.TakeHit(enemy.Health.Current * 3, true, direction, element);
            if (echo) return;
            echo = true;
            if (critical && stats.Has(LegendPower.DragonBite))
            {
                Vector3 place = enemy.transform.position;
                Effects.Burst(place + Vector3.up * 0.6f, Element.Fire, 2f);
                Sound.PlayAt("fogo", place, 0.6f);
                Blast(place, 2.2f, 0.6f, Element.Fire);
            }
            if (stats.Has(LegendPower.BellToll) && ++strikes % 8 == 0)
            {
                Sound.Play("sino", 0.4f);
                Effects.Burst(transform.position + Vector3.up * 0.6f, Element.Holy, 4.8f);
                Blast(transform.position, 4.8f, 1.6f, Element.Holy);
            }
            echo = false;
        }

        /// <summary>Mordida ou sopro da fera. Usa o dano do herói, mas não dispara os poderes lendários dele.</summary>
        public void PetStrike(EnemyAI enemy, float power, Element element, Vector3 direction)
        {
            bool critical = Random.value < 0.10f;
            enemy.TakeHit(Mathf.Max(1, Mathf.RoundToInt(stats.Damage * power * Random.Range(0.85f, 1.15f) * (critical ? 2f : 1f))), critical, direction, element);
            if (enemy.IsDead && Pet.Active != null) stats.PetKill(Pet.Active.Kind);
        }

        /// <summary>Pele do Deus Forjado responde ao golpe, no máximo a cada 2 segundos.</summary>
        void OnHurt(int amount)
        {
            if (health.IsDead || echo || Time.time < skinReady || !stats.Has(LegendPower.ForgedSkin)) return;
            skinReady = Time.time + 2f;
            echo = true;
            Effects.Burst(transform.position + Vector3.up * 0.6f, Element.Fire, 3.6f);
            Sound.Play("explosao", 0.5f);
            Blast(transform.position, 3.8f, 1.3f, Element.Fire);
            echo = false;
        }

        /// <summary>Espinhos: devolve parte do dano a quem bateu.</summary>
        public void Reflect(EnemyAI enemy)
        {
            int thorns = stats.Bonus(AffixKind.Thorns);
            if (thorns <= 0 || enemy.IsDead) return;
            enemy.TakeHit(Mathf.Max(1, Mathf.RoundToInt(stats.Damage * thorns * 0.01f)), false, -enemy.transform.forward, Element.Steel);
        }

        /// <summary>Em quantos inimigos o raio salta.</summary>
        public int ChainJumps { get { return stats.Rank(TalentKind.AttackExtra) > 0 ? 4 : 2; } }

        /// <summary>Coração de Ysmera: às vezes, uma morte congela quem está perto.</summary>
        public void OnKill(EnemyAI fallen)
        {
            stats.OnKill();
            if (stats.Has(LegendPower.SoulReap))
            {
                stats.Heal(0.04f);
                stats.AddFury(6f);
            }
            if (!stats.Has(LegendPower.ColdHeart) || Random.value > 0.25f) return;
            Vector3 place = fallen.transform.position;
            Effects.Burst(place + Vector3.up * 0.6f, Element.Ice, 4f);
            Sound.PlayAt("gelo", place, 0.7f);
            foreach (EnemyAI enemy in EnemyAI.Snapshot()) if ((enemy.transform.position - place).magnitude < 4.5f) enemy.Chill(2.5f);
        }

        public void ShakeView(float amount)
        {
            view.Shake(amount);
        }

        /// <summary>Brilho em volta do herói enquanto um efeito está ativo.</summary>
        void Aura()
        {
            auraTimer += Time.deltaTime * 14f;
            if (auraTimer < 1f) return;
            auraTimer = 0f;
            Vector3 place = transform.position + new Vector3(Random.Range(-0.5f, 0.5f), Random.Range(0.1f, 1.4f), Random.Range(-0.5f, 0.5f));
            if (stats.RiteActive) Effects.Trail(place, Element.Spirit, 0.35f);
            if (stats.PowerElixirActive) Effects.Trail(place, Element.Fire, 0.2f);
            if (stats.StoneElixirActive) Effects.Trail(place, Element.Ice, 0.2f);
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

        /// <summary>Teletransporte entre lugares.</summary>
        public void Teleport(Vector3 position, float yaw)
        {
            body.enabled = false; // o CharacterController ignora teleporte se estiver ligado
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            body.enabled = true;
            pointerTarget = null;
            End();
        }

        public void Respawn(Vector3 position)
        {
            Teleport(position, 45f);
            rig.transform.localPosition = Vector3.zero;
            rig.Play(Clip.Move);
            stats.OnRespawn();
        }
    }
}
