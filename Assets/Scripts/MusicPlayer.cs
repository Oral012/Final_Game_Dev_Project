using UnityEngine;

// NEW SCRIPT: background music for the start menu, the fight and the game over screen.
//   - It starts by itself when the game runs. Nothing to add to the scene.
//   - It only reads StartMenu.GameStarted, GameUI.IsPaused and GameUI.IsGameOver, so no other script changed.
//   - The sound button on the start menu mutes it too (that button mutes everything).
//
// The files are in Assets/Resources/KunSounds. To use your own music, replace a file and keep its name:
//   music_menu, music_fight, music_game_over (these loop), lose (plays once when Kun falls).
public class MusicPlayer : MonoBehaviour
{
    private const float MusicVolume = 0.3f;      // how loud the music is: 0 = silent, 1 = full. Keep it under the hits.
    private const float PausedVolume = 0.12f;    // while the pause panel is open
    private const float EffectVolume = 0.8f;
    private const float FadeSeconds = 1f;
    private const float GameOverDelay = 2.5f;    // lets the "lose" sound finish before the sad music starts

    private const int Menu = 0, Fight = 1, GameOver = 2;
    private static readonly string[] FileNames = { "music_menu", "music_fight", "music_game_over" };

    private readonly AudioSource[] music = new AudioSource[3];
    private AudioSource effects;
    private AudioClip loseSound;
    private int current = -1;
    private float delay;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Create()
    {
        // Stays alive when the scene reloads (Restart / Main menu), so the music fades instead of cutting off.
        DontDestroyOnLoad(new GameObject("MusicPlayer", typeof(MusicPlayer)));
    }

    private void Awake()
    {
        for (int i = 0; i < music.Length; i++)
        {
            music[i] = gameObject.AddComponent<AudioSource>();
            music[i].clip = Load(FileNames[i]);
            music[i].loop = true;
            music[i].playOnAwake = false;
            music[i].volume = 0f;
        }

        effects = gameObject.AddComponent<AudioSource>();
        effects.playOnAwake = false;
        loseSound = Load("lose");
    }

    private void Update()
    {
        int wanted = !StartMenu.GameStarted ? Menu : GameUI.IsGameOver ? GameOver : Fight;
        if (wanted != current)
        {
            current = wanted;
            delay = 0f;
            if (wanted == GameOver)
            {
                delay = GameOverDelay;
                Play(loseSound);
            }
        }

        // Unscaled time, because the menu, pause and game over screens set Time.timeScale to 0.
        // Capped, so a slow frame while loading doesn't skip the fade.
        float seconds = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
        delay -= seconds;

        for (int i = 0; i < music.Length; i++)
        {
            bool on = i == current && delay <= 0f;
            float target = !on ? 0f : GameUI.IsPaused ? PausedVolume : MusicVolume;
            music[i].volume = Mathf.MoveTowards(music[i].volume, target, MusicVolume * seconds / FadeSeconds);

            if (on && !music[i].isPlaying && music[i].clip != null)
            {
                music[i].Play();
            }
            else if (!on && music[i].isPlaying && music[i].volume <= 0f)
            {
                music[i].Stop();   // starts from the beginning next time
            }
        }
    }

    private void Play(AudioClip sound)
    {
        if (sound != null)
        {
            effects.PlayOneShot(sound, EffectVolume);
        }
    }

    private static AudioClip Load(string fileName)
    {
        AudioClip clip = Resources.Load<AudioClip>("KunSounds/" + fileName);
        if (clip == null)
        {
            Debug.LogWarning("MusicPlayer: Assets/Resources/KunSounds/" + fileName + " is missing, so it stays silent.");
        }
        return clip;
    }
}
