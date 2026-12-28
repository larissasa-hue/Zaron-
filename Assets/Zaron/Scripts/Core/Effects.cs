// Os estáticos deste arquivo se refazem sozinhos ao iniciar o jogo.
#pragma warning disable UAL0010, UAL0013
using System.Collections.Generic;
using UnityEngine;

namespace Zaron
{
    /// <summary>
    /// Fogo, brasas, fumaça, sangue e névoa em uma única malha, mais os avisos no chão.
    /// </summary>
    public class Effects : MonoBehaviour
    {
        const int Max = 1400;

        struct Particle
        {
            public Vector3 Position, Velocity;
            public Color Color;
            public float Size, Grow, Life, Age, Gravity, Cover, Spin;
            public bool Flat;
        }

        static Effects current;
        static Material soft, plain;

        /// <summary>Clima do lugar atual.</summary>
        public static Color MistColor = new Color(0.05f, 0.065f, 0.10f, 0.20f);
        public static bool Embers, Snow;

        readonly Particle[] particles = new Particle[Max];
        readonly Vector3[] vertices = new Vector3[Max * 4];
        readonly Color[] colors = new Color[Max * 4];
        readonly List<Vector3> uvs = new List<Vector3>();
        Mesh mesh;
        Camera lens;
        int next;
        float mistTimer;
        float weather;

        public static void Create(Camera camera)
        {
            GameObject item = new GameObject("Efeitos");
            current = item.AddComponent<Effects>();
            current.lens = camera;
            current.Build();
        }

        void Build()
        {
            int[] triangles = new int[Max * 6];
            for (int i = 0; i < Max; i++)
            {
                uvs.Add(new Vector3(0f, 0f, 1f));
                uvs.Add(new Vector3(0f, 1f, 1f));
                uvs.Add(new Vector3(1f, 1f, 1f));
                uvs.Add(new Vector3(1f, 0f, 1f));
                int v = i * 4, t = i * 6;
                triangles[t] = v; triangles[t + 1] = v + 1; triangles[t + 2] = v + 2;
                triangles[t + 3] = v; triangles[t + 4] = v + 2; triangles[t + 5] = v + 3;
            }
            mesh = new Mesh();
            mesh.name = "Efeitos";
            mesh.MarkDynamic();
            mesh.vertices = vertices;
            mesh.colors = colors;
            mesh.SetUVs(0, uvs);
            mesh.triangles = triangles;
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 200f);
            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = Soft();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        static Material Soft()
        {
            if (soft == null)
            {
                soft = new Material(Resources.Load<Shader>("Zaron/Efeito"));
                soft.SetTexture("_MainTex", Resources.Load<Texture2D>("Zaron/Texturas/Nevoa"));
            }
            return soft;
        }

        static Material Plain()
        {
            if (plain == null) plain = new Material(Resources.Load<Shader>("Zaron/Efeito"));
            return plain;
        }

        void Add(Vector3 position, Vector3 velocity, Color color, float size, float grow, float life, float gravity, float cover, bool flat = false)
        {
            particles[next] = new Particle
            {
                Position = position, Velocity = velocity, Color = color, Size = size, Grow = grow,
                Life = life, Gravity = gravity, Cover = cover, Flat = flat, Spin = Random.Range(0f, 6.28f)
            };
            next = (next + 1) % Max;
        }

        static Vector3 Around(float radius)
        {
            return new Vector3(Random.Range(-radius, radius), Random.Range(-radius, radius), Random.Range(-radius, radius));
        }

        /// <summary>Uma labareda. Chame várias vezes por segundo.</summary>
        public static void Flame(Vector3 position, float size)
        {
            if (current == null) return;
            Vector3 offset = Around(0.22f * size);
            offset.y *= 0.3f;
            current.Add(position + offset, new Vector3(0f, Random.Range(0.9f, 1.7f) * size, 0f), new Color(1.1f, 0.36f, 0.07f, 0.75f),
                Random.Range(0.42f, 0.62f) * size, -0.55f * size, Random.Range(0.35f, 0.65f), 0f, 0.12f);
            if (Random.value < 0.10f)
            {
                current.Add(position + offset, Around(0.5f) + Vector3.up * 1.6f, new Color(1.6f, 0.6f, 0.15f, 1f), 0.05f, -0.02f, Random.Range(0.8f, 1.8f), -0.3f, 0f);
            }
            if (Random.value < 0.09f)
            {
                current.Add(position + Vector3.up * 0.7f * size, Vector3.up * 0.8f + Around(0.15f), new Color(0.02f, 0.018f, 0.018f, 0.20f), 0.5f * size, 0.6f, 2.2f, 0f, 1f);
            }
        }

