// Os estáticos deste arquivo se refazem sozinhos ao iniciar o jogo.
#pragma warning disable UAL0010, UAL0013
using UnityEngine;
#if ZARON_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Zaron
{
    public enum TouchButton { Attack, Skill, Power, Dodge, Potion }

    /// <summary>
    /// Único lugar do jogo que lê toque, teclado e mouse.
    /// Celular: joystick no lado esquerdo e botões no direito.
    /// Computador: segurar o botão esquerdo anda até o cursor ou ataca o inimigo apontado. Poderes de 1 a 4, elixires em Z e X.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class GameInput : MonoBehaviour
    {
        const int NoFinger = int.MinValue;

        public Vector2 Move { get; private set; }
        public bool AttackHeld { get; private set; }
        public bool SkillPressed { get; private set; }
        public bool DodgePressed { get; private set; }
        public bool PowerPressed { get; private set; }
        public bool PotionPressed { get; private set; }
        public bool PowerElixirPressed { get; private set; }
        public bool StoneElixirPressed { get; private set; }
        public bool MysticPressed { get; private set; }
        public bool PetPressed { get; private set; }
        public bool HomePressed { get; private set; }
        public bool BuildPressed { get; private set; }

        /// <summary>Modo de construção: o ataque coloca a peça, o segundo poder gira e o primeiro retira.</summary>
        public bool Building { get; set; }
        public bool BuildHeld { get; private set; }
        public bool BuildTurn { get; private set; }
        public bool BuildRemove { get; private set; }
        /// <summary>Poder pedido neste quadro, de 0 a 3, ou -1.</summary>
        public int AbilityPressed { get; private set; }
        public bool CodexPressed { get; private set; }
        public bool MenuPressed { get; private set; }
        public bool UsePressed { get; private set; }
        public bool BagPressed { get; private set; }
        public bool PointerHeld { get; private set; }
        public Vector2 PointerPosition { get; private set; }

        /// <summary>Mostra os botões de toque só para quem usa toque.</summary>
        public bool UsingTouch { get; private set; }
        public bool StickActive { get { return stickFinger != NoFinger; } }
        public Vector2 StickOrigin { get; private set; }
        public Vector2 StickKnob { get; private set; }

        // Medidas em pixels, proporcionais à altura da tela.
        public static float StickRadius { get { return Screen.height * 0.13f; } }

        public static float ButtonRadius(TouchButton button)
        {
            return Screen.height * (button == TouchButton.Attack ? 0.115f : button == TouchButton.Potion ? 0.065f : 0.075f);
        }

        public static Vector2 ButtonCenter(TouchButton button)
        {
            float x, y;
            switch (button)
            {
                case TouchButton.Skill: x = 0.45f; y = 0.12f; break;
                case TouchButton.Power: x = 0.42f; y = 0.31f; break;
                case TouchButton.Dodge: x = 0.26f; y = 0.43f; break;
                case TouchButton.Potion: x = 0.09f; y = 0.44f; break;
                default: x = 0.19f; y = 0.19f; break;
            }
            return new Vector2(Screen.safeArea.xMax - Screen.height * x, Screen.height * y);
        }

        int stickFinger = NoFinger;
        int attackFinger = NoFinger;
        bool stickSeen, attackSeen;
        bool pointerCaptured;

        /// <summary>Toque na barra de poderes, pelo dedo ou pelo mouse.</summary>
        public void AskAbility(int index) { asked = index; }
        public void AskSkill() { askedSkill = true; }
        public void AskPower() { askedPower = true; }
        int asked = -1;
        bool askedSkill, askedPower;

        void Awake()
        {
            UsingTouch = Application.isMobilePlatform;
        }

        void Update()
        {
            stickSeen = attackSeen = false;
            SkillPressed = PowerPressed = DodgePressed = PotionPressed = false;
            PowerElixirPressed = StoneElixirPressed = MenuPressed = UsePressed = BagPressed = MysticPressed = CodexPressed = PetPressed = HomePressed = BuildPressed = false;
            BuildHeld = BuildTurn = BuildRemove = false;
            AbilityPressed = -1;

            ReadTouches();
            if (!stickSeen) stickFinger = NoFinger;
            if (!attackSeen) attackFinger = NoFinger;

            Vector2 stick = StickActive ? (StickKnob - StickOrigin) / StickRadius : Vector2.zero;
            if (stick.magnitude < 0.12f) stick = Vector2.zero;

            AttackHeld = attackFinger != NoFinger;
            PointerHeld = false;
            Vector2 keys = ReadDesktop();
            Move = Vector2.ClampMagnitude(stick + keys, 1f);

            if (asked >= 0) AbilityPressed = asked;
            SkillPressed |= askedSkill;
            PowerPressed |= askedPower;
            asked = -1;
            askedSkill = askedPower = false;

            if (Building && Ui.Modal == null)
            {
                BuildHeld = AttackHeld || PointerHeld;
                BuildTurn = PowerPressed;
                BuildRemove = SkillPressed;
                AttackHeld = PointerHeld = SkillPressed = PowerPressed = false;
                AbilityPressed = -1;
            }
            if (Ui.Modal == null) return;
            AbilityPressed = -1;
            // Com uma janela aberta, nada chega ao personagem.
            Move = Vector2.zero;
            AttackHeld = PointerHeld = SkillPressed = PowerPressed = DodgePressed = PotionPressed = false;
            PowerElixirPressed = StoneElixirPressed = MysticPressed = PetPressed = false;
        }

        /// <summary>O clique que cai em um botão da interface não vira ordem de andar.</summary>
        bool PointerFree(bool pressedNow, bool held)
        {
            if (pressedNow) pointerCaptured = Ui.Tap(PointerPosition);
            if (!held) pointerCaptured = false;
            return held && !pointerCaptured;
        }

        void HandleTouch(int id, Vector2 position, bool began)
        {
            UsingTouch = true;
            if (began)
            {
                if (Ui.Tap(position)) return;
                if (Inside(TouchButton.Attack, position)) attackFinger = id;
                else if (Inside(TouchButton.Skill, position)) SkillPressed = true;
                else if (Inside(TouchButton.Power, position)) PowerPressed = true;
                else if (Inside(TouchButton.Dodge, position)) DodgePressed = true;
                else if (Inside(TouchButton.Potion, position)) PotionPressed = true;
                else if (position.x < Screen.width * 0.45f && stickFinger == NoFinger)
                {
                    stickFinger = id;
                    StickOrigin = position;
                }
            }

            if (id == stickFinger)
            {
                stickSeen = true;
                StickKnob = StickOrigin + Vector2.ClampMagnitude(position - StickOrigin, StickRadius);
            }
            else if (id == attackFinger)
            {
                attackSeen = true;
            }
        }

        static bool Inside(TouchButton button, Vector2 position)
        {
            return Vector2.Distance(position, ButtonCenter(button)) <= ButtonRadius(button);
        }

#if ZARON_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
        void ReadTouches()
        {
            Touchscreen screen = Touchscreen.current;
            if (screen == null) return;
            for (int i = 0; i < screen.touches.Count; i++)
            {
                var touch = screen.touches[i];
                bool began = touch.press.wasPressedThisFrame;
                if (!touch.press.isPressed && !began) continue;
                HandleTouch(touch.touchId.ReadValue(), touch.position.ReadValue(), began);
            }
        }

        Vector2 ReadDesktop()
        {
            Vector2 keys = Vector2.zero;
            Keyboard k = Keyboard.current;
            if (k != null)
            {
                if (k.wKey.isPressed || k.upArrowKey.isPressed) keys.y += 1f;
                if (k.sKey.isPressed || k.downArrowKey.isPressed) keys.y -= 1f;
                if (k.dKey.isPressed || k.rightArrowKey.isPressed) keys.x += 1f;
                if (k.aKey.isPressed || k.leftArrowKey.isPressed) keys.x -= 1f;
                AttackHeld |= k.jKey.isPressed;
                DodgePressed |= k.spaceKey.wasPressedThisFrame;
                SkillPressed |= k.eKey.wasPressedThisFrame;
                PowerPressed |= k.rKey.wasPressedThisFrame;
                PotionPressed |= k.qKey.wasPressedThisFrame;
                if (k.digit1Key.wasPressedThisFrame) AbilityPressed = 0;
                if (k.digit2Key.wasPressedThisFrame) AbilityPressed = 1;
                if (k.digit3Key.wasPressedThisFrame) AbilityPressed = 2;
                if (k.digit4Key.wasPressedThisFrame) AbilityPressed = 3;
                PowerElixirPressed |= k.zKey.wasPressedThisFrame;
                StoneElixirPressed |= k.xKey.wasPressedThisFrame;
                MysticPressed |= k.vKey.wasPressedThisFrame;
                PetPressed |= k.tKey.wasPressedThisFrame;
                HomePressed |= k.hKey.wasPressedThisFrame;
                BuildPressed |= k.gKey.wasPressedThisFrame;
                if (k.f11Key.wasPressedThisFrame) Desktop.ToggleScreen();
                CodexPressed |= k.cKey.wasPressedThisFrame;
                UsePressed |= k.fKey.wasPressedThisFrame;
                BagPressed |= k.bKey.wasPressedThisFrame;
                MenuPressed |= k.mKey.wasPressedThisFrame || k.escapeKey.wasPressedThisFrame;
            }

            Mouse m = Mouse.current;
            // Notebook com tela de toque: mexer no mouse devolve os controles de computador.
            if (m != null && UsingTouch && !Application.isMobilePlatform && m.delta.ReadValue().sqrMagnitude > 4f && !StickActive) UsingTouch = false;
            if (m != null && !UsingTouch)
            {
                PointerPosition = m.position.ReadValue();
                PointerHeld = PointerFree(m.leftButton.wasPressedThisFrame, m.leftButton.isPressed);
                SkillPressed |= m.rightButton.wasPressedThisFrame;
            }
            return keys;
        }
#elif ENABLE_LEGACY_INPUT_MANAGER
        void ReadTouches()
        {
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch touch = Input.GetTouch(i);
                if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled) continue;
                HandleTouch(touch.fingerId, touch.position, touch.phase == TouchPhase.Began);
            }
        }

        Vector2 ReadDesktop()
        {
            Vector2 keys = Vector2.zero;
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) keys.y += 1f;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) keys.y -= 1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) keys.x += 1f;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) keys.x -= 1f;
            AttackHeld |= Input.GetKey(KeyCode.J);
            DodgePressed |= Input.GetKeyDown(KeyCode.Space);
            SkillPressed |= Input.GetKeyDown(KeyCode.E);
            PowerPressed |= Input.GetKeyDown(KeyCode.R);
            PotionPressed |= Input.GetKeyDown(KeyCode.Q);
            if (Input.GetKeyDown(KeyCode.Alpha1)) AbilityPressed = 0;
            if (Input.GetKeyDown(KeyCode.Alpha2)) AbilityPressed = 1;
            if (Input.GetKeyDown(KeyCode.Alpha3)) AbilityPressed = 2;
            if (Input.GetKeyDown(KeyCode.Alpha4)) AbilityPressed = 3;
            PowerElixirPressed |= Input.GetKeyDown(KeyCode.Z);
            StoneElixirPressed |= Input.GetKeyDown(KeyCode.X);
            MysticPressed |= Input.GetKeyDown(KeyCode.V);
            PetPressed |= Input.GetKeyDown(KeyCode.T);
            HomePressed |= Input.GetKeyDown(KeyCode.H);
            BuildPressed |= Input.GetKeyDown(KeyCode.G);
            if (Input.GetKeyDown(KeyCode.F11)) Desktop.ToggleScreen();
            CodexPressed |= Input.GetKeyDown(KeyCode.C);
            UsePressed |= Input.GetKeyDown(KeyCode.F);
            BagPressed |= Input.GetKeyDown(KeyCode.B);
            MenuPressed |= Input.GetKeyDown(KeyCode.M) || Input.GetKeyDown(KeyCode.Escape);

            // Notebook com tela de toque: sem dedos na tela, o clique devolve os controles de computador.
            if (UsingTouch && !Application.isMobilePlatform && Input.touchCount == 0 && Input.GetMouseButtonDown(0)) UsingTouch = false;
            // No celular o toque também simula o mouse; por isso só vale sem toque.
            if (!UsingTouch)
            {
                PointerPosition = Input.mousePosition;
                PointerHeld = PointerFree(Input.GetMouseButtonDown(0), Input.GetMouseButton(0));
                SkillPressed |= Input.GetMouseButtonDown(1);
            }
            return keys;
        }
#else
        void ReadTouches() { }
        Vector2 ReadDesktop() { return Vector2.zero; }
#endif
    }
}
