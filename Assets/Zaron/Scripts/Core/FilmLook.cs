// Os estáticos deste arquivo se refazem sozinhos ao iniciar o jogo.
#pragma warning disable UAL0010, UAL0013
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

        /// <summary>Neblina do lugar atual: quanto cresce por metro e a cor.</summary>
        public static float Haze = 0.012f;
        public static Color HazeColor = Color.black;

        public float threshold = 0.85f;
        public float bloom = 0.16f;
        public float exposure = 1.25f;
        public float grain = 0.025f;
        /// <summary>Escurece cantos e o pé de cada objeto. Pesado demais para celular: lá fica desligado.</summary>
        public float contactShade = 1.5f;
        public Color shadows = new Color(0.94f, 0.98f, 1.10f);
        public Color lights = new Color(1.05f, 1.01f, 0.94f);

        readonly RenderTexture[] chain = new RenderTexture[MaxSteps];
        Material material;
        Camera lens;

        void Awake()
        {
            Shader shader = Resources.Load<Shader>("Zaron/Cinema");
            if (shader == null || !shader.isSupported)
            {
                enabled = false;
                return;
            }
            material = new Material(shader);
            lens = GetComponent<Camera>();
            if (Application.isMobilePlatform || !SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.Depth)) contactShade = 0f;
            else lens.depthTextureMode |= DepthTextureMode.Depth;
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

            RenderTexture shade = null;
            float tall = Mathf.Tan(lens.fieldOfView * 0.5f * Mathf.Deg2Rad);
            material.SetVector("_View", new Vector4(tall * lens.aspect, tall, contactShade, Haze));
            material.SetVector("_HazeColor", new Vector4(HazeColor.r, HazeColor.g, HazeColor.b, 1f));
            if (contactShade > 0f)
            {
                RenderTexture raw = RenderTexture.GetTemporary(source.width / 2, source.height / 2, 0, RenderTextureFormat.ARGB32);
                shade = RenderTexture.GetTemporary(source.width / 2, source.height / 2, 0, RenderTextureFormat.ARGB32);
                raw.filterMode = shade.filterMode = FilterMode.Bilinear;
                Graphics.Blit(source, raw, material, 4);
                Graphics.Blit(raw, shade, material, 5);
                RenderTexture.ReleaseTemporary(raw);
                material.SetTexture("_ShadeTex", shade);
            }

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
            if (shade != null) RenderTexture.ReleaseTemporary(shade);
        }

        void OnDestroy()
        {
            if (material != null) Destroy(material);
        }
    }
}