        /// <summary>Respingo de sangue, com mancha no chão.</summary>
        public static void Blood(Vector3 position, Vector3 direction, float amount)
        {
            if (current == null) return;
            int drops = Mathf.RoundToInt(9f * amount);
            for (int i = 0; i < drops; i++)
            {
                current.Add(position + Around(0.12f), direction * Random.Range(1f, 4.5f) + Around(1.3f) + Vector3.up * Random.Range(0.3f, 2.2f),
                    new Color(0.085f, 0.004f, 0.004f, 0.95f), Random.Range(0.06f, 0.17f), 0f, Random.Range(0.35f, 0.7f), 9f, 1f);
            }
            current.Add(position, direction * 1.2f, new Color(0.10f, 0.008f, 0.006f, 0.4f), 0.4f, 1.4f, 0.3f, 0f, 0.8f);
            Stain(position + direction * Random.Range(0.3f, 1.1f) + Around(0.3f), Random.Range(0.4f, 0.8f) * amount);
        }

        public static void Stain(Vector3 position, float size)
        {
            if (current == null) return;
            position.y = 0.05f + Random.Range(0f, 0.012f);
            current.Add(position, Vector3.zero, new Color(0.035f, 0.002f, 0.002f, 0.85f), size, 0.02f, 16f, 0f, 1f, true);
        }

        /// <summary>Faíscas quando o golpe acerta.</summary>
        public static void Sparks(Vector3 position, Color color, int count)
        {
            if (current == null) return;
            for (int i = 0; i < count; i++)
            {
                current.Add(position, Around(4f) + Vector3.up * 1.5f, color, 0.06f, -0.05f, Random.Range(0.2f, 0.45f), 7f, 0f);
            }
            current.Add(position, Vector3.zero, new Color(color.r, color.g, color.b, 0.6f), 0.7f, 2.5f, 0.12f, 0f, 0f);
        }

        public static Color ColorOf(Element element)
        {
            switch (element)
            {
                case Element.Fire: return new Color(1f, 0.30f, 0.05f, 0.8f);
                case Element.Ice: return new Color(0.25f, 0.62f, 1f, 0.7f);
                case Element.Lightning: return new Color(0.45f, 0.42f, 1f, 0.9f);
                case Element.Holy: return new Color(1f, 0.66f, 0.22f, 0.8f);
                case Element.Spirit: return new Color(0.06f, 0.80f, 0.52f, 0.75f);
                default: return new Color(1f, 0.7f, 0.4f, 0.8f);
            }
        }

        /// <summary>Rastro de magia: núcleo claro e halo na cor do elemento.</summary>
        public static void Trail(Vector3 position, Element element, float size)
        {
            if (current == null) return;
            Color color = ColorOf(element);
            current.Add(position + Around(0.08f * size), Around(0.5f), color, size, -size * 1.4f, 0.4f, 0f, 0.05f);
            current.Add(position, Vector3.zero, new Color(0.9f, 0.9f, 0.9f, 0.6f), size * 0.4f, -size, 0.12f, 0f, 0f);
        }

        /// <summary>Explosão mágica no tamanho da área atingida.</summary>
        public static void Burst(Vector3 position, Element element, float radius)
        {
            if (current == null) return;
            Color color = ColorOf(element);
            current.Add(position, Vector3.zero, new Color(color.r, color.g, color.b, 0.7f), radius * 1.2f, radius * 4f, 0.22f, 0f, 0f);
            int count = Mathf.RoundToInt(8f + radius * 7f);
            for (int i = 0; i < count; i++)
            {
                float angle = i * 6.28f / count + Random.Range(-0.2f, 0.2f);
                Vector3 way = new Vector3(Mathf.Cos(angle), Random.Range(0f, 0.5f), Mathf.Sin(angle));
                float reach = radius * Random.Range(1.2f, 2.2f);
                current.Add(position + way * 0.2f, way * reach, color, Random.Range(0.3f, 0.6f) * (0.6f + radius * 0.25f), -0.4f, Random.Range(0.3f, 0.55f), element == Element.Fire ? -1.5f : 0f, 0.05f);
                if (i % 3 == 0) current.Add(position, way * reach * 1.6f + Vector3.up * 2f, new Color(1f, 1f, 1f, 0.9f), 0.07f, -0.05f, 0.5f, 6f, 0f);
            }
        }

