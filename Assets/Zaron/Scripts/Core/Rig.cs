// Os estáticos deste arquivo se refazem sozinhos ao iniciar o jogo.
#pragma warning disable UAL0010, UAL0013
using UnityEngine;

namespace Zaron
{
    public enum RigStyle { Hero, Hollow, Brute, Caster, Dragon }
    public enum Clip { Move, Slash, Overhead, Spin, Dodge, Windup, Strike, Stagger, Dead, Cast, CastUp, Invoke }

    /// <summary>
    /// Anima o esqueleto por código. Cada quadro monta uma pose alvo e os ossos vão até ela.
    /// Em repouso os braços ficam abertos 35 graus e todos os ossos seguem os eixos do mundo:
    /// X negativo leva braço ou perna para a frente, X positivo leva para trás.
    /// </summary>
    public class Rig : MonoBehaviour
    {
        const int Hips = 0, Spine = 1, Chest = 2, Neck = 3, Head = 4;
        const int ArmL = 5, ForearmL = 6, HandL = 7, ArmR = 8, ForearmR = 9, HandR = 10;
        const int ThighL = 11, ShinL = 12, FootL = 13, ThighR = 14, ShinR = 15, FootR = 16;
        const int Cape1 = 17, Cape2 = 18, Cape3 = 19;

        static readonly int FlashId = Shader.PropertyToID("_Flash");

        /// <summary>Velocidade no chão, em metros por segundo.</summary>
        public float Speed { get; set; }
        /// <summary>0 congela a animação, 1 é o normal.</summary>
        public float Pace { get; set; }

        Transform[] bones;
        Renderer skin;
        RigStyle style;
        Vector3[] pose;
        Vector3 hipsRest;
        MaterialPropertyBlock block;
        Clip clip;
        float progress;
        float stride;
        float seed;
        float hipsDrop;
        float runBlend;
        Color flash;
        float flashTime;
        bool flashHeld;

        static readonly int ColorId = Shader.PropertyToID("_Color");
        Color tint = Color.white;
        GameObject weapon, spare;
        Transform wingR, wingL;

        /// <summary>Escurece ou colore o corpo inteiro, para variações do mesmo modelo.</summary>
        public void Tint(Color color) { tint = color; }

        public void SetWeapon(string model)
        {
            if (weapon != null) Destroy(weapon);
            weapon = Models.Create(model, bones[HandR], Vector3.zero);
        }

        /// <summary>Segunda arma, presa nas costas: punho no ombro direito e ponta para baixo.</summary>
        public void SetSpare(string model)
        {
            if (spare != null) Destroy(spare);
            spare = Models.Create(model, bones[Chest], new Vector3(0.20f, 0.30f, -0.20f), 0f, 0.9f);
            spare.transform.localRotation = Quaternion.Euler(0f, 0f, -32f) * Quaternion.Euler(84f, 0f, 0f) * Quaternion.Euler(0f, 0f, 90f);
        }

        public void SetWings(string model)
        {
            if (wingR != null)
            {
                Destroy(wingR.gameObject);
                Destroy(wingL.gameObject);
            }
            bool dragon = style == RigStyle.Dragon;
            float size = dragon ? 1.3f : 0.82f;
            Vector3 root = dragon ? new Vector3(0.18f, 0.20f, -0.12f) : new Vector3(0.07f, 0.17f, -0.15f);
            wingR = Models.Create(model, bones[Chest], root, 0f, size).transform;
            wingL = Models.Create(model, bones[Chest], new Vector3(-root.x, root.y, root.z), 0f, size).transform;
            wingL.localScale = new Vector3(-size, size, size);
        }

        void Flap()
        {
            if (wingR == null) return;
            float open = clip == Clip.Dodge || clip == Clip.Spin || clip == Clip.CastUp || clip == Clip.Invoke ? 1f : runBlend * 0.6f;
            if (style == RigStyle.Dragon && (clip == Clip.Windup || clip == Clip.Strike)) open = 1f;
            float fold = Mathf.Lerp(style == RigStyle.Dragon ? 58f : 48f, 4f, open);
            float beat = Mathf.Sin((Time.time + seed) * Mathf.Lerp(1.6f, 7f, runBlend)) * Mathf.Lerp(3f, 13f, open);
            wingR.localRotation = Quaternion.Euler(0f, fold, beat);
            wingL.localRotation = Quaternion.Euler(0f, -fold, -beat);
        }

