using System.Collections.Generic;
using UnityEngine;

namespace NeonArena
{
    /// <summary>İleri giden mermi. Fiziksel çarpışma yerine çizgi parçası testi kullanır (hızlı modda bile delip geçmez).</summary>
    public class Projectile : MonoBehaviour
    {
        public static readonly List<Projectile> Active = new List<Projectile>();

        public bool FromPlayer { get; private set; }
        public Vector2 Velocity { get; private set; }
        Health target; int damage; float life = 4f; const float HitRadius = 0.45f;

        public static Projectile Spawn(Vector2 pos, Vector2 dir, float speed, int dmg, Health target, bool fromPlayer, Color col)
        {
            var go = new GameObject(fromPlayer ? "PlayerBullet" : "EnemyBullet");
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * 0.3f;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = SpriteFactory.Circle; sr.color = col; sr.sortingOrder = 5;
            var p = go.AddComponent<Projectile>();
            p.Velocity = dir.normalized * speed; p.damage = dmg; p.target = target; p.FromPlayer = fromPlayer;
            return p;
        }

        void OnEnable() { Active.Add(this); }
        void OnDisable() { Active.Remove(this); }

        void Update()
        {
            float dt = Time.deltaTime;
            Vector2 prev = transform.position;
            Vector2 next = prev + Velocity * dt;
            transform.position = next;
            life -= dt;
            if (life <= 0f || Arena.Outside(next, 1f)) { Destroy(gameObject); return; }

            if (target != null && !target.IsDead &&
                Arena.DistanceToSegment(target.transform.position, prev, next) < HitRadius)
            {
                target.TakeDamage(damage);
                Destroy(gameObject);
            }
        }
    }
}