        /// <summary>Coluna de luz que sobe do chão.</summary>
        public static void Pillar(Vector3 position, Element element, float width)
        {
            if (current == null) return;
            Color color = ColorOf(element);
            for (int i = 0; i < 26; i++)
            {
                Vector3 offset = Around(width * 0.6f);
                offset.y = i * 0.22f;
                current.Add(position + offset, Vector3.up * Random.Range(1f, 3.5f), color, Random.Range(0.5f, 1.1f) * width, -0.3f, Random.Range(0.35f, 0.7f), 0f, 0.03f);
            }
        }

        /// <summary>Raio em zigue-zague entre dois pontos.</summary>
        public static void Lightning(Vector3 from, Vector3 to)
        {
            if (current == null) return;
            const int steps = 14;
            for (int i = 0; i <= steps; i++)
            {
                Vector3 point = Vector3.Lerp(from, to, (float)i / steps) + Around(0.16f);
                current.Add(point, Vector3.zero, ColorOf(Element.Lightning), 0.42f, -0.8f, 0.2f, 0f, 0f);
                current.Add(point, Vector3.zero, new Color(1f, 1f, 1f, 0.9f), 0.13f, -0.2f, 0.14f, 0f, 0f);
            }
        }

        /// <summary>Poeira levantada por pancada, passo pesado ou inimigo saindo do chão.</summary>
        public static void Dust(Vector3 position, float radius, int count)
        {
            if (current == null) return;
            for (int i = 0; i < count; i++)
            {
                float angle = Random.Range(0f, 6.28f);
                Vector3 out_ = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                current.Add(position + out_ * (radius * Random.Range(0.2f, 0.9f)) + Vector3.up * 0.2f, out_ * Random.Range(0.4f, 1.8f) + Vector3.up * Random.Range(0.2f, 0.9f),
                    new Color(0.055f, 0.045f, 0.036f, 0.35f), Random.Range(0.6f, 1.2f), 1.1f, Random.Range(0.6f, 1.3f), 0f, 0.9f);
            }
        }

        void LateUpdate()
        {
            float step = Time.deltaTime;
            Mist(step);
            Vector3 right = lens.transform.rotation * Vector3.right;
            Vector3 up = lens.transform.rotation * Vector3.up;
            Vector3 eye = lens.transform.position;
            for (int i = 0; i < Max; i++)
            {
                Particle p = particles[i];
                int v = i * 4;
                p.Age += step;
                if (p.Life <= 0f || p.Age >= p.Life)
                {
                    p.Life = 0f;
                    particles[i] = p;
                    vertices[v] = vertices[v + 1] = vertices[v + 2] = vertices[v + 3] = Vector3.zero;
                    continue;
                }
                p.Velocity += Vector3.down * (p.Gravity * step);
                p.Position += p.Velocity * step;
                if (p.Gravity > 0f && p.Position.y < 0.04f) p.Velocity = Vector3.zero;
                p.Size = Mathf.Max(0.01f, p.Size + p.Grow * step);
                particles[i] = p;

                float cos = Mathf.Cos(p.Spin) * p.Size * 0.5f, sin = Mathf.Sin(p.Spin) * p.Size * 0.5f;
                Vector3 sideways = p.Flat ? Vector3.right : right;
                Vector3 upward = p.Flat ? Vector3.forward : up;
                Vector3 a = sideways * cos + upward * sin;
                Vector3 b = upward * cos - sideways * sin;
                vertices[v] = p.Position - a - b;
                vertices[v + 1] = p.Position - a + b;
                vertices[v + 2] = p.Position + a + b;
                vertices[v + 3] = p.Position + a - b;
                if (!p.Flat && p.Size > 1f && p.Life < 3f)
                {
                    // Clarões grandes afundariam no chão e apareceriam cortados: chegam mais perto da câmera, com o mesmo tamanho na tela.
                    float near = 1f - Mathf.Min(0.5f, 0.7f * p.Size / Vector3.Distance(eye, p.Position));
                    for (int c = 0; c < 4; c++) vertices[v + c] = eye + (vertices[v + c] - eye) * near;
                }

                float t = p.Age / p.Life;
                Color color = p.Color;
                color.a *= Mathf.Clamp01(t * (p.Flat ? 60f : 8f)) * Mathf.Clamp01((1f - t) * (p.Flat ? 5f : 2f));
                colors[v] = colors[v + 1] = colors[v + 2] = colors[v + 3] = color;
                for (int c = 0; c < 4; c++) uvs[v + c] = new Vector3(uvs[v + c].x, uvs[v + c].y, p.Cover);
            }
            mesh.vertices = vertices;
            mesh.colors = colors;
            mesh.SetUVs(0, uvs);
        }