        public void Setup(Transform[] skeleton, Renderer renderer, RigStyle rigStyle)
        {
            bones = skeleton;
            skin = renderer;
            style = rigStyle;
            pose = new Vector3[bones.Length];
            hipsRest = bones[Hips].localPosition;
            block = new MaterialPropertyBlock();
            seed = Random.Range(0f, 10f);
            Pace = 1f;
            BuildPose();
            Apply(1f);
        }

        /// <summary>Escolhe a animação. t vai de 0 a 1 ao longo do golpe.</summary>
        public void Play(Clip next, float t = 0f)
        {
            clip = next;
            progress = Mathf.Clamp01(t);
        }

        /// <summary>Clarão nos contornos. Com hold, fica aceso até o próximo.</summary>
        public void Flash(Color color, bool hold)
        {
            flash = color;
            flashTime = 0.14f;
            flashHeld = hold;
        }

        void LateUpdate()
        {
            if (bones == null) return;
            float step = Time.deltaTime * Pace;
            runBlend = Mathf.MoveTowards(runBlend, clip == Clip.Move ? Mathf.Clamp01(Speed / 3f) : 0f, step * 7f);
            stride += step * Speed * (style == RigStyle.Brute ? 2.0f : 2.35f) / transform.lossyScale.y;

            BuildPose();
            bool fast = clip == Clip.Slash || clip == Clip.Overhead || clip == Clip.Strike || clip == Clip.Cast;
            Apply(1f - Mathf.Exp(-step * (fast ? 34f : 14f)));

            if (!flashHeld) flashTime -= Time.deltaTime;
            Flap();
            block.SetColor(ColorId, tint);
            block.SetColor(FlashId, flashHeld || flashTime > 0f ? flash : Color.black);
            skin.SetPropertyBlock(block);
        }

        void Apply(float amount)
        {
            for (int i = 0; i < bones.Length; i++)
            {
                bones[i].localRotation = Quaternion.Slerp(bones[i].localRotation, Quaternion.Euler(pose[i].x, pose[i].y, pose[i].z), amount);
            }
            bones[Hips].localPosition = Vector3.Lerp(bones[Hips].localPosition, hipsRest + Vector3.down * hipsDrop, amount);
        }

        void Set(int bone, float x, float y = 0f, float z = 0f)
        {
            pose[bone] = new Vector3(x, y, z);
        }

        void BuildPose()
        {
            if (style == RigStyle.Dragon)
            {
                Beast();
                return;
            }
            Stand();
            switch (clip)
            {
                case Clip.Slash: Slash(); break;
                case Clip.Overhead: Overhead(); break;
                case Clip.Spin: Spin(); break;
                case Clip.Dodge: Dodge(); break;
                case Clip.Windup: Windup(); break;
                case Clip.Strike: Strike(); break;
                case Clip.Stagger: Stagger(); break;
                case Clip.Dead: Dead(); break;
                case Clip.Cast: Cast(); break;
                case Clip.CastUp: CastUp(); break;
                case Clip.Invoke: Invoke(); break;
            }
            Cape();
        }

