using System.Collections;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using NeonArena.AI;

namespace NeonArena
{
    public enum GameState { Menu, Playing, Paused, RoundOver }
    public enum StartMode { Untrained, Pretrained, FastTraining }

    /// <summary>
    /// Oyunun tamamını kurar: sahne boş olsa bile çalışır (RuntimeInitializeOnLoadMethod).
    /// Ana menü, duraklatma menüsü ve HUD Unity IMGUI ile çizilir.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameState State { get; private set; }
        static GameManager inst;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (inst != null) return;
            new GameObject("NeonArena_GameManager").AddComponent<GameManager>();
        }

        const int PlayerMaxHp = 6, EnemyMaxHp = 10;
        const float RoundTimeout = 45f;

        Camera cam; GameObject world; PlayerController player; EnemyBrain enemy; Health playerHp, enemyHp;
        DQNAgent agent; string modelPath; StartMode mode;
        int round, aiWins, playerWins, draws; readonly Queue<int> recent = new Queue<int>();
        float roundTime; string banner = "", notice = "";

        float TimeScale { get { return mode == StartMode.FastTraining ? 4f : 1f; } }

        void Awake()
        {
            inst = this;
            State = GameState.Menu;
            Time.timeScale = 1f;
            Sfx.Init(gameObject);

            cam = Camera.main;
            if (cam == null)
            {
                var cgo = new GameObject("Main Camera");
                cgo.tag = "MainCamera";
                cam = cgo.AddComponent<Camera>();
            }
            if (cam.GetComponent<AudioListener>() == null) cam.gameObject.AddComponent<AudioListener>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.03f, 0.035f, 0.07f);
            cam.transform.position = new Vector3(0, 0, -10);
        }

        // ---------------- Oyun kurulumu ----------------
        public void StartGame(StartMode m)
        {
            mode = m;
            if (world != null) Destroy(world);
            BuildWorld();
            SetupAgent();
            player.BotControlled = (mode == StartMode.FastTraining);
            enemy.Setup(agent, enemyHp, player, playerHp, modelPath);
            round = 1; aiWins = playerWins = draws = 0; recent.Clear(); roundTime = 0f; banner = "";
            State = GameState.Playing;
            Time.timeScale = TimeScale;
            Sfx.StartMusic();
        }

        GameObject MakeSprite(string name, Sprite s, Color c, Vector2 pos, Vector2 scale, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(world.transform, false);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(scale.x, scale.y, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = s; sr.color = c; sr.sortingOrder = order;
            return go;
        }

        void BuildWorld()
        {
            world = new GameObject("World");
            Vector2 full = Arena.Half * 2f;
            MakeSprite("Floor", SpriteFactory.Square, new Color(0.08f, 0.09f, 0.15f), Vector2.zero, full, -10);
            const float t = 0.15f; Color wall = new Color(0.3f, 0.5f, 1f);
            MakeSprite("WallTop", SpriteFactory.Square, wall, new Vector2(0, Arena.Half.y), new Vector2(full.x + t, t), -5);
            MakeSprite("WallBottom", SpriteFactory.Square, wall, new Vector2(0, -Arena.Half.y), new Vector2(full.x + t, t), -5);
            MakeSprite("WallLeft", SpriteFactory.Square, wall, new Vector2(-Arena.Half.x, 0), new Vector2(t, full.y + t), -5);
            MakeSprite("WallRight", SpriteFactory.Square, wall, new Vector2(Arena.Half.x, 0), new Vector2(t, full.y + t), -5);

            var pgo = MakeSprite("Player", SpriteFactory.Square, new Color(0.3f, 0.9f, 1f), new Vector2(-5, 0), new Vector2(0.8f, 0.8f), 10);
            playerHp = pgo.AddComponent<Health>(); playerHp.Init(PlayerMaxHp);
            player = pgo.AddComponent<PlayerController>();
            pgo.AddComponent<SimpleAnimator>();

            var ego = MakeSprite("Enemy", SpriteFactory.Circle, new Color(1f, 0.3f, 0.35f), new Vector2(5, 0), new Vector2(1f, 1f), 10);
            enemyHp = ego.AddComponent<Health>(); enemyHp.Init(EnemyMaxHp);
            enemy = ego.AddComponent<EnemyBrain>();
            ego.AddComponent<SimpleAnimator>();

            player.Setup(enemyHp, cam);
            playerHp.Died += () => EndRound(true);
            enemyHp.Died += () => EndRound(false);
        }

        void SetupAgent()
        {
            agent = new DQNAgent(EnemyBrain.StateSize, EnemyBrain.ActionCount, 32, Random.Range(1, 100000));
            notice = "";
            switch (mode)
            {
                case StartMode.Untrained:
                    // Sıfırdan başlar; yalnızca ScratchPath'e yazar -> eğitimli model asla ezilmez.
                    agent.Epsilon = 1f;
                    modelPath = ModelStorage.ScratchPath;
                    break;
                case StartMode.Pretrained:
                {
                    var d = ModelStorage.LoadPretrained();
                    if (d != null && agent.Import(d))
                    {
                        agent.Epsilon = Mathf.Min(agent.Epsilon, 0.08f);
                        modelPath = ModelStorage.TrainedPath;
                    }
                    else
                    {
                        // Model yüklenemedi: eğitimli dosyanın üzerine yazmamak için geçici dosyaya yaz.
                        notice = "Ön eğitimli model bulunamadı; eğitimsiz başlatıldı.";
                        agent.Epsilon = 1f;
                        modelPath = ModelStorage.ScratchPath;
                    }
                    break;
                }
                case StartMode.FastTraining:
                {
                    var d = ModelStorage.Load(ModelStorage.TrainedPath);
                    if (d == null || !agent.Import(d)) agent.Epsilon = 1f;
                    modelPath = ModelStorage.TrainedPath;
                    break;
                }
            }
        }

        // ---------------- Tur yönetimi ----------------
        void EndRound(bool? aiWon)
        {
            if (State != GameState.Playing) return;
            State = GameState.RoundOver;
            if (aiWon == true) { aiWins++; banner = "YAPAY ZEKA KAZANDI"; Push(1); }
            else if (aiWon == false) { playerWins++; banner = "OYUNCU KAZANDI"; Push(0); }
            else { draws++; banner = "BERABERE (süre doldu)"; }
            enemy.EndEpisode(aiWon == true ? 2f : (aiWon == false ? -2f : 0f));
            StartCoroutine(NextRound());
        }

        void Push(int v) { recent.Enqueue(v); while (recent.Count > 10) recent.Dequeue(); }

        IEnumerator NextRound()
        {
            yield return new WaitForSeconds(1.2f);
            foreach (var p in new List<Projectile>(Projectile.Active)) if (p != null) Destroy(p.gameObject);
            foreach (var b in new List<Bomb>(Bomb.All)) if (b != null) Destroy(b.gameObject);
            player.transform.position = new Vector2(-5, 0);
            enemy.transform.position = new Vector2(5, 0);
            playerHp.ResetHealth(); enemyHp.ResetHealth();
            enemy.ResetRound();
            round++; roundTime = 0f; banner = "";
            State = GameState.Playing;
        }

        // ---------------- Menü geçişleri ----------------
        void Pause() { State = GameState.Paused; Time.timeScale = 0f; Sfx.MusicLow(true); }
        void Resume() { State = GameState.Playing; Time.timeScale = TimeScale; Sfx.MusicLow(false); }

        void ToMenu()
        {
            if (enemy != null) enemy.SaveNow();
            StopAllCoroutines();
            if (world != null) Destroy(world);
            foreach (var p in new List<Projectile>(Projectile.Active)) if (p != null) Destroy(p.gameObject);
            foreach (var b in new List<Bomb>(Bomb.All)) if (b != null) Destroy(b.gameObject);
            Time.timeScale = 1f; State = GameState.Menu; Sfx.StopMusic();
        }

        void OnApplicationQuit() { if (enemy != null) enemy.SaveNow(); }

        void Update()
        {
            cam.orthographicSize = Mathf.Max(5.2f, (Arena.Half.x + 0.8f) / cam.aspect);
#if !UNITY_WEBGL
            if (Input.GetKeyDown(KeyCode.F12)) TakeScreenshot();
#endif
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (State == GameState.Playing) Pause();
                else if (State == GameState.Paused) Resume();
            }
            if (State == GameState.Playing)
            {
                roundTime += Time.deltaTime;
                if (roundTime > RoundTimeout) EndRound(null);
            }
        }