        /// <summary>Névoa rasteira perto do que a câmera mostra.</summary>
        void Mist(float step)
        {
            if (Embers || Snow)
            {
                weather += step * (Snow ? 26f : 12f);
                while (weather > 1f)
                {
                    weather -= 1f;
                    Vector3 around = lens.transform.position + lens.transform.forward * 15f;
                    around += new Vector3(Random.Range(-13f, 13f), 0f, Random.Range(-13f, 13f));
                    around.y = Snow ? Random.Range(4f, 8f) : 0.1f;
                    if (Snow) Add(around, new Vector3(-0.5f, -1.5f, 0.2f) + Around(0.3f), new Color(0.6f, 0.68f, 0.8f, 0.8f), Random.Range(0.05f, 0.10f), 0f, 5f, 0f, 0.4f);
                    else Add(around, new Vector3(0.3f, Random.Range(0.8f, 2f), 0f) + Around(0.4f), new Color(1.4f, 0.42f, 0.08f, 0.9f), Random.Range(0.04f, 0.09f), 0f, Random.Range(2f, 4f), -0.1f, 0f);
                }
            }
            mistTimer -= step;
            if (mistTimer > 0f) return;
            mistTimer = 0.55f;
            Vector3 center = lens.transform.position + lens.transform.forward * 20f;
            Vector3 position = new Vector3(center.x + Random.Range(-14f, 14f), Random.Range(0.5f, 1.1f), center.z + Random.Range(-14f, 14f));
            Add(position, new Vector3(Random.Range(-0.3f, 0.3f), 0f, Random.Range(-0.3f, 0.3f)), MistColor, Random.Range(5f, 8f), 0.2f, 9f, 0f, 0.25f);
        }

        /// <summary>Luz macia no chão, sem contorno.</summary>
        public static GameObject Pool(string name, Transform parent, float radius, Color color)
        {
            return Rings(name, parent, radius, color, new[] { 0f, 0.35f, 0.7f, 1f }, new[] { 1f, 0.55f, 0.14f, 0f }, 0f);
        }