        /// <summary>
        /// Dragão: os braços são as patas da frente e a capa é a cauda.
        /// X positivo abaixa o pescoço; na cauda, levanta.
        /// </summary>
        void Beast()
        {
            float time = Time.time + seed;
            float breath = Mathf.Sin(time * 1.5f), sway = Mathf.Sin(time * 1.1f);
            float swing = Mathf.Sin(stride) * runBlend, lift = Mathf.Cos(stride) * runBlend;
            hipsDrop = 0.02f + 0.03f * runBlend * Mathf.Abs(Mathf.Sin(stride));
            Set(Hips, 0f, swing * 5f);
            Set(Spine, breath * 0.8f, swing * -5f);
            Set(Chest, breath * -1.2f, swing * -4f);
            Set(Neck, 6f * runBlend + breath * 2f, sway * 10f);
            Set(Head, breath * -2.5f, sway * 9f);
            // Patas em diagonal, como todo quadrúpede.
            Set(ArmL, swing * 26f);
            Set(ArmR, swing * -26f);
            Set(ThighL, swing * -24f);
            Set(ThighR, swing * 24f);
            Set(ForearmL, Mathf.Max(0f, -lift) * -34f);
            Set(ForearmR, Mathf.Max(0f, lift) * -34f);
            Set(ShinL, Mathf.Max(0f, lift) * 34f);
            Set(ShinR, Mathf.Max(0f, -lift) * 34f);
            Set(HandL, 0f);
            Set(HandR, 0f);
            Set(FootL, 0f);
            Set(FootR, 0f);
            Set(Cape1, 4f + breath * 2f, Mathf.Sin(time * 1.6f) * 13f);
            Set(Cape2, 5f, Mathf.Sin(time * 1.6f - 0.8f) * 17f);
            Set(Cape3, 7f, Mathf.Sin(time * 1.6f - 1.6f) * 21f);

            if (clip == Clip.Windup)
            {
                // Empina e recolhe o pescoço antes de bater.
                float raise = Mathf.SmoothStep(0f, 1f, progress * 1.7f);
                Set(Hips, -20f * raise);
                Set(Neck, -26f * raise);
                Set(Head, 34f * raise);
                Set(ArmL, -34f * raise);
                Set(ArmR, -52f * raise);
                Set(ForearmL, 40f * raise);
                Set(ForearmR, 52f * raise);
                Set(ThighL, 20f * raise);
                Set(ThighR, 20f * raise);
            }
            else if (clip == Clip.Strike)
            {
                float hold = 1f - Mathf.SmoothStep(0f, 1f, (progress - 0.4f) / 0.6f);
                Set(Hips, 7f * hold);
                Set(Neck, 48f * hold);
                Set(Head, -14f * hold);
                Set(ArmL, -20f * hold);
                Set(ArmR, -30f * hold);
                Set(ThighL, -7f * hold);
                Set(ThighR, -7f * hold);
            }
            else if (clip == Clip.Invoke)
            {
                // Puxa o ar para trás e sopra para a frente.
                float inhale = Mathf.SmoothStep(0f, 1f, progress / 0.35f) * (1f - Mathf.SmoothStep(0f, 1f, (progress - 0.4f) / 0.12f));
                float blow = Mathf.SmoothStep(0f, 1f, (progress - 0.42f) / 0.12f) * (1f - Mathf.SmoothStep(0f, 1f, (progress - 0.85f) / 0.15f));
                Set(Chest, -10f * inhale);
                Set(Neck, -30f * inhale + 40f * blow);
                Set(Head, -10f * inhale - 26f * blow);
            }
            else if (clip == Clip.Stagger)
            {
                Set(Neck, -20f, 26f);
                Set(Head, 10f, 20f, 14f);
            }
            else if (clip == Clip.Dead)
            {
                Set(Neck, 20f, 24f);
                Set(Head, 24f, 12f);
                Set(ArmL, -34f);
                Set(ArmR, -20f);
                Set(ThighL, 24f);
                Set(ThighR, 34f);
            }
        }

