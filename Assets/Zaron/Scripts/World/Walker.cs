using UnityEngine;

namespace Zaron
{
    /// <summary>Morador que passeia entre dois pontos e para de vez em quando.</summary>
    public class Walker : MonoBehaviour
    {
        const float Pace = 1.25f;

        Rig rig;
        Vector3 from, to;
        float wait;

        public static void Place(Transform world, string model, Color tint, Vector3 from, Vector3 to)
        {
            GameObject item = new GameObject("Passante");
            item.transform.SetParent(world, false);
            item.transform.position = Vector3.Lerp(from, to, Random.Range(0.1f, 0.9f));
            Walker walker = item.AddComponent<Walker>();
            walker.rig = Models.CreateRig(model, item.transform, RigStyle.Caster);
            walker.rig.Tint(tint);
            walker.from = from;
            walker.to = to;
        }

        void Update()
        {
            wait -= Time.deltaTime;
            if (wait > 0f)
            {
                rig.Speed = 0f;
                return;
            }
            Vector3 way = to - transform.position;
            way.y = 0f;
            if (way.magnitude < 0.3f)
            {
                Vector3 swap = from;
                from = to;
                to = swap;
                wait = Random.Range(1.5f, 5f);
                return;
            }
            rig.Speed = Pace;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(way), 160f * Time.deltaTime);
            transform.position += way.normalized * (Pace * Time.deltaTime);
        }
    }
}