        /// <summary>Feixe de luz de pé, que se desfaz nas beiradas e no alto. Três lâminas cruzadas, para valer de qualquer lado.</summary>
        public static GameObject Beam(string name, Transform parent, float height, float width, Color color)
        {
            const int blades = 3, rows = 5;
            Vector3[] points = new Vector3[blades * rows * 3];
            Color[] tints = new Color[points.Length];
            List<int> triangles = new List<int>();
            for (int i = 0; i < blades; i++)
            {
                float angle = i * Mathf.PI / blades;
                Vector3 side = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle)) * (width * 0.5f);
                for (int j = 0; j < rows; j++)
                {
                    float t = j / (rows - 1f);
                    float fade = j == 0 ? 0.25f : (1f - t) * (1f - t); // fraco embaixo, para não apagar o item
                    for (int k = 0; k < 3; k++)
                    {
                        int at = (i * rows + j) * 3 + k;
                        points[at] = Vector3.up * (height * t) + side * ((k - 1) * (1f - 0.5f * t));
                        tints[at] = new Color(color.r, color.g, color.b, k == 1 ? color.a * fade : 0f);
                        if (j == rows - 1 || k == 2) continue;
                        triangles.AddRange(new[] { at, at + 3, at + 4, at, at + 4, at + 1 });
                    }
                }
            }
            return Flat(name, parent, points, tints, triangles.ToArray(), 0f);
        }

        /// <summary>Círculo no chão: borda viva, que se apaga para fora, e fundo quase limpo para não esconder a luta.</summary>
        public static GameObject Disc(string name, Transform parent, float radius, Color color)
        {
            return Rings(name, parent, radius, color, new[] { 0f, 0.80f, 0.94f, 0.98f, 1f, 1.03f }, new[] { 0.03f, 0.05f, 0.14f, 0.70f, 1f, 0f }, 0.35f);
        }

        static GameObject Rings(string name, Transform parent, float radius, Color color, float[] at, float[] strength, float cover)
        {
            const int sides = 56;
            int rows = at.Length;
            Vector3[] points = new Vector3[sides * rows];
            Color[] tints = new Color[points.Length];
            int[] triangles = new int[sides * (rows - 1) * 6];
            for (int i = 0; i < sides; i++)
            {
                float angle = i * 6.2832f / sides;
                Vector3 direction = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle));
                int next = (i + 1) % sides;
                for (int j = 0; j < rows; j++)
                {
                    points[i * rows + j] = direction * (radius * at[j]);
                    tints[i * rows + j] = new Color(color.r, color.g, color.b, color.a * strength[j]);
                    if (j == rows - 1) continue;
                    int a = i * rows + j, b = next * rows + j, t = (i * (rows - 1) + j) * 6;
                    triangles[t] = a; triangles[t + 1] = a + 1; triangles[t + 2] = b + 1;
                    triangles[t + 3] = a; triangles[t + 4] = b + 1; triangles[t + 5] = b;
                }
            }
            return Flat(name, parent, points, tints, triangles, cover);
        }

        /// <summary>Rastro da lâmina, em arco. Vai de from a to, em graus.</summary>
        public static GameObject Arc(string name, Transform parent, float inner, float outer, float from, float to, Color color)
        {
            const int steps = 24;
            Vector3[] points = new Vector3[(steps + 1) * 2];
            Color[] tints = new Color[points.Length];
            int[] triangles = new int[steps * 6];
            for (int i = 0; i <= steps; i++)
            {
                float t = (float)i / steps;
                float angle = Mathf.Lerp(from, to, t) * Mathf.Deg2Rad;
                Vector3 direction = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle));
                points[i * 2] = direction * inner;
                points[i * 2 + 1] = direction * outer;
                float strength = t * t * Mathf.Clamp01((1f - t) * 12f);
                tints[i * 2] = new Color(color.r, color.g, color.b, 0f);
                tints[i * 2 + 1] = new Color(color.r, color.g, color.b, color.a * strength);
                if (i == steps) break;
                int a = i * 2, s = i * 6;
                triangles[s] = a; triangles[s + 1] = a + 1; triangles[s + 2] = a + 3;
                triangles[s + 3] = a; triangles[s + 4] = a + 3; triangles[s + 5] = a + 2;
            }
            return Flat(name, parent, points, tints, triangles, 0.1f);
        }

        static GameObject Flat(string name, Transform parent, Vector3[] points, Color[] tints, int[] triangles, float cover)
        {
            List<Vector3> flatUvs = new List<Vector3>();
            for (int i = 0; i < points.Length; i++) flatUvs.Add(new Vector3(0.5f, 0.5f, cover));
            Mesh shape = new Mesh();
            shape.name = name;
            shape.vertices = points;
            shape.colors = tints;
            shape.SetUVs(0, flatUvs);
            shape.triangles = triangles;
            shape.RecalculateBounds();

            GameObject item = new GameObject(name);
            item.transform.SetParent(parent, false);
            item.AddComponent<MeshFilter>().sharedMesh = shape;
            MeshRenderer renderer = item.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = Plain();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            item.AddComponent<OwnedMesh>().Shape = shape;
            return item;
        }
    }

    /// <summary>Libera a malha junto com o objeto, para as hordas não acumularem memória.</summary>
    public class OwnedMesh : MonoBehaviour
    {
        public Mesh Shape;

        void OnDestroy()
        {
            if (Shape != null) Destroy(Shape);
        }
    }

    /// <summary>Labaredas e luz trêmula.</summary>
    public class Fire : MonoBehaviour
    {
        Light glow;
        float strength;
        float size;
        float seed;
        float timer;

        public static void Create(Transform parent, Vector3 position, float size, float range, float intensity, LightShadows shadows)
        {
            GameObject item = new GameObject("Fogo");
            item.transform.SetParent(parent, false);
            item.transform.localPosition = position;
            GameObject lamp = new GameObject("Luz");
            lamp.transform.SetParent(item.transform, false);
            lamp.transform.localPosition = Vector3.up * 0.9f;
            Light light = lamp.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.62f, 0.32f);
            light.range = range;
            light.intensity = intensity;
            light.shadows = shadows;

            Fire fire = item.AddComponent<Fire>();
            fire.glow = light;
            fire.strength = intensity;
            fire.size = size;
            fire.seed = Random.Range(0f, 100f);
        }

        void Update()
        {
            glow.intensity = strength * Mathf.Lerp(0.82f, 1.12f, Mathf.PerlinNoise(seed, Time.time * 4f));
            timer += Time.deltaTime * 30f;
            while (timer > 1f)
            {
                timer -= 1f;
                if (size > 0f) Effects.Flame(transform.position, size);
            }
        }
    }
}