        /// <summary>Parado, andando ou correndo, conforme a velocidade.</summary>
        void Stand()
        {
            float breath = Mathf.Sin((Time.time + seed) * 1.9f);
            float run = runBlend;
            float swing = Mathf.Sin(stride) * run;
            float lift = Mathf.Cos(stride) * run;
            hipsDrop = 0.03f + 0.035f * run * Mathf.Abs(Mathf.Sin(stride));

            float legs = style == RigStyle.Brute ? 26f : 40f;
            Set(ThighL, -6f - swing * legs, -8f * (1f - run), -4f * (1f - run));
            Set(ThighR, 6f * (1f - 2f * run) + swing * legs, 14f * (1f - run), 4f * (1f - run));
            Set(ShinL, 8f + Mathf.Max(0f, lift) * 62f + 8f * run);
            Set(ShinR, 8f + Mathf.Max(0f, -lift) * 62f + 8f * run);
            Set(FootL, -2f + swing * 12f);
            Set(FootR, -12f * (1f - run) - swing * 12f);

            if (style == RigStyle.Hero)
            {
                Set(Hips, 4f * run, swing * 9f);
                Set(Spine, 3f + 6f * run, swing * -6f);
                Set(Chest, 2f + breath * 1.2f + 5f * run, 12f * (1f - run) + swing * -12f);
                Set(Neck, -4f * run, -6f * (1f - run));
                Set(Head, -4f - 5f * run + breath * -0.8f, -6f * (1f - run));
                Set(ArmL, 6f + swing * 34f, 0f, 22f + breath);
                Set(ForearmL, -28f - 30f * run, 25f);
                Set(HandL, 0f);
                Set(ArmR, -4f + 14f * run - swing * 16f, 0f, -20f - breath);
                Set(ForearmR, -34f, -16f);
                Set(HandR, 72f + 10f * run, 10f);
            }
            else if (style == RigStyle.Caster)
            {
                Set(Hips, 3f * run, swing * 7f);
                Set(Spine, 2f + 7f * run, swing * -5f);
                Set(Chest, 1f + breath * 1.2f + 5f * run, 8f * (1f - run) + swing * -9f);
                Set(Neck, -3f * run, -4f * (1f - run));
                Set(Head, -3f - 6f * run, -4f * (1f - run) + breath);
                Set(ArmL, 4f + swing * 22f, 0f, 20f + breath);
                Set(ForearmL, -42f - 14f * run, 40f);
                Set(HandL, 8f);
                Set(ArmR, -20f - swing * 9f, 0f, -14f);
                Set(ForearmR, -44f, -14f);
                Staff(-90f + 10f * run);
            }
            else if (style == RigStyle.Hollow)
            {
                float sway = Mathf.Sin((Time.time + seed) * 2.7f);
                Set(Hips, 8f, swing * 12f, sway * 3f);
                Set(Spine, 20f + breath * 2f, swing * -8f, sway * -5f);
                Set(Chest, 20f + breath * 2f, swing * -12f);
                Set(Neck, -14f);
                Set(Head, -16f, sway * 9f, sway * 11f);
                Set(ArmL, -34f + swing * 26f, 0f, 18f);
                Set(ForearmL, -52f + sway * 8f, 22f);
                Set(HandL, 22f);
                Set(ArmR, -48f - swing * 26f, 0f, -18f);
                Set(ForearmR, -40f - sway * 8f, -22f);
                Set(HandR, 22f);
            }
            else
            {
                Set(Hips, 4f, swing * 8f, lift * 3f);
                Set(Spine, 9f + breath * 1.5f, swing * -5f, lift * -2f);
                Set(Chest, 9f + breath * 1.5f, 8f + swing * -8f);
                Set(Neck, -8f);
                Set(Head, -6f, -6f);
                Set(ArmL, -4f + swing * 24f, 0f, 14f);
                Set(ForearmL, -30f, 20f);
                Set(HandL, 0f);
                Set(ArmR, -16f - swing * 8f, 0f, -12f);
                Set(ForearmR, -62f, -18f);
                Set(HandR, -8f + breath * 2f);
            }
        }

        /// <summary>Gira a mão para o cajado ficar neste ângulo: -90 é em pé, 0 é apontado para a frente.</summary>
        void Staff(float pitch)
        {
            float carried = pose[Hips].x + pose[Spine].x + pose[Chest].x + pose[ArmR].x + pose[ForearmR].x;
            Set(HandR, pitch - carried);
        }

        /// <summary>Disparo: recua e aponta o cajado para o alvo.</summary>
        void Cast()
        {
            float push = Mathf.SmoothStep(0f, 1f, (progress - 0.15f) / 0.25f) * (1f - Mathf.SmoothStep(0f, 1f, (progress - 0.7f) / 0.3f));
            LegsWide(4f + 8f * push);
            Set(Spine, Mathf.Lerp(-4f, 10f, push), Mathf.Lerp(18f, -14f, push));
            Set(Chest, Mathf.Lerp(-4f, 8f, push), Mathf.Lerp(20f, -18f, push));
            Set(Head, -4f, Mathf.Lerp(-28f, 24f, push));
            Set(ArmR, Mathf.Lerp(-30f, -78f, push), 0f, -18f);
            Set(ForearmR, Mathf.Lerp(-70f, -8f, push), -10f);
            Staff(Mathf.Lerp(-110f, -38f, push));
            Set(ArmL, Mathf.Lerp(-60f, 34f, push), 0f, 4f);
            Set(ForearmL, -46f, 26f);
        }

        /// <summary>Magia em área: cajado erguido para o céu.</summary>
        void CastUp()
        {
            float raise = Mathf.SmoothStep(0f, 1f, progress / 0.4f) * (1f - Mathf.SmoothStep(0f, 1f, (progress - 0.8f) / 0.2f));
            LegsWide(4f);
            Set(Spine, -9f * raise);
            Set(Chest, -10f * raise);
            Set(Head, -16f * raise);
            Set(ArmR, Mathf.Lerp(-20f, -150f, raise), 0f, -20f);
            Set(ForearmR, Mathf.Lerp(-44f, -10f, raise));
            Staff(Mathf.Lerp(-90f, -104f, raise));
            Set(ArmL, Mathf.Lerp(0f, -118f, raise), 0f, Mathf.Lerp(20f, -22f, raise));
            Set(ForearmL, -24f, 10f);
            Set(HandL, -30f * raise);
        }

