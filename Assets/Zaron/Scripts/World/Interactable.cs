// Os estáticos deste arquivo se refazem sozinhos ao iniciar o jogo.
#pragma warning disable UAL0010, UAL0013
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Zaron
{
    /// <summary>Morador, portal ou círculo ritual: mostra um botão quando o jogador chega perto.</summary>
    public class Interactable : MonoBehaviour
    {
        static readonly List<Interactable> all = new List<Interactable>();

        public string Label { get; private set; }
        public Action Use { get; private set; }
        float range;

        public static Interactable Place(Transform parent, Vector3 position, float range, string label, Action use)
        {
            GameObject item = new GameObject("Uso: " + label);
            item.transform.SetParent(parent, false);
            item.transform.localPosition = position;
            Interactable spot = item.AddComponent<Interactable>();
            spot.range = range;
            spot.Label = label;
            spot.Use = use;
            return spot;
        }

        void OnEnable() { all.Add(this); }
        void OnDisable() { all.Remove(this); }

        public static Interactable Near(Vector3 position)
        {
            Interactable best = null;
            float closest = float.MaxValue;
            foreach (Interactable spot in all)
            {
                Vector3 offset = spot.transform.position - position;
                offset.y = 0f;
                if (offset.magnitude > spot.range || offset.magnitude >= closest) continue;
                closest = offset.magnitude;
                best = spot;
            }
            return best;
        }
    }
}
