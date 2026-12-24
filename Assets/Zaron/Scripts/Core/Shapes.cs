using UnityEngine;

namespace Zaron
{
    /// <summary>Formas simples usadas enquanto não existem modelos 3D.</summary>
    public static class Shapes
    {
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor"); // URP
        static readonly int MainColor = Shader.PropertyToID("_Color");     // Built-in

        public static GameObject Create(PrimitiveType type, string name, Transform parent,
            Vector3 localPosition, Vector3 scale, Color color, bool solid)
        {
            GameObject shape = GameObject.CreatePrimitive(type);
            shape.name = name;
            shape.transform.SetParent(parent, false);
            shape.transform.localPosition = localPosition;
            shape.transform.localScale = scale;
            Paint(shape.GetComponent<Renderer>(), color);

            if (!solid)
            {
                Collider collider = shape.GetComponent<Collider>();
                collider.enabled = false; // Destroy só age no fim do quadro
                Object.Destroy(collider);
            }
            return shape;
        }

        public static void Paint(Renderer renderer, Color color)
        {
            Material material = renderer.material;
            if (material.HasProperty(BaseColor)) material.SetColor(BaseColor, color);
            if (material.HasProperty(MainColor)) material.SetColor(MainColor, color);
        }
    }
}
