using System.Collections.Generic;
using UnityEngine;

namespace NeonArena
{
    /// <summary>Oyuncunun geçişini kapatan, süre dolunca patlayan bomba.</summary>
    public class Bomb : MonoBehaviour
    {
        static readonly List<Bomb> active = new List<Bomb>();
        public static IList<Bomb> All { get { return active; } }

        Health target; float t; const float Fuse = 1.6f; const float Radius = 1.7f; const int Damage = 2;
        SpriteRenderer sr;

        public static Bomb Spawn(Vector2 pos, Health target)
        {
            var go = new GameObject("Bomb");
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * 0.7f;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = SpriteFactory.Circle; sr.color = new Color(1f, 0.6f, 0.1f); sr.sortingOrder = 4;
            var b = go.AddComponent<Bomb>();
            b.target = target; b.sr = sr;
            return b;
        }

        void OnEnable() { active.Add(this); }
        void OnDisable() { active.Remove(this); }

        void Update()
        {
            t += Time.deltaTime;
            float blink = Mathf.PingPong(t * (4f + 8f * t / Fuse), 1f);
            sr.color = Color.Lerp(new Color(1f, 0.6f, 0.1f), Color.white, blink);
            transform.localScale = Vector3.one * (0.7f + 0.1f * blink);
            if (t >= Fuse) Explode();
        }

        void Explode()
        {
            Sfx.Play(Sfx.Explosion, 0.8f);
            if (target != null && !target.IsDead &&
                Vector2.Distance(target.transform.position, transform.position) < Radius)
                target.TakeDamage(Damage);

            var fx = new GameObject("Explosion");
            fx.transform.position = transform.position;
            fx.transform.localScale = Vector3.one * Radius * 2f;
            var r = fx.AddComponent<SpriteRenderer>();
            r.sprite = SpriteFactory.Circle; r.color = new Color(1f, 0.5f, 0.1f, 0.6f); r.sortingOrder = 3;
            fx.AddComponent<FadeOut>();
            Destroy(gameObject);
        }
    }

    public class FadeOut : MonoBehaviour
    {
        float t; SpriteRenderer r; Color c;
        void Start() { r = GetComponent<SpriteRenderer>(); c = r.color; }
        void Update()
        {
            t += Time.deltaTime;
            c.a = Mathf.Lerp(0.6f, 0f, t / 0.25f);
            r.color = c;
            if (t >= 0.25f) Destroy(gameObject);
        }
    }
}
