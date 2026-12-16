using UnityEngine;
using NeonArena.AI;

namespace NeonArena
{
    public enum EnemyAction { Shoot = 0, DropBomb = 1, Dodge = 2, Idle = 3 }

    /// <summary>
    /// Rakip karakter. Hangi aksiyonun çalışacağına YALNIZCA DQN ajanı karar verir
    /// (if/else veya durum makinesi yok). Hareket (transform) basit bir yörünge hareketidir ve puanlanan aksiyon sayılmaz.
    /// Benzersiz aksiyonlar: 1) Mermi atma  2) Bomba bırakma  3) Hızlı kaçış (dodge, kısa süreli dokunulmazlık).
    /// </summary>
    public class EnemyBrain : MonoBehaviour
    {
        public const int StateSize = 12;
        public const int ActionCount = 4;
        const float DecisionInterval = 0.35f;
        static readonly float[] CooldownMax = { 1.0f, 4.0f, 2.5f };

        public DQNAgent Agent { get; private set; }

        Health self, playerHealth; PlayerController player; string modelPath;
        readonly float[] cd = new float[3];
        float decisionTimer, dodgeTime, orbitTimer, orbitSign = 1f;
        Vector2 dodgeDir;
        float[] prevState; int prevAction; float accReward; bool hasPrev;

        public void Setup(DQNAgent agent, Health selfHealth, PlayerController p, Health pHealth, string savePath)
        {
            Agent = agent; self = selfHealth; player = p; playerHealth = pHealth; modelPath = savePath;
            // Ödüller: oyuncuya verilen hasar +, alınan hasar -, başarılı dodge +
            playerHealth.Damaged += d => accReward += 0.5f * d;
            self.Damaged += d => accReward -= 0.5f * d;
            self.Blocked += () => accReward += 0.4f;
        }

        public void ResetRound()
        {
            for (int i = 0; i < cd.Length; i++) cd[i] = 0f;
            dodgeTime = 0f; decisionTimer = 0f; hasPrev = false; accReward = 0f;
            if (self != null) self.Invulnerable = false;
        }

        void Update()
        {
            if (GameManager.State != GameState.Playing || Agent == null) return;
            float dt = Time.deltaTime;
            for (int i = 0; i < cd.Length; i++) cd[i] = Mathf.Max(0f, cd[i] - dt);

            Move(dt);

            if (dodgeTime > 0f)
            {
                dodgeTime -= dt;
                if (dodgeTime <= 0f) self.Invulnerable = false;
            }

            decisionTimer += dt;
            if (decisionTimer >= DecisionInterval) { decisionTimer = 0f; Decide(); }
        }

        // --- Dönüşüm (transform) işlevi: puanlanan aksiyon değildir ---
        void Move(float dt)
        {
            Vector2 pos = transform.position;
            Vector2 toP = (Vector2)player.transform.position - pos;
            float d = toP.magnitude;
            Vector2 dir = d > 0.01f ? toP / d : Vector2.right;
            Vector2 perp = new Vector2(-dir.y, dir.x);
            Vector2 vel;
            if (dodgeTime > 0f) vel = dodgeDir * 13f;
            else
            {
                orbitTimer -= dt;
                if (orbitTimer <= 0f) { orbitSign = Random.value < 0.5f ? -1f : 1f; orbitTimer = Random.Range(1f, 2.5f); }
                float radial = d > 6.5f ? 1f : (d < 4f ? -1f : 0f);
                vel = (dir * radial * 0.8f + perp * orbitSign * 0.7f).normalized * 3f;
            }
            transform.position = Arena.Clamp(pos + vel * dt);
        }

        // --- Karar: tamamen yapay zeka modelinden ---
        void Decide()
        {
            float[] s = BuildState();
            if (hasPrev)
            {
                Agent.Remember(prevState, prevAction, accReward - 0.005f, s, false);
                Agent.Train(4);
            }
            accReward = 0f;
            Agent.DecayEpsilon();

            var mask = new[] { cd[0] <= 0f, cd[1] <= 0f, cd[2] <= 0f, true };
            int a = Agent.SelectAction(s, mask);
            Execute((EnemyAction)a);
            prevState = s; prevAction = a; hasPrev = true;
        }

        float[] BuildState()
        {
            Vector2 pos = transform.position;
            Vector2 rel = (Vector2)player.transform.position - pos;
            var s = new float[StateSize];
            s[0] = rel.x / (Arena.Half.x * 2f);
            s[1] = rel.y / (Arena.Half.y * 2f);
            s[2] = rel.magnitude / Arena.Diagonal;
            s[3] = player.Velocity.x / player.Speed;
            s[4] = player.Velocity.y / player.Speed;
            s[5] = self.Current / (float)self.Max;
            s[6] = playerHealth.Current / (float)playerHealth.Max;
            for (int i = 0; i < 3; i++) s[7 + i] = 1f - cd[i] / CooldownMax[i];

            float best = 1f, incoming = 0f;
            foreach (var p in Projectile.Active)
            {
                if (!p.FromPlayer) continue;
                Vector2 r = (Vector2)p.transform.position - pos;
                float dist = r.magnitude / 10f;
                if (dist < best)
                {
                    best = dist;
                    incoming = Vector2.Dot(p.Velocity.normalized, -r.normalized) > 0.7f ? 1f : 0f;
                }
            }
            s[10] = Mathf.Clamp01(best);
            s[11] = incoming;
            return s;
        }

        void Execute(EnemyAction a)
        {
            Vector2 pos = transform.position;
            Vector2 pp = player.transform.position;
            switch (a)
            {
                case EnemyAction.Shoot:
                {
                    cd[0] = CooldownMax[0];
                    float lead = Mathf.Min(0.5f, Vector2.Distance(pos, pp) / 9f);
                    Vector2 aimPoint = pp + player.Velocity * lead;
                    Projectile.Spawn(pos, aimPoint - pos, 9f, 1, playerHealth, false, new Color(1f, 0.35f, 0.4f));
                    Sfx.Play(Sfx.Shoot, 0.35f);
                    break;
                }
                case EnemyAction.DropBomb:
                {
                    cd[1] = CooldownMax[1];
                    Vector2 v = player.Velocity;
                    Vector2 bp = pp + (v.sqrMagnitude > 0.1f ? v.normalized * 1.6f : Vector2.zero);
                    Bomb.Spawn(Arena.Clamp(bp, 0.6f), playerHealth);
                    break;
                }
                case EnemyAction.Dodge:
                {
                    cd[2] = CooldownMax[2];
                    Vector2 dir = (pp - pos).normalized;
                    Vector2 perp = new Vector2(-dir.y, dir.x);
                    dodgeDir = perp * (Random.value < 0.5f ? -1f : 1f);
                    dodgeTime = 0.25f;
                    self.Invulnerable = true;
                    Sfx.Play(Sfx.Dodge, 0.4f);
                    break;
                }
            }
        }

        /// <summary>Tur bitti: son geçişi kaydet, eğit ve modeli diske yaz. terminalReward: +2 kazandı, -2 kaybetti, 0 berabere.</summary>
        public void EndEpisode(float terminalReward)
        {
            if (hasPrev)
            {
                Agent.Remember(prevState, prevAction, accReward + terminalReward, prevState, true);
                Agent.Train(16);
            }
            ResetRound();
            ModelStorage.Save(modelPath, Agent.Export());
        }

        public void SaveNow() { if (Agent != null) ModelStorage.Save(modelPath, Agent.Export()); }
    }
}
