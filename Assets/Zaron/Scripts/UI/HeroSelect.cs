using System;
using UnityEngine;
using UnityEngine.UI;

namespace Zaron
{
    /// <summary>Tela inicial: as classes lado a lado, com descrição, versão e botão de começar.</summary>
    public class HeroSelect : MonoBehaviour
    {
        const float Spacing = 1.75f;

        Action<HeroClass, bool> chosen;
        Rig[] figures;
        Transform line;
        Vector3 center, right, front;
        Text title, text, skills, version;
        Text[] names;
        Light spot;
        int selected;
        bool female;

        public void Setup(IsoCamera view, Action<HeroClass, bool> onChosen)
        {
            chosen = onChosen;
            // Fila virada para a câmera, com o portal e as casas ao fundo.
            center = new Vector3(-1.6f, 0f, 1.2f);
            Quaternion facing = Quaternion.Euler(0f, 45f, 0f);
            right = facing * Vector3.right;
            front = facing * Vector3.back;
            view.Frame(center + front * 7.8f + Vector3.up * 1.75f, center + Vector3.up * 1.02f);

            line = new GameObject("Fila").transform;
            figures = new Rig[HeroClass.All.Length];
            for (int i = 0; i < figures.Length; i++) CreateFigure(i);

            spot = new GameObject("Foco").AddComponent<Light>();
            spot.type = LightType.Point;
            spot.color = new Color(1f, 0.84f, 0.62f);
            spot.range = 8f;
            spot.intensity = 2.6f;
            spot.renderMode = LightRenderMode.ForcePixel;

            BuildInterface();
            Select(0);
        }

        void CreateFigure(int index)
        {
            if (figures[index] != null) Destroy(figures[index].transform.parent.gameObject);
            HeroClass hero = HeroClass.All[index];
            GameObject holder = new GameObject(hero.Name);
            holder.transform.SetParent(line, false);
            holder.transform.localRotation = Quaternion.Euler(0f, 225f, 0f);
            holder.transform.localPosition = Spot(index);
            figures[index] = Models.CreateRig(female && hero.FemaleModel != null ? hero.FemaleModel : hero.Model, holder.transform, hero.Style);
        }

        Vector3 Spot(int index)
        {
            float side = (index - (HeroClass.All.Length - 1) * 0.5f) * Spacing;
            return center + right * side + front * (index == selected ? 1f : 0f);
        }

        void BuildInterface()
        {
            Transform root = Ui.CreateCanvas(gameObject, 5);
            Ui.Modal = root;
            Vector2 top = new Vector2(0.5f, 1f), bottom = new Vector2(0.5f, 0f);
            Ui.Stretch(Ui.Image("Vinheta", root, new Color(0f, 0f, 0f, 0.8f), Ui.Edges).rectTransform);

            Text logo = Ui.Text("ZARON", root, 84, top, new Vector2(0f, -66f), new Vector2(900f, 100f), TextAnchor.MiddleCenter);
            logo.text = "ZARON";
            logo.color = Ui.Gold;
            Ui.Text("Subtítulo", root, 26, top, new Vector2(0f, -124f), new Vector2(900f, 40f), TextAnchor.MiddleCenter).text = "ESCOLHA SEU PERSONAGEM";

            RectTransform panel = Ui.Panel("Ficha", root, bottom, new Vector2(0f, 158f), new Vector2(1240f, 284f));
            Vector2 left = new Vector2(0f, 1f);
            title = Ui.Text("Nome", panel, 38, left, new Vector2(420f, -36f), new Vector2(790f, 46f), TextAnchor.UpperLeft);
            title.color = Ui.Gold;
            text = Ui.Text("Descrição", panel, 22, left, new Vector2(420f, -92f), new Vector2(790f, 56f), TextAnchor.UpperLeft);
            skills = Ui.Text("Habilidades", panel, 21, left, new Vector2(420f, -164f), new Vector2(790f, 84f), TextAnchor.UpperLeft);
            skills.color = new Color(0.78f, 0.74f, 0.66f);

            names = new Text[HeroClass.All.Length];
            for (int i = 0; i < names.Length; i++)
            {
                int index = i;
                names[i] = Ui.AddButton(HeroClass.All[i].Name, panel, new Vector2(0f, 0f), new Vector2(118f + i * 204f, 36f), new Vector2(196f, 50f), 21, delegate { Select(index); });
            }
            version = Ui.AddButton("", panel, new Vector2(1f, 0.5f), new Vector2(-190f, 78f), new Vector2(330f, 62f), 23, ToggleVersion);
            Ui.AddButton("COMEÇAR", panel, new Vector2(1f, 0.5f), new Vector2(-190f, -36f), new Vector2(330f, 110f), 36, Confirm);
        }

        public void Select(int index)
        {
            selected = index;
            HeroClass hero = HeroClass.All[index];
            if (female && hero.FemaleModel == null) female = false;
            string[] titles = hero.TitlesFor(female);
            title.text = hero.Name;
            text.text = hero.Description;
            skills.text = hero.SkillName + ": " + hero.SkillText + "  " + hero.PowerName + ": " + hero.PowerText + "\n" + hero.Passive + "\nEvolução: " + string.Join(" > ", titles);
            version.transform.parent.gameObject.SetActive(hero.FemaleModel != null);
            version.text = female ? "VERSÃO: FEMININA" : "VERSÃO: MASCULINA";
            for (int i = 0; i < names.Length; i++) names[i].color = i == index ? Ui.Gold : Ui.Dim;
        }

        public void ToggleVersion()
        {
            if (HeroClass.All[selected].FemaleModel == null) return;
            female = !female;
            CreateFigure(selected);
            Select(selected);
        }

        public void Confirm()
        {
            Ui.Modal = null;
            HeroClass hero = HeroClass.All[selected];
            Destroy(line.gameObject);
            Destroy(spot.gameObject);
            Destroy(gameObject);
            chosen(hero, female && hero.FemaleModel != null);
        }

        void Update()
        {
            for (int i = 0; i < figures.Length; i++)
            {
                Transform holder = figures[i].transform.parent;
                Vector3 target = Spot(i);
                Vector3 gap = target - holder.localPosition;
                holder.localPosition += gap * Mathf.Clamp01(Time.deltaTime * 4f);
                figures[i].Speed = gap.magnitude > 0.08f ? 1.2f : 0f;
            }
            spot.transform.position = Vector3.Lerp(spot.transform.position, Spot(selected) + front * 1.9f + Vector3.up * 2.5f, Mathf.Clamp01(Time.deltaTime * 5f));
        }
    }
}