#if !UNITY_WEBGL
        // F12: ekran görüntüsünü persistentDataPath/screenshots klasörüne kaydeder (README için).
        void TakeScreenshot()
        {
            string dir = Path.Combine(Application.persistentDataPath, "screenshots");
            Directory.CreateDirectory(dir);
            string file = Path.Combine(dir, "neonarena_" + System.DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".png");
            ScreenCapture.CaptureScreenshot(file);
            notice = "Ekran görüntüsü kaydedildi: " + file;
            Debug.Log(notice);
        }
#endif

        // ---------------- IMGUI arayüzü ----------------
        GUIStyle titleS, labelS, smallS, btnS, bannerS; int styleH = -1;

        void EnsureStyles()
        {
            if (styleH == Screen.height && titleS != null) return;
            styleH = Screen.height;
            int fs = Mathf.Max(14, Screen.height / 30);
            titleS = new GUIStyle(GUI.skin.label) { fontSize = fs * 3, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            titleS.normal.textColor = new Color(0.4f, 0.95f, 1f);
            labelS = new GUIStyle(GUI.skin.label) { fontSize = fs, alignment = TextAnchor.MiddleCenter };
            labelS.normal.textColor = Color.white;
            smallS = new GUIStyle(labelS) { fontSize = Mathf.Max(11, fs * 2 / 3) };
            smallS.normal.textColor = new Color(0.75f, 0.8f, 0.9f);
            btnS = new GUIStyle(GUI.skin.button) { fontSize = fs, fontStyle = FontStyle.Bold };
            bannerS = new GUIStyle(titleS) { fontSize = fs * 2 };
            bannerS.normal.textColor = new Color(1f, 0.85f, 0.3f);
        }

        bool Button(Rect r, string text)
        {
            if (!GUI.Button(r, text, btnS)) return false;
            Sfx.Play(Sfx.Click, 0.5f);
            return true;
        }

        void OnGUI()
        {
            EnsureStyles();
            if (State == GameState.Menu) DrawMenu();
            else
            {
                DrawHud();
                if (State == GameState.Paused) DrawPause();
                if (State == GameState.RoundOver)
                    GUI.Label(new Rect(0, Screen.height * 0.4f, Screen.width, Screen.height * 0.2f), banner, bannerS);
            }
        }

        void DrawMenu()
        {
            float W = Screen.width, H = Screen.height;
            GUI.Label(new Rect(0, H * 0.05f, W, H * 0.15f), "NEON ARENA", titleS);
            GUI.Label(new Rect(0, H * 0.19f, W, H * 0.06f), "Öğrenen Rakip: yapay zeka seninle birlikte gelişir", labelS);

            float bw = Mathf.Min(W * 0.75f, H * 1.1f), bh = H * 0.07f, x = (W - bw) / 2f, y = H * 0.29f, gap = H * 0.095f;

            if (Button(new Rect(x, y, bw, bh), "Eğitimsiz Model ile Başla")) StartGame(StartMode.Untrained);
            GUI.Label(new Rect(x, y + bh, bw, gap - bh), "Rakip sıfırdan, rastgele hamlelerle başlar. Eğitimli modelin üzerine yazılmaz.", smallS);
            y += gap;
            if (Button(new Rect(x, y, bw, bh), "Ön Eğitimli Model ile Başla")) StartGame(StartMode.Pretrained);
            GUI.Label(new Rect(x, y + bh, bw, gap - bh), "Rakip önceden öğrendiği stratejilerle başlar ve oynadıkça gelişmeye devam eder.", smallS);
            y += gap;
            if (Button(new Rect(x, y, bw, bh), "Hızlı Eğitim Modu (Bot Oyuncu, 4x)")) StartGame(StartMode.FastTraining);
            GUI.Label(new Rect(x, y + bh, bw, gap - bh), "Bot oyuncuya karşı kendini hızla eğitir; sonuç eğitimli model dosyasına kaydedilir.", smallS);
            y += gap;
#if !UNITY_WEBGL
            if (Button(new Rect(x, y, bw, bh), "Çıkış"))
            {
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
            }
            y += gap * 0.9f;
#endif
            GUI.Label(new Rect(0, H * 0.93f, W, H * 0.05f), "WASD / Oklar: hareket   |   Fare sol tık / Boşluk: ateş   |   Esc: duraklat   |   F12: ekran görüntüsü", smallS);
        }

        void DrawPause()
        {
            float W = Screen.width, H = Screen.height;
            var old = GUI.color; GUI.color = new Color(0, 0, 0, 0.65f);
            GUI.DrawTexture(new Rect(0, 0, W, H), Texture2D.whiteTexture); GUI.color = old;
            GUI.Label(new Rect(0, H * 0.18f, W, H * 0.15f), "DURAKLATILDI", titleS);
            float bw = Mathf.Min(W * 0.6f, H * 0.8f), bh = H * 0.08f, x = (W - bw) / 2f, y = H * 0.4f, gap = H * 0.11f;
            if (Button(new Rect(x, y, bw, bh), "Devam Et")) Resume();
            y += gap;
            if (Button(new Rect(x, y, bw, bh), "Ana Menü")) ToMenu();
#if !UNITY_WEBGL
            y += gap;
            if (Button(new Rect(x, y, bw, bh), "Çıkış"))
            {
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
            }
#endif
        }

        void Bar(Rect r, float frac, Color c)
        {
            var old = GUI.color;
            GUI.color = new Color(0, 0, 0, 0.6f); GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = c; GUI.DrawTexture(new Rect(r.x, r.y, r.width * Mathf.Clamp01(frac), r.height), Texture2D.whiteTexture);
            GUI.color = old;
        }

        void DrawHud()
        {
            float W = Screen.width, H = Screen.height, bw = W * 0.25f, bh = H * 0.03f, m = W * 0.02f;
            GUI.Label(new Rect(m, m * 0.5f, bw, bh * 1.4f), "Oyuncu", labelS);
            Bar(new Rect(m, m * 0.5f + bh * 1.4f, bw, bh), playerHp.Current / (float)playerHp.Max, new Color(0.3f, 0.9f, 1f));
            GUI.Label(new Rect(W - m - bw, m * 0.5f, bw, bh * 1.4f), "Yapay Zeka", labelS);
            Bar(new Rect(W - m - bw, m * 0.5f + bh * 1.4f, bw, bh), enemyHp.Current / (float)enemyHp.Max, new Color(1f, 0.35f, 0.4f));

            int aiRecent = 0; foreach (var v in recent) aiRecent += v;
            string rate = recent.Count > 0 ? "%" + Mathf.RoundToInt(100f * aiRecent / recent.Count) : "-";
            string info = "Tur " + round + "   |   YZ " + aiWins + " - " + playerWins + " Oyuncu   |   Son " + recent.Count +
                          " turda YZ başarısı: " + rate + "   |   Keşif (ε): %" + Mathf.RoundToInt(agent.Epsilon * 100f) +
                          "   |   Eğitim adımı: " + agent.TrainSteps;
            GUI.Label(new Rect(0, H * 0.095f, W, H * 0.05f), info, smallS);
            if (mode == StartMode.FastTraining) GUI.Label(new Rect(0, H * 0.13f, W, H * 0.05f), "HIZLI EĞİTİM MODU (bot oyuncu, 4x hız)", smallS);
            if (notice != "") GUI.Label(new Rect(0, H * 0.17f, W, H * 0.05f), notice, smallS);
        }
    }
}
