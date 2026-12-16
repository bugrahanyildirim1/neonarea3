using UnityEngine;

namespace NeonArena
{
    /// <summary>Oyuncu: WASD/ok tuşları ile hareket, fare/boşluk ile ateş. BotControlled = hızlı eğitim için kural tabanlı bot.</summary>
    public class PlayerController : MonoBehaviour
    {
        public bool BotControlled;
        public float Speed = 5f;
        public Vector2 Velocity { get; private set; }

        Health enemyHealth; Camera cam; float shootCd; float botTimer, botShootTimer, botSign = 1f; Vector2 enemyLast, enemyVel; bool enemySeen;

        public void Setup(Health enemy, Camera camera) { enemyHealth = enemy; cam = camera; }

        void Update()
        {
            if (GameManager.State != GameState.Playing) { Velocity = Vector2.zero; return; }
            float dt = Time.deltaTime;
            shootCd -= dt;

            Vector2 input; bool shoot; Vector2 aim;
            if (BotControlled) BotThink(dt, out input, out shoot, out aim);
            else
            {
                input = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
                shoot = Input.GetMouseButton(0) || Input.GetKey(KeyCode.Space);
                Vector3 m = cam != null ? cam.ScreenToWorldPoint(Input.mousePosition) : transform.position;
                aim = (Vector2)m - (Vector2)transform.position;
            }

            if (input.sqrMagnitude > 1f) input.Normalize();
            Vector2 vel = input * Speed;
            Vector2 np = Arena.Clamp((Vector2)transform.position + vel * dt);
            if (!BlockedByBomb(np)) transform.position = np; else vel = Vector2.zero;
            Velocity = vel;

            if (shoot && shootCd <= 0f && aim.sqrMagnitude > 0.01f)
            {
                shootCd = 0.28f;
                Projectile.Spawn(transform.position, aim, 11f, 1, enemyHealth, true, new Color(0.4f, 0.95f, 1f));
                Sfx.Play(Sfx.Shoot, 0.4f);
            }
        }

        // Bomba oyuncunun geçişini kapatır: bombaya yaklaşan hareket engellenir, uzaklaşan serbesttir.
        bool BlockedByBomb(Vector2 np)
        {
            Vector2 cur = transform.position;
            foreach (var b in Bomb.All)
            {
                Vector2 bp = b.transform.position;
                if (Vector2.Distance(np, bp) < 0.75f && Vector2.Distance(np, bp) < Vector2.Distance(cur, bp)) return true;
            }
            return false;
        }

        // Hızlı eğitim için kural tabanlı bot (YZ'li karakter değil, oyuncu tarafıdır):
        // düşmanı önceden tahmin ederek nişan alır, düşman mermisinden ve bombadan kaçar.
        void BotThink(float dt, out Vector2 input, out bool shoot, out Vector2 aim)
        {
            botTimer -= dt; botShootTimer -= dt;
            if (botTimer <= 0f) { botTimer = Random.Range(0.8f, 1.8f); botSign = -botSign; }

            Vector2 pos = transform.position;
            Vector2 ep = enemyHealth != null ? (Vector2)enemyHealth.transform.position : pos + Vector2.right;
            if (enemySeen && dt > 0f) enemyVel = (ep - enemyLast) / dt;
            enemyLast = ep; enemySeen = true;

            Vector2 toE = ep - pos; float dE = toE.magnitude;
            Vector2 dirE = dE > 0.01f ? toE / dE : Vector2.right;
            Vector2 perpE = new Vector2(-dirE.y, dirE.x);
            Vector2 mv = perpE * botSign * 0.8f + dirE * (dE > 7f ? 0.5f : (dE < 4.5f ? -0.5f : 0f));

            foreach (var pr in Projectile.Active)
            {
                if (pr.FromPlayer) continue;
                Vector2 r = (Vector2)pr.transform.position - pos; float rd = r.magnitude;
                if (rd < 3f && rd > 0.001f)
                {
                    Vector2 vn = pr.Velocity.normalized;
                    if (Vector2.Dot(vn, -r / rd) > 0.8f)
                    {
                        Vector2 pb = new Vector2(-vn.y, vn.x);
                        float sgn = Vector2.Dot(pos, pb) > 0f ? -1f : 1f;
                        mv += pb * sgn * 2f;
                    }
                }
            }
            foreach (var bm in Bomb.All)
            {
                Vector2 dd = pos - (Vector2)bm.transform.position; float n = dd.magnitude;
                if (n < 2f && n > 0.001f) mv += dd / n * 2.5f;
            }
            if (mv.sqrMagnitude > 1f) mv.Normalize();
            input = mv;

            shoot = false; aim = Vector2.right;
            if (botShootTimer <= 0f)
            {
                botShootTimer = Random.Range(0.6f, 1.0f); shoot = true;
                Vector2 toA = ep + enemyVel * (dE / 11f) - pos;
                aim = (Vector2)(Quaternion.Euler(0, 0, Random.Range(-18f, 18f)) * (Vector3)toA);
            }
        }
    }
}
