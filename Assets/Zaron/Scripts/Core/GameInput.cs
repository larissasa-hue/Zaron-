using UnityEngine;
#if ZARON_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Zaron
{
    /// <summary>
    /// Único lugar do jogo que lê toque, teclado e mouse.
    /// Lado esquerdo da tela: joystick. Lado direito: botões e giro da câmera.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class GameInput : MonoBehaviour
    {
        const int NoFinger = int.MinValue;

        public Vector2 Move { get; private set; }
        /// <summary>Giro da câmera neste quadro, em graus.</summary>
        public Vector2 Look { get; private set; }
        public bool AttackHeld { get; private set; }
        public bool DodgePressed { get; private set; }

        public bool StickActive { get { return stickFinger != NoFinger; } }
        public Vector2 StickOrigin { get; private set; }
        public Vector2 StickKnob { get; private set; }

        // Medidas em pixels, proporcionais à altura da tela.
        public static float StickRadius { get { return Screen.height * 0.13f; } }
        public static float AttackRadius { get { return Screen.height * 0.12f; } }
        public static float DodgeRadius { get { return Screen.height * 0.08f; } }
        public static Vector2 AttackCenter
        {
            get { return new Vector2(Screen.safeArea.xMax - Screen.height * 0.20f, Screen.height * 0.22f); }
        }
        public static Vector2 DodgeCenter
        {
            get { return new Vector2(Screen.safeArea.xMax - Screen.height * 0.44f, Screen.height * 0.14f); }
        }

        int stickFinger = NoFinger;
        int lookFinger = NoFinger;
        int attackFinger = NoFinger;
        Vector2 touchLook;
        bool stickSeen, lookSeen, attackSeen;

        void Update()
        {
            stickSeen = lookSeen = attackSeen = false;
            touchLook = Vector2.zero;
            DodgePressed = false;

            ReadTouches();

            if (!stickSeen) stickFinger = NoFinger;
            if (!lookSeen) lookFinger = NoFinger;
            if (!attackSeen) attackFinger = NoFinger;

            Vector2 stick = StickActive ? (StickKnob - StickOrigin) / StickRadius : Vector2.zero;
            if (stick.magnitude < 0.12f) stick = Vector2.zero;

            Vector2 keys, mouseDelta;
            bool attackKey, dodgeKey;
            ReadDesktop(out keys, out mouseDelta, out attackKey, out dodgeKey);

            Move = Vector2.ClampMagnitude(stick + keys, 1f);
            // Meia volta ao arrastar o dedo por uma altura de tela.
            Look = touchLook * (180f / Mathf.Max(1, Screen.height)) + mouseDelta * 0.15f;
            AttackHeld = attackFinger != NoFinger || attackKey;
            DodgePressed |= dodgeKey;
        }

        void HandleTouch(int id, Vector2 position, Vector2 delta, bool began)
        {
            if (began)
            {
                if (Vector2.Distance(position, AttackCenter) <= AttackRadius)
                {
                    attackFinger = id;
                }
                else if (Vector2.Distance(position, DodgeCenter) <= DodgeRadius)
                {
                    DodgePressed = true;
                    return;
                }
                else if (position.x < Screen.width * 0.45f && stickFinger == NoFinger)
                {
                    stickFinger = id;
                    StickOrigin = position;
                }
                else if (position.x >= Screen.width * 0.45f && lookFinger == NoFinger)
                {
                    lookFinger = id;
                }
            }

            if (id == stickFinger)
            {
                stickSeen = true;
                StickKnob = StickOrigin + Vector2.ClampMagnitude(position - StickOrigin, StickRadius);
            }
            else if (id == lookFinger)
            {
                lookSeen = true;
                if (!began) touchLook += delta;
            }
            else if (id == attackFinger)
            {
                attackSeen = true;
            }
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
                HandleTouch(touch.touchId.ReadValue(), touch.position.ReadValue(), touch.delta.ReadValue(), began);
            }
        }

        static void ReadDesktop(out Vector2 keys, out Vector2 mouseDelta, out bool attack, out bool dodge)
        {
            keys = Vector2.zero;
            mouseDelta = Vector2.zero;
            attack = dodge = false;

            Keyboard k = Keyboard.current;
            if (k != null)
            {
                if (k.wKey.isPressed || k.upArrowKey.isPressed) keys.y += 1f;
                if (k.sKey.isPressed || k.downArrowKey.isPressed) keys.y -= 1f;
                if (k.dKey.isPressed || k.rightArrowKey.isPressed) keys.x += 1f;
                if (k.aKey.isPressed || k.leftArrowKey.isPressed) keys.x -= 1f;
                attack = k.jKey.isPressed;
                dodge = k.spaceKey.wasPressedThisFrame;
            }

            Mouse m = Mouse.current;
            if (m != null)
            {
                attack |= m.leftButton.isPressed;
                if (m.rightButton.isPressed) mouseDelta = m.delta.ReadValue();
            }
        }
#elif ENABLE_LEGACY_INPUT_MANAGER
        Vector3 lastMouse;

        void ReadTouches()
        {
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch touch = Input.GetTouch(i);
                if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled) continue;
                HandleTouch(touch.fingerId, touch.position, touch.deltaPosition, touch.phase == TouchPhase.Began);
            }
        }

        void ReadDesktop(out Vector2 keys, out Vector2 mouseDelta, out bool attack, out bool dodge)
        {
            keys = Vector2.zero;
            mouseDelta = Vector2.zero;
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) keys.y += 1f;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) keys.y -= 1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) keys.x += 1f;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) keys.x -= 1f;
            dodge = Input.GetKeyDown(KeyCode.Space);
            // No celular o toque também simula o mouse; ignora para não atacar sozinho.
            bool useMouse = Input.touchCount == 0;
            attack = Input.GetKey(KeyCode.J) || (useMouse && Input.GetMouseButton(0));
            Vector3 mouse = Input.mousePosition;
            if (useMouse && Input.GetMouseButton(1)) mouseDelta = mouse - lastMouse;
            lastMouse = mouse;
        }
#else
        void ReadTouches() { }

        static void ReadDesktop(out Vector2 keys, out Vector2 mouseDelta, out bool attack, out bool dodge)
        {
            keys = Vector2.zero;
            mouseDelta = Vector2.zero;
            attack = dodge = false;
        }
#endif
    }
}
