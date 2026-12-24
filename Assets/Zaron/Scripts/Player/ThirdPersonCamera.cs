using UnityEngine;

namespace Zaron
{
    public class ThirdPersonCamera : MonoBehaviour
    {
        public float distance = 8f;
        public float targetHeight = 1.5f;
        public float minPitch = 15f;
        public float maxPitch = 65f;
        public float smoothTime = 0.08f;

        public float Yaw { get; private set; }
        float pitch = 35f;

        Transform target;
        GameInput input;
        Vector3 focus;
        Vector3 focusVelocity;

        public void Setup(Transform followTarget, GameInput gameInput)
        {
            target = followTarget;
            input = gameInput;
            focus = target.position + Vector3.up * targetHeight;
        }

        void LateUpdate()
        {
            if (target == null) return;

            Yaw += input.Look.x;
            pitch = Mathf.Clamp(pitch - input.Look.y, minPitch, maxPitch);

            focus = Vector3.SmoothDamp(focus, target.position + Vector3.up * targetHeight, ref focusVelocity, smoothTime);
            Quaternion rotation = Quaternion.Euler(pitch, Yaw, 0f);
            Vector3 back = rotation * Vector3.back;

            // Aproxima a câmera quando há parede no caminho. Personagens ficam na
            // camada Ignore Raycast, que a máscara padrão já deixa de fora.
            float length = distance;
            RaycastHit hit;
            if (Physics.SphereCast(focus, 0.3f, back, out hit, distance, Physics.DefaultRaycastLayers))
            {
                length = Mathf.Max(1f, hit.distance);
            }
            transform.SetPositionAndRotation(focus + back * length, rotation);
        }
    }
}
