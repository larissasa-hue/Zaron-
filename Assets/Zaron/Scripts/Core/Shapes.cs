using System.Collections.Generic;
using UnityEngine;

namespace Zaron
{
    /// <summary>Formas simples usadas enquanto não existem modelos 3D.</summary>
    public static class Shapes
    {
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor"); // URP
        static readonly int MainColor = Shader.PropertyToID("_Color");     // Built-in

        // Um material por cor, compartilhado: ondas infinitas não acumulam materiais.
        static readonly Dictionary<Color, Material> lit = new Dictionary<Color, Material>();
        static readonly Dictionary<Color, Material> glow = new Dictionary<Color, Material>();
        static Material litBase;

        /// <summary>Forma iluminada pelas luzes da cena.</summary>
        public static GameObject Create(PrimitiveType type, string name, Transform parent,
            Vector3 position, Vector3 scale, Color color, bool solid = false)
        {
            GameObject shape = GameObject.CreatePrimitive(type);
            shape.name = name;
            shape.transform.SetParent(parent, false);
            shape.transform.localPosition = position;
            shape.transform.localScale = scale;

            Renderer renderer = shape.GetComponent<Renderer>();
            if (litBase == null) litBase = renderer.sharedMaterial;
            Paint(renderer, color);

            if (!solid)
            {
                Collider collider = shape.GetComponent<Collider>();
                collider.enabled = false; // Destroy só age no fim do quadro
                Object.Destroy(collider);
            }
            return shape;
        }

        /// <summary>Forma que brilha no escuro (olhos, fogo, avisos no chão).</summary>
        public static GameObject CreateGlow(PrimitiveType type, string name, Transform parent,
            Vector3 position, Vector3 scale, Color color)
        {
            GameObject shape = Create(type, name, parent, position, scale, Color.black);
            Renderer renderer = shape.GetComponent<Renderer>();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            Material material;
            if (!glow.TryGetValue(color, out material) || material == null)
            {
                Shader unlit = Shader.Find("Sprites/Default");
                material = unlit != null ? new Material(unlit) : new Material(litBase);
                SetColor(material, color);
                glow[color] = material;
            }
            renderer.sharedMaterial = material;
            return shape;
        }

        public static void Paint(Renderer renderer, Color color)
        {
            Material material;
            if (!lit.TryGetValue(color, out material) || material == null)
            {
                material = new Material(litBase);
                SetColor(material, color);
                lit[color] = material;
            }
            renderer.sharedMaterial = material;
        }

        static void SetColor(Material material, Color color)
        {
            if (material.HasProperty(BaseColor)) material.SetColor(BaseColor, color);
            if (material.HasProperty(MainColor)) material.SetColor(MainColor, color);
        }
    }
}
