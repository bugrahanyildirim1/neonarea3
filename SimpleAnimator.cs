using UnityEngine;

namespace NeonArena
{
    /// <summary>
    /// Karakter animasyonu: hareket halinde sıkışma-gerilme (squash &amp; stretch), beklerken nefes alma,
    /// hasar alınca beyaz yanıp sönme, dodge sırasında yarı saydamlık.
    /// Sprite sheet'iniz varsa Frames dizisine atayın; kareler hareket sırasında döner.
    /// </summary>
    public class SimpleAnimator : MonoBehaviour
    {
        public Sprite[] Frames;
        public float Fps = 8f;

        SpriteRenderer sr; Health hp; Vector3 last, baseScale; Color baseColor; float phase, flash;

        void Start()
        {
            sr = GetComponent<SpriteRenderer>();
            hp = GetComponent<Health>();
            baseScale = transform.localScale; baseColor = sr.color; last = transform.position;
            if (hp != null) hp.Damaged += delegate { flash = 0.12f; };
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            float speed = (transform.position - last).magnitude / dt;
            last = transform.position;

            bool moving = speed > 0.1f;
            phase += dt * (moving ? 12f : 3f);
            float amp = moving ? 0.12f : 0.04f;
            float s = Mathf.Sin(phase) * amp;
            transform.localScale = new Vector3(baseScale.x * (1f + s), baseScale.y * (1f - s), 1f);

            if (Frames != null && Frames.Length > 1 && moving)
                sr.sprite = Frames[(int)(Time.time * Fps) % Frames.Length];

            flash -= dt;
            Color c = flash > 0f ? Color.white : baseColor;
            if (hp != null && hp.Invulnerable) c.a = 0.4f;
            sr.color = c;
        }
    }
}
