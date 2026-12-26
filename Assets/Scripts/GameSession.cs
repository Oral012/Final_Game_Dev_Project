using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

// NEW SCRIPT (not written by the team).
// Keeps track of one fight: HP, score, combo, fury (Tvear 12), WPM and accuracy.
// It shows them on the HUD through GameUI and opens the game over screen when HP reaches 0.
//
// How it connects to the team's scripts:
//   - spawner.cs adds this component automatically (no scene setup needed).
//   - enemy.cs calls TakeHit() when an enemy hits the player.
//   - enemy.OnDefeated (kill) and enemy.OnLetterTyped (each letter) are listened to below.
public class GameSession : MonoBehaviour
{
    public static GameSession Instance { get; private set; }

    [Header("Health")]
    [SerializeField, Min(1)] private int maxHP = 100;

    [Header("Score")]
    [SerializeField] private int pointsForNeakTa = 10;
    [SerializeField] private int pointsForTigerSpirit = 15;
    [SerializeField] private int pointsForDvarapala = 20;
    [SerializeField] private int pointsForYaksha = 50;

    [Header("Fury (Tvear 12)")]
    [SerializeField, Range(0f, 1f)] private float furyPerEnemy = 0.1f;   // 10 kills = full
    [SerializeField, Range(0f, 1f)] private float furyPerBoss = 0.25f;

    private int hp;
    private bool healthInitialized;
    private int score;
    private int combo;
    private int maxCombo;
    private int kills;
    private int tvearUsed;
    private float fury;

    private int lettersTyped;
    private int lettersCorrect;
    private int wpm;
    private int accuracy = 100;
    private float typingStartTime = -1f;

    private bool hudShown;
    private bool tvearPlaying;   // Added: true from ENTER until the punch lands

    // x1 normally, x2 at 10 combo, x3 at 20, x4 at 30 and above.
    private int Multiplier => Mathf.Min(4, 1 + combo / 10);

