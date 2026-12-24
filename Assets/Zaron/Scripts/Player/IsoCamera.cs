using UnityEngine;

namespace Zaron
{
    /// <summary>Câmera alta e diagonal, com ângulo fixo, que segue o jogador.</summary>
    public class IsoCamera : MonoBehaviour
    {
        public float distance = 15.5f;
        public float pitch = 52f;
        public float yaw = 45f;
        public float smoothTime = 0.12f;

        Camera lens;
        Transform target;
        Vector3 focus;
        Vector3 focusVelocity;
        float shake;

        public Camera Lens { get { return lens; } }

        void Awake()
        {
            lens = GetComponent<Camera>();
        }

        public void Setup(Transform followTarget)
        {
            target = followTarget;
            focus = target.position;
            Place(Vector3.zero);
        }

        /// <summary>Deixa a câmera parada em um enquadramento, como na escolha de personagem.</summary>
        public void Frame(Vector3 position, Vector3 lookAt)
        {
            target = null;
            transform.SetPositionAndRotation(position, Quaternion.LookRotation(lookAt - position));
        }

        /// <summary>Converte a direção do joystick para o chão, do ponto de vista da câmera.</summary>
        public Vector3 Flatten(Vector2 move)
        {
            return Quaternion.Euler(0f, yaw, 0f) * new Vector3(move.x, 0f, move.y);
        }

        /// <summary>Ponto do chão que está embaixo do cursor.</summary>
        public bool GroundPoint(Vector2 screenPoint, out Vector3 point)
        {
            Ray ray = lens.ScreenPointToRay(new Vector3(screenPoint.x, screenPoint.y, 0f));
            point = Vector3.zero;
            if (ray.direction.y > -0.01f) return false;
            point = ray.origin + ray.direction * (-ray.origin.y / ray.direction.y);
            return true;
        }

        public void Shake(float amount)
        {
            shake = Mathf.Max(shake, amount);
        }

        void LateUpdate()
        {
            if (target == null) return;
            focus = Vector3.SmoothDamp(focus, target.position, ref focusVelocity, smoothTime);
            shake = Mathf.MoveTowards(shake, 0f, 1.2f * Time.deltaTime);
            Place(new Vector3(Random.Range(-1f, 1f), Random.Range(-1f, 1f), 0f) * shake);
        }

        void Place(Vector3 offset)
        {
            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            transform.SetPositionAndRotation(focus + Vector3.up + rotation * (Vector3.back * distance + offset), rotation);
        }
    }
}
