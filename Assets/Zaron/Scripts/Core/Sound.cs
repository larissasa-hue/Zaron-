// Os estáticos deste arquivo se refazem sozinhos ao iniciar o jogo.
#pragma warning disable UAL0010, UAL0013
using System.Collections.Generic;
using UnityEngine;

namespace Zaron
{
    /// <summary>
    /// Toca os sons de Resources/Zaron/Sons, feitos por Tools/Arte/sons.py.
    /// Sons do mundo ficam mais baixos com a distância e vêm do lado certo.
    /// </summary>
    public class Sound : MonoBehaviour
    {
        const int Voices = 18;
        const float MusicVolume = 0.42f;
        const float AmbienceVolume = 0.55f;

        static Sound box;
        static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        static readonly Dictionary<string, float> lastPlayed = new Dictionary<string, float>();

        /// <summary>0 = tudo, 1 = sem música, 2 = mudo.</summary>
        public static int Mode { get; private set; }

        readonly AudioSource[] effects = new AudioSource[Voices];
        /// <summary>Duas músicas para passar de uma à outra aos poucos.</summary>
        readonly AudioSource[] music = new AudioSource[2];
        AudioSource ambience;
        Transform listener;
        int nextEffect, activeMusic;
        string musicName = "", ambienceName = "";

        public static void Create(Transform camera)
        {
            lastPlayed.Clear();
            Mode = PlayerPrefs.GetInt("zaron.som", 0);
            box = new GameObject("Som").AddComponent<Sound>();
            box.listener = camera;
            for (int i = 0; i < Voices; i++) box.effects[i] = box.Source(false);
            for (int i = 0; i < 2; i++) box.music[i] = box.Source(true);
            box.ambience = box.Source(true);
        }

        AudioSource Source(bool loop)
        {
            AudioSource source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            source.spatialBlend = 0f;
            source.volume = 0f;
            return source;
        }

        public static void NextMode()
        {
            Mode = (Mode + 1) % 3;
            PlayerPrefs.SetInt("zaron.som", Mode);
        }

        /// <summary>Som da tela ou do próprio jogador.</summary>
        public static void Play(string name, float volume = 1f)
        {
            if (box != null) box.Emit(name, volume, 0f);
        }

        /// <summary>Sorteia entre nome1, nome2, nome3...</summary>
        public static void PlayAny(string name, int count, float volume = 1f)
        {
            Play(name + Random.Range(1, count + 1), volume);
        }

        /// <summary>Som que nasce em um ponto do mundo.</summary>
        public static void PlayAt(string name, Vector3 position, float volume = 1f)
        {
            if (box == null || box.listener == null) return;
            // A câmera fica a uns 15 metros do jogador; só o que passa disso conta como longe.
            Vector3 offset = position - box.listener.position;
            float far = Mathf.Max(0f, offset.magnitude - 15f);
            float side = Vector3.Dot(offset, box.listener.right);
            box.Emit(name, volume / (1f + far * 0.12f), Mathf.Clamp(side / 14f, -0.8f, 0.8f));
        }

        public static void PlayAnyAt(string name, int count, Vector3 position, float volume = 1f)
        {
            PlayAt(name + Random.Range(1, count + 1), position, volume);
        }

        public static void Music(string name)
        {
            if (box == null || box.musicName == name) return;
            box.musicName = name;
            box.activeMusic = 1 - box.activeMusic;
            AudioSource next = box.music[box.activeMusic];
            next.clip = Clip(name);
            next.volume = 0f;
            if (next.clip != null) next.Play();
        }

        public static void Ambience(string name)
        {
            if (box == null || box.ambienceName == name) return;
            box.ambienceName = name;
            box.ambience.clip = Clip(name);
            if (box.ambience.clip != null) box.ambience.Play();
        }

        void Emit(string name, float volume, float side)
        {
            if (Mode == 2) return;
            float last;
            // O mesmo som várias vezes no mesmo instante vira barulho.
            if (lastPlayed.TryGetValue(name, out last) && Time.unscaledTime - last < 0.05f) return;
            AudioClip clip = Clip(name);
            if (clip == null) return;
            lastPlayed[name] = Time.unscaledTime;
            AudioSource source = effects[nextEffect];
            nextEffect = (nextEffect + 1) % Voices;
            source.clip = clip;
            source.volume = Mathf.Clamp01(volume);
            source.panStereo = side;
            source.pitch = Random.Range(0.94f, 1.06f);
            source.Play();
        }

        static AudioClip Clip(string name)
        {
            AudioClip clip;
            if (clips.TryGetValue(name, out clip) && clip != null) return clip;
            clip = Resources.Load<AudioClip>("Zaron/Sons/" + name);
            if (clip != null) clips[name] = clip;
            return clip;
        }

        void Update()
        {
            float step = Time.unscaledDeltaTime * 0.45f;
            for (int i = 0; i < 2; i++)
            {
                float goal = i == activeMusic && Mode == 0 ? MusicVolume : 0f;
                music[i].volume = Mathf.MoveTowards(music[i].volume, goal, step);
            }
            ambience.volume = Mathf.MoveTowards(ambience.volume, Mode == 2 ? 0f : AmbienceVolume, step);
        }
    }
}
