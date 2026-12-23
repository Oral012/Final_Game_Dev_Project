using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// NEW SCRIPT: makes every correct letter feel like a hit.
//   - The enemy you hit flashes for a moment.
//   - A short strike sound plays.
// GameSession adds this component automatically. It listens to enemy.OnEnemyHit.
//
// Sound: if Assets/Resources/KunSounds/strike (wav/mp3/ogg) exists, it is used.
// Otherwise a short "thump" is made in code, so it works with no sound files.
// Added: when an enemy hits Kun, a heavier "smack" plays (GameSession calls PlayEnemyAttack).
// Your own sound can go in Assets/Resources/KunSounds/enemy_hit.
// Added: Krama Fury has its own sound: a whoosh, a boom and a gong (GameSession calls PlayUltimate).
// Your own sound can go in Assets/Resources/KunSounds/ultimate (the last punch lands 1.3 seconds after it starts).
public class TypingFeedback : MonoBehaviour
{
    [SerializeField] private Color flashColor = new Color(1f, 0.55f, 0.45f);   // warm red tint
    [SerializeField, Min(0.01f)] private float flashSeconds = 0.08f;
    [SerializeField, Range(0f, 1f)] private float volume = 0.6f;

    private AudioSource audioSource;
    private AudioClip strikeSound;
    private AudioClip enemyAttackSound;   // Added
    private AudioSource ultimateSource;   // Added: its own source, because each strike changes audioSource.pitch

    // Remembers each sprite's real colour while it is flashing, so fast typing never leaves it tinted.
    private readonly Dictionary<SpriteRenderer, Color> originalColors = new Dictionary<SpriteRenderer, Color>();

    private void Awake()
    {
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;

        strikeSound = Resources.Load<AudioClip>("KunSounds/strike");
        if (strikeSound == null)
        {
            strikeSound = MakeStrikeSound();
        }

        // Added: sound for an enemy hitting Kun.
        enemyAttackSound = Resources.Load<AudioClip>("KunSounds/enemy_hit");
        if (enemyAttackSound == null)
        {
            enemyAttackSound = MakeEnemyAttackSound();
        }

        // Added: sound for Krama Fury.
        ultimateSource = gameObject.AddComponent<AudioSource>();
        ultimateSource.playOnAwake = false;
        ultimateSource.clip = Resources.Load<AudioClip>("KunSounds/ultimate");
        if (ultimateSource.clip == null)
        {
            ultimateSource.clip = MakeUltimateSound();
        }
    }

    private void OnEnable()
    {
        enemy.OnEnemyHit += HandleEnemyHit;
    }

    private void OnDisable()
    {
        enemy.OnEnemyHit -= HandleEnemyHit;
    }

    private void HandleEnemyHit(enemy hitEnemy)
    {
        // A little random pitch so fast typing doesn't sound like a machine gun.
        audioSource.pitch = Random.Range(0.92f, 1.08f);
        audioSource.PlayOneShot(strikeSound, volume);

        if (hitEnemy != null)
        {
            SpriteRenderer sprite = hitEnemy.GetComponentInChildren<SpriteRenderer>();
            if (sprite != null)
            {
                StartCoroutine(Flash(sprite));
            }
        }
    }

    // Added: called by GameSession when an enemy hits Kun.
    public void PlayEnemyAttack(bool fromBoss)
    {
        audioSource.pitch = fromBoss ? 0.75f : Random.Range(0.95f, 1.05f);   // bosses sound heavier
        audioSource.PlayOneShot(enemyAttackSound, volume);
    }

    // Added: called by GameSession when the player uses Krama Fury.
    public void PlayUltimate()
    {
        ultimateSource.volume = volume;
        ultimateSource.Play();
    }

    private IEnumerator Flash(SpriteRenderer sprite)
    {
        if (!originalColors.ContainsKey(sprite))
        {
            originalColors.Add(sprite, sprite.color);
        }

        sprite.color = flashColor;
        // Realtime, so the flash still ends if the game pauses or ends right after a hit.
        yield return new WaitForSecondsRealtime(flashSeconds);

        if (sprite == null)
        {
            originalColors.Remove(sprite);   // the enemy was destroyed meanwhile
            yield break;
        }

        // Only the last flash on this sprite restores the colour.
        if (originalColors.TryGetValue(sprite, out Color original) && sprite.color == flashColor)
        {
            sprite.color = original;
            originalColors.Remove(sprite);
        }
    }

