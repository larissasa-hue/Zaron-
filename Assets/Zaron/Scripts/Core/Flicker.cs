using UnityEngine;

namespace Zaron
{
    /// <summary>Faz a luz tremer como fogo.</summary>
    public class Flicker : MonoBehaviour
    {
        Light fire;
        float strength;
        float seed;

        public void Setup(Light target)
        {
            fire = target;
            strength = target.intensity;
            seed = Random.Range(0f, 100f);
        }

        void Update()
        {
            if (fire == null) return;
            fire.intensity = strength * Mathf.Lerp(0.75f, 1.15f, Mathf.PerlinNoise(seed, Time.time * 4f));
        }
    }
}
