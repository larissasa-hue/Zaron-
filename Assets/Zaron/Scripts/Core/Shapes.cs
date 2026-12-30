// Os estáticos deste arquivo se refazem sozinhos ao iniciar o jogo.
#pragma warning disable UAL0010, UAL0013
using System.Collections.Generic;
using UnityEngine;

namespace Zaron
{
    /// <summary>Formas simples que brilham no escuro: barras de vida e feixes de loot.</summary>
    public static class Shapes
    {
        static readonly int MainColor = Shader.PropertyToID("_Color");

        // Um material por cor, compartilhado: ondas infinitas não acumulam materiais.
        static readonly Dictionary<Color, Material> materials = new Dictionary<Color, Material>();

        public static GameObject CreateGlow(PrimitiveType type, string name, Transform parent,
            Vector3 position, Vector3 scale, Color color)
        {
            GameObject shape = GameObject.CreatePrimitive(type);
            shape.name = name;
            shape.transform.SetParent(parent, false);
            shape.transform.localPosition = position;
            shape.transform.localScale = scale;

            Collider collider = shape.GetComponent<Collider>();
            collider.enabled = false; // Destroy só age no fim do quadro
            Object.Destroy(collider);

            Material material;
            if (!materials.TryGetValue(color, out material) || material == null)
            {
                material = new Material(Shader.Find("Sprites/Default"));
                material.SetColor(MainColor, color);
                materials[color] = material;
            }
            Renderer renderer = shape.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return shape;
        }
    }
}