    // A short low "thump": noise plus a falling tone, fading out in 0.12 seconds.
    private static AudioClip MakeStrikeSound()
    {
        const int sampleRate = 44100;
        int length = (int)(sampleRate * 0.12f);
        float[] samples = new float[length];
        System.Random noise = new System.Random(12);

        for (int i = 0; i < length; i++)
        {
            float time = (float)i / sampleRate;
            float fade = Mathf.Pow(1f - (float)i / length, 3f);
            float tone = Mathf.Sin(2f * Mathf.PI * (180f - 900f * time) * time);
            float hiss = (float)(noise.NextDouble() * 2.0 - 1.0);
            samples[i] = (0.7f * tone + 0.3f * hiss) * fade;
        }

        AudioClip clip = AudioClip.Create("Strike", length, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    // Added: enemy attack sound. It is a rough low buzz (square waves) that bends down, so it never sounds like Kun's strike.
    private static AudioClip MakeEnemyAttackSound()
    {
        const int sampleRate = 44100;
        int length = (int)(sampleRate * 0.3f);
        float[] samples = new float[length];
        float phase = 0f;

        for (int i = 0; i < length; i++)
        {
            float time = (float)i / sampleRate;
            float progress = (float)i / length;
            float fade = Mathf.Min(1f, time * 200f) * (1f - progress);   // quick start, slow fade
            float pitch = 220f - 130f * progress;                         // slides down from 220 to 90 Hz
            phase += 2f * Mathf.PI * pitch / sampleRate;
            float buzz = Mathf.Sign(Mathf.Sin(phase));
            float buzz2 = Mathf.Sign(Mathf.Sin(phase * 1.06f));   // slightly off, makes it harsh
            float wobble = 0.7f + 0.3f * Mathf.Sin(2f * Mathf.PI * 25f * time);
            samples[i] = 0.25f * (buzz + buzz2) * wobble * fade;
        }

        AudioClip clip = AudioClip.Create("EnemyAttack", length, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    // Added: Krama Fury sound. A swirl of air as Kun turns into Hanuman, a rush that grows as he charges,
    // then a deep boom and a ringing gong when the last punch lands.
    private static AudioClip MakeUltimateSound()
    {
        const int sampleRate = 44100;
        const float land = KramaFuryEffect.HitTime;
        int length = (int)(sampleRate * (land + 1.8f));
        float[] samples = new float[length];
        System.Random noise = new System.Random(12);
        // Gong: tones that don't fit a normal scale sound like struck bronze. Higher ones fade sooner.
        float[] gongPitches = { 146f, 219f, 311f, 402f, 587f, 811f };
        float smoothNoise = 0f;
        float boomPhase = 0f;

        for (int i = 0; i < length; i++)
        {
            float time = (float)i / sampleRate;
            float hiss = (float)(noise.NextDouble() * 2.0 - 1.0);

            if (time < land)
            {
                float rise = time / land;
                float swirl = 0.5f * Mathf.Max(0f, Mathf.Sin(Mathf.PI * time / 0.45f)) * (time < 0.45f ? 1f : 0f);
                smoothNoise += (hiss - smoothNoise) * (0.03f + 0.1f * swirl + 0.3f * rise * rise);   // gets brighter as he charges
                samples[i] = 0.9f * smoothNoise * (swirl + rise * rise);
                continue;
            }

            float after = time - land;
            boomPhase += 2f * Mathf.PI * (50f + 90f * Mathf.Exp(-after * 18f)) / sampleRate;   // drops from 140 to 50 Hz
            float boom = 0.6f * Mathf.Sin(boomPhase) * Mathf.Exp(-after * 6f);
            float crack = 0.35f * hiss * Mathf.Exp(-after * 35f);

            float gong = 0f;
            for (int k = 0; k < gongPitches.Length; k++)
            {
                gong += Mathf.Sin(2f * Mathf.PI * gongPitches[k] * after) * Mathf.Exp(-after * (1.8f + 0.9f * k)) / (k + 2f);
            }

            float fadeOut = Mathf.Min(1f, (length - i) / (0.2f * sampleRate));   // no click at the end
            samples[i] = Mathf.Clamp(boom + crack + 0.45f * gong, -1f, 1f) * fadeOut;
        }

        AudioClip clip = AudioClip.Create("Ultimate", length, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }
}