    private void Awake()
    {
        Instance = this;
        hp = maxHP;

        // Added: flash + strike sound on every correct letter (see TypingFeedback.cs).
        if (GetComponent<TypingFeedback>() == null)
        {
            gameObject.AddComponent<TypingFeedback>();
        }

        // Added: screen animation for Tvear 12 (see KramaFuryEffect.cs).
        if (GetComponent<KramaFuryEffect>() == null)
        {
            gameObject.AddComponent<KramaFuryEffect>();
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void OnEnable()
    {
        StartMenu.OnPlay += InitializeHealth;
        enemy.OnDefeated += HandleEnemyDefeated;
        enemy.OnLetterTyped += HandleLetterTyped;
    }

    private void OnDisable()
    {
        StartMenu.OnPlay -= InitializeHealth;
        enemy.OnDefeated -= HandleEnemyDefeated;
        enemy.OnLetterTyped -= HandleLetterTyped;
    }

    private void InitializeHealth(Difficulty difficulty, string playerName)
    {
        if (healthInitialized)
        {
            return;
        }

        maxHP = Mathf.Max(1, Mathf.RoundToInt(maxHP * GetHealthMultiplier(difficulty)));
        hp = maxHP;
        healthInitialized = true;
        RefreshHud();
    }

    private void Update()
    {
        if (!StartMenu.GameStarted || GameUI.IsPaused || GameUI.IsGameOver)
        {
            return;
        }

        // GameUI fills the HUD with default numbers in its own Start(), so show ours once the fight begins.
        if (!hudShown)
        {
            hudShown = true;
            RefreshHud();
        }

        // Tvear 12: when fury is full, Enter defeats enemies currently visible on screen.
        Keyboard keyboard = Keyboard.current;
        bool enterPressed = keyboard != null &&
            (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame);
        // Changed: Kun turns into Hanuman first (PlayTvear12), and the enemies fall as he charges through them.
        if (fury >= 1f && enterPressed && !tvearPlaying && enemy.FindVisibleEnemies().Count > 0)
        {
            StartCoroutine(PlayTvear12());
        }
    }

    // Added: empties the fury meter, plays the ultimate, then defeats each enemy as Hanuman reaches it.
    private IEnumerator PlayTvear12()
    {
        tvearPlaying = true;
        fury = 0f;
        tvearUsed++;
        RefreshHud();

        KramaFuryEffect effect = GetComponent<KramaFuryEffect>();
        effect.Play();
        GetComponent<TypingFeedback>().PlayUltimate();   // Added: ultimate sound

        for (float time = 0f; time < KramaFuryEffect.HitTime; time += Time.deltaTime)
        {
            enemy.DefeatVisibleEnemies(effect.FistX);
            yield return null;
        }

        enemy.DefeatVisibleEnemies();   // the last punch gets everyone still on screen
        tvearPlaying = false;
    }

    // ---------------- Damage ----------------

    // Called by enemy.cs when an enemy hits the player. Boss hits do double damage.
    public void TakeHit(bool fromBoss)
    {
        // Changed: Kun can't be hurt between ENTER and the Tvear 12 punch.
        if (!StartMenu.GameStarted || GameUI.IsGameOver || hp <= 0 || tvearPlaying)
        {
            return;
        }

        int damage = GetDamagePerHit();
        if (fromBoss)
        {
            damage *= 2;
        }

        hp = Mathf.Max(0, hp - damage);
        combo = 0;   // getting hit breaks the combo

        // Play Kun's block animation when hit by an enemy.
        if (GameUI.Instance != null && GameUI.Instance.player != null)
        {
            PlayerController player = GameUI.Instance.player.GetComponent<PlayerController>();
            if (player != null)
            {
                player.PlayBlock();
            }
        }

        // Added: enemy attack sound.
        TypingFeedback feedback = GetComponent<TypingFeedback>();
        if (feedback != null)
        {
            feedback.PlayEnemyAttack(fromBoss);
        }
        RefreshHud();

        if (hp == 0)
        {
            EndGame();
        }
    }

    // Matches the start menu text: light / standard / heavy damage.
    private static int GetDamagePerHit()
    {
        switch (StartMenu.SelectedDifficulty)
        {
            case Difficulty.Apprentice: return 5;
            case Difficulty.Grandmaster: return 20;
            default: return 10;
        }
    }

    // ---------------- Kills and typing ----------------

    private void HandleEnemyDefeated(enemy defeatedEnemy)
    {
        if (GameUI.IsGameOver)
        {
            return;
        }

        kills++;
        combo++;
        maxCombo = Mathf.Max(maxCombo, combo);

        int basePoints = GetPointsForEnemy(defeatedEnemy.EnemyType);
        int points = basePoints * Multiplier;
        score += points;

        // Changed: enemies defeated by Tvear 12 give no fury. Their death animation ends after the meter
        // was emptied, so they used to fill it straight back up.
        if (!defeatedEnemy.DefeatedByTvear)
        {
            float furyGain = defeatedEnemy.IsBoss ? furyPerBoss : furyPerEnemy;
            fury = Mathf.Min(1f, fury + furyGain);
        }

        if (GameUI.Instance != null)
        {
            GameUI.Instance.Popup(defeatedEnemy.transform.position, "+" + points);
        }
        RefreshHud();
    }

    private int GetPointsForEnemy(int enemyType)
    {
        switch (enemyType)
        {
            case 0: return pointsForNeakTa;
            case 1: return pointsForTigerSpirit;
            case 2: return pointsForDvarapala;
            case 3: return pointsForYaksha;
            default:
                Debug.LogError("Unknown enemy type " + enemyType + " defeated.");
                return 0;
        }
    }

    private static float GetHealthMultiplier(Difficulty difficulty)
    {
        switch (difficulty)
        {
            case Difficulty.Apprentice: return 1.2f;
            case Difficulty.Grandmaster: return 0.8f;
            default: return 1f;
        }
    }

    private void HandleLetterTyped(bool correct)
    {
        if (typingStartTime < 0f)
        {
            typingStartTime = Time.time;
        }

        lettersTyped++;
        if (correct)
        {
            lettersCorrect++;
        }

        // WPM: every 5 correct letters count as one word. At least 1 second, so the first letter is not huge.
        float minutes = Mathf.Max(Time.time - typingStartTime, 1f) / 60f;
        wpm = Mathf.RoundToInt(lettersCorrect / 5f / minutes);
        accuracy = Mathf.RoundToInt(100f * lettersCorrect / lettersTyped);

        if (GameUI.Instance != null)
        {
            GameUI.Instance.SetStats(wpm, accuracy);
        }

        // A wrong letter breaks the combo.
        if (!correct && combo > 0)
        {
            combo = 0;
            RefreshHud();
        }
    }

    // ---------------- HUD and game over ----------------

    private void RefreshHud()
    {
        GameUI ui = GameUI.Instance;
        if (ui == null)
        {
            return;
        }

        ui.SetHP(hp, maxHP);
        ui.SetScore(score, Multiplier);
        ui.SetCombo(combo);
        ui.SetFury(fury);
    }

    private void EndGame()
    {
        if (GameUI.Instance == null)
        {
            return;
        }

        GameUI.GameResult result = new GameUI.GameResult
        {
            score = score,
            wpm = wpm,
            accuracy = accuracy,
            maxCombo = maxCombo,
            wavesCleared = Mathf.Max(0, spawner.CurrentWave - 1),
            enemiesDefeated = kills,
            tvearUsed = tvearUsed,
            waveReached = spawner.CurrentWave
        };
        GameUI.Instance.ShowGameOver(result);
    }
}