        /// <summary>Bênção, rito, nova ou brado: braços abertos.</summary>
        void Invoke()
        {
            float open = Mathf.SmoothStep(0f, 1f, progress / 0.35f) * (1f - Mathf.SmoothStep(0f, 1f, (progress - 0.8f) / 0.2f));
            LegsWide(10f * open);
            Set(Spine, -8f * open);
            Set(Chest, -14f * open);
            Set(Head, -20f * open);
            Set(ArmL, -30f * open, 0f, Mathf.Lerp(20f, -48f, open));
            Set(ForearmL, -18f, -10f);
            Set(HandL, -40f * open);
            Set(ArmR, -30f * open, 0f, Mathf.Lerp(-14f, 40f, open));
            Set(ForearmR, -26f, 10f);
            if (style == RigStyle.Caster) Staff(-90f);
            else Set(HandR, 20f);
        }

        void LegsWide(float bend)
        {
            Set(ThighL, -24f - bend, 0f, -10f);
            Set(ShinL, 26f + bend);
            Set(ThighR, 18f - bend * 0.5f, 10f, 10f);
            Set(ShinR, 18f + bend);
            Set(FootL, 0f);
            Set(FootR, -24f);
            hipsDrop = 0.07f + bend * 0.004f;
        }

        /// <summary>Corte horizontal, da direita para a esquerda.</summary>
        void Slash()
        {
            float cut = Mathf.SmoothStep(0f, 1f, (progress - 0.12f) / 0.42f);
            LegsWide(6f);
            Set(Hips, 4f, Mathf.Lerp(18f, -22f, cut));
            Set(Spine, 8f, Mathf.Lerp(20f, -20f, cut));
            Set(Chest, 6f, Mathf.Lerp(26f, -28f, cut));
            Set(Head, 0f, Mathf.Lerp(-40f, 36f, cut));
            Set(ArmR, 0f, Mathf.Lerp(38f, -98f, cut), 48f);
            Set(ForearmR, Mathf.Lerp(-34f, -8f, cut), Mathf.Lerp(-30f, -6f, cut));
            Set(HandR, 48f, 72f, 90f);
            Set(ArmL, Mathf.Lerp(-50f, 30f, cut), 0f, 10f);
            Set(ForearmL, -60f, 30f);
        }

        /// <summary>Golpe de cima para baixo.</summary>
        void Overhead()
        {
            float cut = Mathf.SmoothStep(0f, 1f, (progress - 0.16f) / 0.34f);
            LegsWide(4f + 16f * cut);
            Set(Hips, Mathf.Lerp(-4f, 10f, cut));
            Set(Spine, Mathf.Lerp(-12f, 20f, cut), Mathf.Lerp(12f, -8f, cut));
            Set(Chest, Mathf.Lerp(-12f, 18f, cut), Mathf.Lerp(14f, -14f, cut));
            Set(Head, Mathf.Lerp(8f, -24f, cut));
            Set(ArmR, Mathf.Lerp(-168f, -48f, cut), 0f, -26f);
            Set(ForearmR, Mathf.Lerp(-46f, -12f, cut), -12f);
            Set(HandR, Mathf.Lerp(8f, 56f, cut));
            Set(ArmL, Mathf.Lerp(-120f, 16f, cut), 0f, 6f);
            Set(ForearmL, -50f, 30f);
        }

        void Spin()
        {
            LegsWide(12f);
            Set(Spine, 10f, -14f);
            Set(Chest, 4f, -18f);
            Set(ArmR, 0f, -14f, 56f);
            Set(ForearmR, -8f);
            Set(HandR, 52f, 84f, 90f);
            Set(ArmL, 0f, 20f, -44f);
            Set(ForearmL, -20f);
        }

        void Dodge()
        {
            Set(Hips, 26f);
            Set(Spine, 20f);
            Set(Chest, 14f);
            Set(Head, -36f);
            Set(ThighL, -78f);
            Set(ShinL, 80f);
            Set(ThighR, 34f);
            Set(ShinR, 30f);
            Set(ArmL, 40f, 0f, 14f);
            Set(ArmR, 46f, 0f, -14f);
            Set(HandR, 100f);
            hipsDrop = 0.24f;
        }

