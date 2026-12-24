// Os estáticos deste arquivo se refazem sozinhos ao iniciar o jogo.
#pragma warning disable UAL0010, UAL0013
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace Zaron
{
    /// <summary>
    /// Carrega os modelos de Resources/Zaron/Modelos, feitos por Tools/Arte/modelos.py.
    /// Cada modelo é lido uma vez e reaproveitado.
    /// </summary>
    public static class Models
    {
        public class Bone
        {
            public string Name;
            public int Parent;
            public Vector3 Position;
        }

        class Model
        {
            public Mesh Mesh;
            public Bone[] Bones;
            public Material[] Materials;
        }

        static readonly Dictionary<string, Model> models = new Dictionary<string, Model>();
        static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();

        /// <summary>Peça sem animação: cenário ou item no chão.</summary>
        public static GameObject Create(string name, Transform parent, Vector3 position, float yaw = 0f, float scale = 1f)
        {
            Model model = Load(name);
            GameObject item = new GameObject(name);
            item.transform.SetParent(parent, false);
            item.transform.localPosition = position;
            item.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            item.transform.localScale = Vector3.one * scale;
            item.AddComponent<MeshFilter>().sharedMesh = model.Mesh;
            item.AddComponent<MeshRenderer>().sharedMaterials = model.Materials;
            return item;
        }

        /// <summary>Personagem com esqueleto, pronto para o Rig animar.</summary>
        public static Rig CreateRig(string name, Transform parent, RigStyle style)
        {
            Model model = Load(name);
            GameObject figure = new GameObject("Figura");
            figure.transform.SetParent(parent, false);

            Transform[] bones = new Transform[model.Bones.Length];
            for (int i = 0; i < bones.Length; i++)
            {
                Bone bone = model.Bones[i];
                bones[i] = new GameObject(bone.Name).transform;
                bones[i].SetParent(bone.Parent < 0 ? figure.transform : bones[bone.Parent], false);
                bones[i].localPosition = bone.Parent < 0 ? bone.Position : bone.Position - model.Bones[bone.Parent].Position;
            }

            SkinnedMeshRenderer skin = figure.AddComponent<SkinnedMeshRenderer>();
            skin.sharedMesh = model.Mesh;
            skin.sharedMaterials = model.Materials;
            skin.bones = bones;
            skin.rootBone = figure.transform;
            skin.localBounds = new Bounds(Vector3.up * 1.2f, Vector3.one * 6.6f);

            Rig rig = figure.AddComponent<Rig>();
            rig.Setup(bones, skin, style);
            if (style == RigStyle.Dragon) rig.SetWings("AsaDragao");
            if (Exists("Arma" + name)) rig.SetWeapon("Arma" + name);
            return rig;
        }

        static bool Exists(string name)
        {
            return Resources.Load<TextAsset>("Zaron/Modelos/" + name) != null;
        }

        static Model Load(string name)
        {
            Model model;
            if (models.TryGetValue(name, out model) && model.Mesh != null && model.Materials[0] != null) return model;
            TextAsset file = Resources.Load<TextAsset>("Zaron/Modelos/" + name);
            if (file == null) throw new FileNotFoundException("Modelo não encontrado: " + name);
            using (BinaryReader reader = new BinaryReader(new MemoryStream(file.bytes))) model = Read(reader, name);
            models[name] = model;
            return model;
        }

        static Model Read(BinaryReader reader, string name)
        {
            reader.ReadInt32(); // marca do formato: ZMSH
            Model model = new Model();
            model.Bones = new Bone[reader.ReadInt32()];
            for (int i = 0; i < model.Bones.Length; i++)
            {
                model.Bones[i] = new Bone { Name = ReadName(reader), Parent = reader.ReadInt32(), Position = ReadVector(reader) };
            }

            List<Vector3> vertices = new List<Vector3>();
            List<Vector3> normals = new List<Vector3>();
            List<Vector2> uvs = new List<Vector2>();
            List<Color32> colors = new List<Color32>();
            List<BoneWeight> weights = new List<BoneWeight>();
            int[][] triangles = new int[reader.ReadInt32()][];
            model.Materials = new Material[triangles.Length];

            for (int part = 0; part < triangles.Length; part++)
            {
                model.Materials[part] = MaterialFor(ReadName(reader));
                int count = reader.ReadInt32();
                int indexCount = reader.ReadInt32();
                int start = vertices.Count;
                for (int i = 0; i < count; i++) vertices.Add(ReadVector(reader));
                for (int i = 0; i < count; i++) normals.Add(ReadVector(reader));
                for (int i = 0; i < count; i++) uvs.Add(new Vector2(reader.ReadSingle(), reader.ReadSingle()));
                for (int i = 0; i < count; i++) colors.Add(new Color32(reader.ReadByte(), reader.ReadByte(), reader.ReadByte(), reader.ReadByte()));
                byte[] joints = reader.ReadBytes(count * 2);
                for (int i = 0; i < count; i++)
                {
                    float weight = reader.ReadSingle();
                    weights.Add(new BoneWeight { boneIndex0 = joints[i * 2], boneIndex1 = joints[i * 2 + 1], weight0 = weight, weight1 = 1f - weight });
                }
                triangles[part] = new int[indexCount];
                for (int i = 0; i < indexCount; i++) triangles[part][i] = start + reader.ReadInt32();
            }

            Mesh mesh = new Mesh();
            mesh.name = name;
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetColors(colors);
            mesh.subMeshCount = triangles.Length;
            for (int i = 0; i < triangles.Length; i++) mesh.SetTriangles(triangles[i], i);
            if (model.Bones.Length > 0)
            {
                mesh.boneWeights = weights.ToArray();
                Matrix4x4[] rest = new Matrix4x4[model.Bones.Length];
                for (int i = 0; i < rest.Length; i++) rest[i] = Matrix4x4.Translate(model.Bones[i].Position * -1f);
                mesh.bindposes = rest;
            }
            mesh.RecalculateBounds();
            mesh.RecalculateTangents(); // o relevo depende das tangentes
            model.Mesh = mesh;
            return model;
        }

        static Material MaterialFor(string name)
        {
            Material material;
            if (materials.TryGetValue(name, out material) && material != null) return material;
            material = new Material(Resources.Load<Shader>("Zaron/Superficie"));
            material.name = name;
            material.SetTexture("_MainTex", Resources.Load<Texture2D>("Zaron/Texturas/" + name + "_cor"));
            material.SetTexture("_BumpMap", Resources.Load<Texture2D>("Zaron/Texturas/" + name + "_relevo"));
            material.SetTexture("_MaskMap", Resources.Load<Texture2D>("Zaron/Texturas/" + name + "_mascara"));
            materials[name] = material;
            return material;
        }

        static string ReadName(BinaryReader reader)
        {
            return Encoding.ASCII.GetString(reader.ReadBytes(reader.ReadByte()));
        }

        static Vector3 ReadVector(BinaryReader reader)
        {
            return new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
        }
    }
}
