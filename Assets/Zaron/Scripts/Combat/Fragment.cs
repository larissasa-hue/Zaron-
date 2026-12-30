using UnityEngine;

namespace Zaron
{
    /// <summary>Pedaço que voa, quica e some quando um inimigo é despedaçado.</summary>
    public class Fragment : MonoBehaviour
    {
        const float Life = 4f;
        static readonly string[] bones = { "MatOsso", "MatOsso", "MatFerro", "MatOsso", "MatCouro", "MatOsso" };

        Vector3 velocity, spin;
        float age;

        /// <summary>Espalha os pedaços na direção do golpe. Congelados viram gelo.</summary>
        public static void Burst(Vector3 position, Vector3 direction, float scale, bool frozen)
        {
            int count = Application.isMobilePlatform ? 4 : 7;
            for (int i = 0; i < count; i++)
            {
                string model = frozen ? "Estilhaco" : bones[i % bones.Length];
                Vector3 start = position + new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(0.5f, 1.6f), Random.Range(-0.3f, 0.3f)) * scale;
                GameObject piece = Models.Create(model, Places.Root, start, Random.Range(0f, 360f), (frozen ? 0.5f : 1.1f) * scale * Random.Range(0.7f, 1.2f));
                Fragment fragment = piece.AddComponent<Fragment>();
                fragment.velocity = direction * Random.Range(2f, 7f) + new Vector3(Random.Range(-2.5f, 2.5f), Random.Range(3f, 7f), Random.Range(-2.5f, 2.5f));
                fragment.spin = new Vector3(Random.Range(-500f, 500f), Random.Range(-500f, 500f), Random.Range(-500f, 500f));
            }
        }

        void Update()
        {
            float step = Time.deltaTime;
            age += step;
            if (age >= Life)
            {
                Destroy(gameObject);
                return;
            }
            Vector3 place = transform.position + velocity * step;
            velocity += Vector3.down * (16f * step);
            if (place.y < 0.08f && velocity.y < 0f)
            {
                place.y = 0.08f;
                // Cada quique perde força até parar.
                velocity = new Vector3(velocity.x * 0.5f, velocity.y < -1.5f ? velocity.y * -0.35f : 0f, velocity.z * 0.5f);
                spin *= 0.4f;
            }
            if (age > Life - 0.6f) place.y -= step * 0.6f;
            transform.position = place;
            transform.Rotate(spin.x * step, spin.y * step, spin.z * step);
        }
    }
}