        void Windup()
        {
            float raise = Mathf.SmoothStep(0f, 1f, progress * 1.8f);
            if (style == RigStyle.Hollow)
            {
                Set(Spine, -10f * raise);
                Set(Chest, -14f * raise);
                Set(Head, -4f);
                Set(ArmL, -150f * raise, 0f, 4f);
                Set(ArmR, -160f * raise, 0f, -4f);
                Set(ForearmL, -46f, 10f);
                Set(ForearmR, -46f, -10f);
                Set(HandL, -20f);
                Set(HandR, -20f);
                return;
            }
            LegsWide(8f);
            float shake = Mathf.Sin(Time.time * 45f) * 1.6f * raise;
            Set(Spine, -13f * raise, 8f * raise + shake);
            Set(Chest, -14f * raise, 10f * raise);
            Set(Head, 14f * raise);
            Set(ArmR, Mathf.Lerp(-20f, -172f, raise), 0f, -26f);
            Set(ForearmR, -38f, -10f);
            Set(HandR, -6f);
            Set(ArmL, Mathf.Lerp(-4f, -150f, raise), 0f, 30f);
            Set(ForearmL, -60f, 34f);
        }

        void Strike()
        {
            float hold = 1f - Mathf.SmoothStep(0f, 1f, (progress - 0.45f) / 0.55f);
            if (hold < 0.05f) return; // já voltou à postura normal
            if (style == RigStyle.Hollow)
            {
                Set(Hips, 16f);
                Set(Spine, 30f);
                Set(Chest, 24f, -16f);
                Set(Head, -40f);
                Set(ArmL, -34f, 24f, 20f);
                Set(ArmR, -28f, -34f, -10f);
                Set(ForearmL, -10f);
                Set(ForearmR, -10f);
                Set(HandL, 30f);
                Set(HandR, 30f);
                return;
            }
            LegsWide(24f);
            Set(Hips, 14f);
            Set(Spine, 28f, -6f);
            Set(Chest, 24f, -8f);
            Set(Head, -30f);
            Set(ArmR, -52f, 0f, -26f);
            Set(ForearmR, -8f, -8f);
            Set(HandR, 40f);
            Set(ArmL, -40f, 0f, 24f);
            Set(ForearmL, -40f, 40f);
        }

        void Stagger()
        {
            Set(Spine, -16f, 12f);
            Set(Chest, -20f, 16f);
            Set(Head, 18f, 14f, 12f);
            Set(ArmL, -50f, 0f, -14f);
            Set(ArmR, -30f, 0f, 14f);
            Set(ThighR, 28f);
            Set(ShinR, 24f);
        }

        void Dead()
        {
            Set(Hips, 0f, 0f, 6f);
            Set(Spine, 6f, 14f);
            Set(Chest, 4f, 10f);
            Set(Neck, 0f);
            Set(Head, 6f, 46f, 10f);
            Set(ArmL, 14f, 0f, -36f);
            Set(ForearmL, 0f, 0f, -34f);
            Set(ArmR, 14f, 0f, 24f);
            Set(ForearmR, 0f, 0f, 48f);
            Set(HandR, 78f, 60f);
            Set(ThighL, -16f, 0f, -14f);
            Set(ShinL, 40f);
            Set(ThighR, 4f, 0f, 10f);
            Set(ShinR, 8f);
            hipsDrop = 0f;
        }

        void Cape()
        {
            float wind = Mathf.Sin((Time.time + seed) * 2.3f);
            float flow = clip == Clip.Dodge || clip == Clip.Spin ? 1.5f : runBlend;
            float torso = pose[Hips].x + pose[Spine].x + pose[Chest].x;
            // Desconta a inclinação do tronco para o tecido continuar caindo.
            Set(Cape1, 3f + 17f * flow - Mathf.Min(torso, 30f) * 0.7f + wind);
            Set(Cape2, 2f + 13f * flow + wind * 2.5f + Mathf.Sin(stride * 2f) * 5f * runBlend);
            Set(Cape3, 2f + 9f * flow + Mathf.Sin((Time.time + seed) * 2.3f - 0.9f) * 4f + Mathf.Sin(stride * 2f - 1f) * 8f * runBlend);
        }
    }
}
