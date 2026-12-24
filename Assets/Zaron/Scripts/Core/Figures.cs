using UnityEngine;

namespace Zaron
{
    /// <summary>Bonecos provisórios. Serão trocados pelos modelos 3D.</summary>
    public static class Figures
    {
        public static Transform Hero(Transform root, out Transform weapon)
        {
            Transform figure = Child("Figura", root, Vector3.zero);
            Color cloth = new Color(0.17f, 0.15f, 0.17f);
            Color steel = new Color(0.42f, 0.43f, 0.48f);
            Color cape = new Color(0.36f, 0.06f, 0.07f);

            Shapes.Create(PrimitiveType.Capsule, "Corpo", figure, Vector3.up * 0.95f, new Vector3(0.62f, 0.85f, 0.5f), cloth);
            Shapes.Create(PrimitiveType.Cube, "Peitoral", figure, new Vector3(0f, 1.25f, 0.06f), new Vector3(0.66f, 0.5f, 0.46f), steel);
            Shapes.Create(PrimitiveType.Sphere, "Ombro E", figure, new Vector3(-0.42f, 1.5f, 0f), new Vector3(0.42f, 0.32f, 0.42f), steel);
            Shapes.Create(PrimitiveType.Sphere, "Ombro D", figure, new Vector3(0.42f, 1.5f, 0f), new Vector3(0.42f, 0.32f, 0.42f), steel);
            Shapes.Create(PrimitiveType.Sphere, "Capuz", figure, new Vector3(0f, 1.82f, 0f), new Vector3(0.44f, 0.5f, 0.46f), cape);
            Shapes.CreateGlow(PrimitiveType.Cube, "Olhos", figure, new Vector3(0f, 1.82f, 0.22f), new Vector3(0.2f, 0.04f, 0.04f), new Color(1f, 0.75f, 0.35f));
            GameObject back = Shapes.Create(PrimitiveType.Cube, "Capa", figure, new Vector3(0f, 0.95f, -0.36f), new Vector3(0.72f, 1.3f, 0.06f), cape);
            back.transform.localRotation = Quaternion.Euler(12f, 0f, 0f);

            weapon = Child("Arma", figure, new Vector3(0f, 1.05f, 0f));
            Shapes.Create(PrimitiveType.Cube, "Lâmina", weapon, new Vector3(0.42f, 0f, 1.25f), new Vector3(0.2f, 0.06f, 1.5f), new Color(0.62f, 0.64f, 0.70f));
            Shapes.CreateGlow(PrimitiveType.Cube, "Runa", weapon, new Vector3(0.42f, 0.04f, 1.2f), new Vector3(0.05f, 0.03f, 1.1f), new Color(1f, 0.42f, 0.1f));
            Shapes.Create(PrimitiveType.Cube, "Guarda", weapon, new Vector3(0.42f, 0f, 0.48f), new Vector3(0.5f, 0.1f, 0.1f), steel);
            weapon.localRotation = Quaternion.Euler(20f, 25f, 0f);
            return figure;
        }

        public static Transform Enemy(EnemyKind kind, Transform root, out Renderer skin)
        {
            Transform figure = Child("Figura", root, Vector3.zero);
            Color bone = new Color(0.55f, 0.50f, 0.42f);

            GameObject body = Shapes.Create(PrimitiveType.Capsule, "Corpo", figure, new Vector3(0f, 0.85f, 0f), new Vector3(0.62f, 0.8f, 0.5f), kind.Skin);
            body.transform.localRotation = Quaternion.Euler(14f, 0f, 0f);
            skin = body.GetComponent<Renderer>();
            Shapes.Create(PrimitiveType.Sphere, "Cabeça", figure, new Vector3(0f, 1.6f, 0.26f), new Vector3(0.36f, 0.42f, 0.4f), bone);
            Shapes.CreateGlow(PrimitiveType.Cube, "Olhos", figure, new Vector3(0f, 1.64f, 0.45f), new Vector3(0.22f, 0.05f, 0.05f), kind.Eyes);
            Limb(figure, "Braço E", new Vector3(-0.42f, 1.0f, 0.3f), kind.Skin);
            Limb(figure, "Braço D", new Vector3(0.42f, 1.0f, 0.3f), kind.Skin);

            if (kind.SlamRadius > 0f)
            {
                Shapes.Create(PrimitiveType.Cube, "Canga", figure, new Vector3(0f, 1.42f, -0.05f), new Vector3(1.35f, 0.16f, 0.2f), new Color(0.22f, 0.15f, 0.10f));
                Shapes.Create(PrimitiveType.Cylinder, "Martelo", figure, new Vector3(0.45f, 0.75f, 0.75f), new Vector3(0.4f, 0.28f, 0.4f), new Color(0.26f, 0.26f, 0.30f));
            }
            if (kind.Boss) // auréola quebrada: um deus que caiu
            {
                for (int i = 0; i < 9; i++)
                {
                    if (i == 2 || i == 6) continue;
                    Quaternion turn = Quaternion.Euler(0f, 0f, i * 40f);
                    GameObject piece = Shapes.CreateGlow(PrimitiveType.Cube, "Auréola", figure,
                        new Vector3(0f, 1.7f, -0.15f) + turn * Vector3.up * 0.62f, new Vector3(0.34f, 0.07f, 0.07f), kind.Eyes);
                    piece.transform.localRotation = turn;
                }
            }
            return figure;
        }

        static void Limb(Transform figure, string name, Vector3 position, Color color)
        {
            GameObject arm = Shapes.Create(PrimitiveType.Capsule, name, figure, position, new Vector3(0.17f, 0.42f, 0.17f), color);
            arm.transform.localRotation = Quaternion.Euler(-50f, 0f, 0f);
        }

        static Transform Child(string name, Transform parent, Vector3 position)
        {
            Transform child = new GameObject(name).transform;
            child.SetParent(parent, false);
            child.localPosition = position;
            return child;
        }
    }
}
