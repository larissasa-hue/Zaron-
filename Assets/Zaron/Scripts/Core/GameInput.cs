using UnityEngine;
#if ZARON_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Zaron
{
    public enum TouchButton { Attack, Skill, Dodge, Potion }

    /// <summary>
    /// Único lugar do jogo que lê toque, teclado e mouse.
    /// Celular: joystick no lado esquerdo e botões no direito.
    /// PC: segurar o botão esquerdo anda até o cursor ou ataca o inimigo apontado.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class GameInput : MonoBehaviour
    {
        const int NoFinger = int.MinValue;

        public Vector2 Move { get; private set; }
        public bool AttackHeld { get; private set; }
        public bool SkillPressed { get; private set; }
        public bool DodgePressed { get; private set; }
        public bool PotionPressed { get; private set; }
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
            return Screen.height * (button == TouchButton.Attack ? 0.12f : 0.08f);
        }

        public static Vector2 ButtonCenter(TouchButton button)
        {
            float x, y;
            switch (button)
            {
                case TouchButton.Skill: x = 0.46f; y = 0.13f; break;
                case TouchButton.Dodge: x = 0.41f; y = 0.36f; break;
                case TouchButton.Potion: x = 0.18f; y = 0.47f; break;
                default: x = 0.20f; y = 0.20f; break;
            }
            return new Vector2(Screen.safeArea.xMax - Screen.height * x, Screen.height * y);
        }

        int stickFinger = NoFinger;
        int attackFinger = NoFinger;
        bool stickSeen, attackSeen;

        void Awake()
        {
            UsingTouch = Application.isMobilePlatform;
        }

        void Update()
        {
            stickSeen = attackSeen = false;
            SkillPressed = DodgePressed = PotionPressed = false;

            ReadTouches();
            if (!stickSeen) stickFinger = NoFinger;
            if (!attackSeen) attackFinger = NoFinger;

            Vector2 stick = StickActive ? (StickKnob - StickOrigin) / StickRadius : Vector2.zero;
            if (stick.magnitude < 0.12f) stick = Vector2.zero;

            AttackHeld = attackFinger != NoFinger;
            PointerHeld = false;
            Vector2 keys = ReadDesktop();
            Move = Vector2.ClampMagnitude(stick + keys, 1f);
        }

        void HandleTouch(int id, Vector2 position, bool began)
        {
            UsingTouch = true;
            if (began)
            {
                if (Inside(TouchButton.Attack, position)) attackFinger = id;
                else if (Inside(TouchButton.Skill, position)) SkillPressed = true;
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
                PotionPressed |= k.qKey.wasPressedThisFrame;
            }

            Mouse m = Mouse.current;
            if (m != null && !UsingTouch)
            {
                PointerHeld = m.leftButton.isPressed;
                PointerPosition = m.position.ReadValue();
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
            PotionPressed |= Input.GetKeyDown(KeyCode.Q);

            // No celular o toque também simula o mouse; por isso só vale sem toque.
            if (!UsingTouch)
            {
                PointerHeld = Input.GetMouseButton(0);
                PointerPosition = Input.mousePosition;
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
