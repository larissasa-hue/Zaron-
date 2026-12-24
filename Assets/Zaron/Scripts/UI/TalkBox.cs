using UnityEngine;
using UnityEngine.UI;

namespace Zaron
{
    /// <summary>Caixa de diálogo: nome, fala que aparece aos poucos e até quatro respostas. O jogo pausa.</summary>
    public class TalkBox : MonoBehaviour
    {
        const float LettersPerSecond = 52f;

        RectTransform window;
        Text speaker, body;
        readonly Text[] answers = new Text[4];
        Talk talk;
        float shown;
        float nextSyllable;

        public bool IsOpen { get { return window.gameObject.activeSelf; } }

        public void Setup()
        {
            Transform root = Ui.CreateCanvas(gameObject, 12);
            window = Ui.Panel("Conversa", root, new Vector2(0.5f, 0f), new Vector2(0f, 215f), new Vector2(1360f, 400f));
            Vector2 top = new Vector2(0.5f, 1f);
            speaker = Ui.Text("Quem fala", window, 32, top, new Vector2(0f, -36f), new Vector2(1280f, 44f), TextAnchor.UpperLeft);
            speaker.color = Ui.Gold;
            body = Ui.Text("Fala", window, 27, top, new Vector2(0f, -122f), new Vector2(1280f, 120f), TextAnchor.UpperLeft);
            for (int i = 0; i < answers.Length; i++)
            {
                int index = i;
                Vector2 place = new Vector2(i % 2 == 0 ? -325f : 325f, -238f - i / 2 * 84f);
                answers[i] = Ui.AddButton("Resposta", window, top, place, new Vector2(636f, 74f), 24, delegate { Choose(index); });
            }
            window.gameObject.SetActive(false);
        }

        public void Open(Talk line)
        {
            window.gameObject.SetActive(true);
            Ui.Modal = window;
            Time.timeScale = 0f;
            Show(line);
        }

        void Show(Talk line)
        {
            talk = line;
            shown = 0f;
            nextSyllable = 0f;
            speaker.text = line.Speaker;
            body.text = "";
            for (int i = 0; i < answers.Length; i++)
            {
                bool used = i < line.Answers.Count || i == 0;
                answers[i].transform.parent.gameObject.SetActive(used);
                answers[i].text = i < line.Answers.Count ? line.Answers[i].Text : "Continuar";
            }
        }

        public void Choose(int index)
        {
            if (!IsOpen) return;
            // O primeiro toque antes do fim só completa o texto.
            if (shown < talk.Text.Length)
            {
                shown = talk.Text.Length;
                body.text = talk.Text;
                return;
            }
            Talk.Answer answer = index < talk.Answers.Count ? talk.Answers[index] : null;
            if (answer != null && answer.Next != null)
            {
                Show(answer.Next);
                return;
            }
            Close();
            if (answer != null && answer.Do != null) answer.Do();
        }

        void Close()
        {
            window.gameObject.SetActive(false);
            Ui.Modal = null;
            Time.timeScale = 1f;
        }

        void Update()
        {
            if (talk == null || !IsOpen || shown >= talk.Text.Length) return;
            shown = Mathf.Min(talk.Text.Length, shown + LettersPerSecond * Time.unscaledDeltaTime);
            body.text = talk.Text.Substring(0, (int)shown);
            if (shown < nextSyllable) return;
            bool deep = talk.Voice == "g";
            nextSyllable = shown + (deep ? 13f : 6f);
            Sound.PlayAny("fala_" + talk.Voice, deep ? 3 : 4, 0.55f);
        }
    }
}
