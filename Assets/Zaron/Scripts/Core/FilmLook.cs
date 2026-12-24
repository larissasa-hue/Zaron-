using UnityEngine;

namespace Zaron
{
    /// <summary>
    /// Acabamento de cinema na câmera: bloom, contraste de filme e correção de cor.
    /// Se o aparelho não aceitar o shader, a imagem passa sem mudança.
    /// </summary>
    public class FilmLook : MonoBehaviour
    {
        const int MaxSteps = 6;

        public float threshold = 0.85f;
        public float bloom = 0.16f;
        public float exposure = 1.25f;
        public float grain = 0.025f;
        public Color shadows = new Color(0.94f, 0.98f, 1.10f);
        public Color lights = new Color(1.05f, 1.01f, 0.94f);

        readonly RenderTexture[] chain = new RenderTexture[MaxSteps];
        Material material;

        void Awake()
        {
            Shader shader = Resources.Load<Shader>("Zaron/Cinema");
            if (shader == null || !shader.isSupported)
            {
                enabled = false;
                return;
            }
            material = new Material(shader);
        }

        void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            if (material == null)
            {
                Graphics.Blit(source, destination);
                return;
            }
            material.SetFloat("_Threshold", threshold);
            material.SetFloat("_Bloom", bloom);
            material.SetFloat("_Exposure", exposure);
            material.SetFloat("_Grain", grain);
            // Vetores, e não cores, para o Unity não converter os números.
            material.SetVector("_Shadows", new Vector4(shadows.r, shadows.g, shadows.b, 1f));
            material.SetVector("_Lights", new Vector4(lights.r, lights.g, lights.b, 1f));

            int width = source.width / 2, height = source.height / 2, steps = 0;
            RenderTexture last = source;
            while (steps < MaxSteps && height > 8)
            {
                RenderTexture next = RenderTexture.GetTemporary(width, height, 0, source.format);
                next.filterMode = FilterMode.Bilinear;
                Graphics.Blit(last, next, material, steps == 0 ? 0 : 1);
                chain[steps++] = last = next;
                width /= 2;
                height /= 2;
            }
            for (int i = steps - 2; i >= 0; i--) Graphics.Blit(chain[i + 1], chain[i], material, 2);

            material.SetTexture("_BloomTex", chain[0]);
            Graphics.Blit(source, destination, material, 3);
            for (int i = 0; i < steps; i++) RenderTexture.ReleaseTemporary(chain[i]);
        }

        void OnDestroy()
        {
            if (material != null) Destroy(material);
        }
    }
}
