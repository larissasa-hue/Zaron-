using System;
using System.Collections.Generic;

namespace Zaron
{
    /// <summary>Uma fala com as respostas possíveis. Sem respostas, o jogador só pode seguir em frente.</summary>
    public class Talk
    {
        public class Answer
        {
            public string Text;
            public Talk Next;
            public Action Do;
        }

        public readonly string Speaker;
        public readonly string Text;
        /// <summary>m, f ou g (grave, dos chefes). É o murmúrio que se ouve enquanto o texto aparece.</summary>
        public readonly string Voice;
        public readonly List<Answer> Answers = new List<Answer>();

        public Talk(string speaker, string voice, string text)
        {
            Speaker = speaker;
            Voice = voice;
            Text = text;
        }

        /// <summary>Resposta que leva a outra fala.</summary>
        public Talk Ask(string text, Talk next)
        {
            Answers.Add(new Answer { Text = text, Next = next });
            return this;
        }

        /// <summary>Resposta que fecha a conversa e faz algo.</summary>
        public Talk Do(string text, Action action)
        {
            Answers.Add(new Answer { Text = text, Do = action });
            return this;
        }
    }
}
