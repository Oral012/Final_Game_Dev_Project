using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class enemy : MonoBehaviour
{
    public static event Action<enemy> OnDefeated;
    // Added: tells GameSession and PlayerController about each typed letter (true = correct, false = mistake).
    public static event Action<bool> OnLetterTyped;
    public static enemy LastHitTarget { get; private set; }
    // Added: tells TypingFeedback which enemy a correct letter hit, so it can flash it and play a sound.
    public static event Action<enemy> OnEnemyHit;

    // Neak Ta position Y= -2.95
    // Tiger Spirit position Y= -2.85
    // Dvarapala position Y= -2.65
    // Yaksha position Y= -2.39
    [SerializeField] private int enemyType; // 0=Neak Ta, 1=Tiger Spirit, 2=Dvarapala, 3=Yaksha
    [SerializeField] private TextAsset wordList;

    public bool IsBoss => enemyType == 3;
    public int EnemyType => enemyType;
    // Added: true when Tvear 12 defeated this enemy, so GameSession doesn't give fury back for it.
    public bool DefeatedByTvear { get; private set; }

    private Animator animator;
    private float yPos;
    private float speedNeakTa = 1.5f;
    private float speedTigerSpirit = 1.8f;
    private float speedDvarapala = 1f;
    private float speedYaksha = 0.8f;
    private bool isStopped;
    private bool isDead;
    private string word;
    private float waveSpeedMultiplier = 1f;

    // Added: how often an enemy hits the player while standing next to them.
    [SerializeField, Min(0.1f)] private float secondsBetweenAttacks = 1.5f;
    private bool attacking;

    private static readonly HashSet<enemy> activeEnemies = new HashSet<enemy>();
    private static readonly Dictionary<int, List<string>> wordsByType = new Dictionary<int, List<string>>();
    private static readonly Dictionary<int, List<int>> wordLengthsByType = new Dictionary<int, List<int>>();
    // Added: the Khmer spelling of each word (same position as in wordsByType), for Khmer typing practice.
    private static readonly Dictionary<int, List<string>> khmerWordsByType = new Dictionary<int, List<string>>();
    private static TextAsset cachedWordList;
    private static enemy inputOwner;
    private static enemy typingTarget;
    private static string typedWord = "";
    private Keyboard subscribedKeyboard;

    private void Awake()
    {
        animator = GetComponent<Animator>();
    }

    private void OnEnable()
    {
        activeEnemies.Add(this);
        if (inputOwner == null)
        {
            inputOwner = this;
        }

        if (inputOwner == this)
        {
            SubscribeToKeyboard();
        }
    }

    private void OnDisable()
    {
        activeEnemies.Remove(this);
        if (GameUI.Instance != null)
        {
            GameUI.Instance.HideWord(transform);
        }

        if (typingTarget == this)
        {
            typingTarget = null;
            typedWord = "";
            RefreshWordDisplays();
        }

        if (inputOwner == this)
        {
            UnsubscribeFromKeyboard();
            inputOwner = null;
            foreach (enemy activeEnemy in activeEnemies)
            {
                if (activeEnemy != null && activeEnemy.isActiveAndEnabled)
                {
                    inputOwner = activeEnemy;
                    inputOwner.SubscribeToKeyboard();
                    break;
                }
            }
        }
    }

    void SetEnemyPosition()
    {
        switch (enemyType)
        {
            case 0:
                yPos = -2.95f; // Changed: Neak Ta is as tall as Kun now, so his feet stay on the ground
                break;
            case 1:
                yPos = -2.85f;
                break;
            case 2:
                yPos = -2.65f; // Changed: Dvarapala is bigger now, so his feet stay on the ground
                break;
            case 3:
                yPos = -2.39f;
                break;
        }
        transform.position = new Vector3(transform.position.x, yPos, transform.position.z);
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        SetEnemyPosition();
        AssignWord();
        RefreshWordDisplays();

        if (animator != null)
        {
            animator.SetBool("isWalk", true);
        }
    }

    // Update is called once per frame
    void Update()
    {
        if (inputOwner == this)
        {
            SubscribeToKeyboard();
        }

        if (isStopped)
        {
            return;
        }

        float speed = 0;
        switch (enemyType)
        {
            case 0:
                speed = speedNeakTa;
                break;
            case 1:
                speed = speedTigerSpirit;
                break;
            case 2:
                speed = speedDvarapala;
                break;
            case 3:
                speed = speedYaksha;
                break;
        }
        transform.position = new Vector3(transform.position.x - speed * waveSpeedMultiplier * Time.deltaTime, transform.position.y, transform.position.z);
    }

    public void SetWaveSpeedMultiplier(float multiplier)
    {
        // Changed: was Mathf.Max(1f, ...). Lowered so Apprentice difficulty can make enemies slower than normal.
        waveSpeedMultiplier = Mathf.Max(0.1f, multiplier);
    }

    private void AssignWord()
    {
        if (!wordList)
        {
            Debug.LogError("Enemy requires the Bokator word-list CSV to be assigned.", this);
            return;
        }

        if (cachedWordList != wordList)
        {
            cachedWordList = wordList;
            wordsByType.Clear();
            wordLengthsByType.Clear();
            khmerWordsByType.Clear(); // Added
            ParseWordList(wordList.text);
        }

        if (!wordsByType.TryGetValue(enemyType, out List<string> availableWords) || availableWords.Count == 0)
        {
            Debug.LogError("The assigned word list has no words for enemy type " + enemyType + ".", this);
            return;
        }

        List<int> eligibleIndexes = new List<int>();
        wordLengthsByType.TryGetValue(enemyType, out List<int> wordLengths);
        int targetWordLength = StartMenu.SelectedDifficulty == Difficulty.Apprentice
            ? int.MaxValue
            : int.MinValue;

        if (wordLengths != null)
        {
            for (int i = 0; i < wordLengths.Count; i++)
            {
                if (StartMenu.SelectedDifficulty == Difficulty.Apprentice)
                {
                    targetWordLength = Mathf.Min(targetWordLength, wordLengths[i]);
                }
                else if (StartMenu.SelectedDifficulty == Difficulty.Grandmaster)
                {
                    targetWordLength = Mathf.Max(targetWordLength, wordLengths[i]);
                }
            }
        }

        for (int i = 0; i < availableWords.Count; i++)
        {
            if (StartMenu.SelectedDifficulty == Difficulty.Warrior || wordLengths == null ||
                (StartMenu.SelectedDifficulty == Difficulty.Apprentice && wordLengths[i] == targetWordLength) ||
                (StartMenu.SelectedDifficulty == Difficulty.Grandmaster && wordLengths[i] == targetWordLength))
            {
                eligibleIndexes.Add(i);
            }
        }

        // Keep the Khmer spelling aligned with the selected English word.
        int index = eligibleIndexes[UnityEngine.Random.Range(0, eligibleIndexes.Count)];
        word = availableWords[index];
        if (StartMenu.Typing == TypingMode.Khmer && khmerWordsByType.TryGetValue(enemyType, out List<string> khmerWords) &&
            !string.IsNullOrEmpty(khmerWords[index]))
        {
            word = khmerWords[index];
        }
    }

    private static void ParseWordList(string csv)
    {
        string[] lines = csv.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
        foreach (string line in lines)
        {
            string[] columns = line.Split(',');
            if (columns.Length < 3)
            {
                continue;
            }

            int type = GetEnemyType(columns[0].Trim());
            string entry = columns[2].Trim().Trim('"').ToUpperInvariant();
            if (type < 0 || string.IsNullOrEmpty(entry))
            {
                continue;
            }

            if (!wordsByType.TryGetValue(type, out List<string> entries))
            {
                entries = new List<string>();
                wordsByType.Add(type, entries);
            }

            entries.Add(entry);

            if (!wordLengthsByType.TryGetValue(type, out List<int> wordLengths))
            {
                wordLengths = new List<int>();
                wordLengthsByType.Add(type, wordLengths);
            }
            int.TryParse(columns[1].Trim(), out int wordLength);
            wordLengths.Add(wordLength);

            // Added: column 4 (khmer_script) holds the Khmer spelling.
            if (!khmerWordsByType.TryGetValue(type, out List<string> khmerEntries))
            {
                khmerEntries = new List<string>();
                khmerWordsByType.Add(type, khmerEntries);
            }
            khmerEntries.Add(columns.Length > 3 ? columns[3].Trim().Trim('"') : "");
        }
    }

    private static int GetEnemyType(string category)
    {
        if (string.Equals(category, "Neak Ta", StringComparison.OrdinalIgnoreCase)) return 0;
        if (string.Equals(category, "Spirit Tiger", StringComparison.OrdinalIgnoreCase)) return 1;
        if (string.Equals(category, "Guard", StringComparison.OrdinalIgnoreCase)) return 2;
        if (string.Equals(category, "Yaksha", StringComparison.OrdinalIgnoreCase)) return 3;
        return -1;
    }

    private void SubscribeToKeyboard()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || subscribedKeyboard == keyboard)
        {
            return;
        }

        UnsubscribeFromKeyboard();
        subscribedKeyboard = keyboard;
        subscribedKeyboard.onTextInput += OnTextInput;
    }

    private void UnsubscribeFromKeyboard()
    {
        if (subscribedKeyboard != null)
        {
            subscribedKeyboard.onTextInput -= OnTextInput;
            subscribedKeyboard = null;
        }
    }

    private static void OnTextInput(char character)
    {
        // Changed: was !char.IsLetter(character). IsTypingKey also lets Khmer keys through in Khmer practice.
        if (!StartMenu.GameStarted || GameUI.IsPaused || GameUI.IsGameOver || !IsTypingKey(character))
        {
            // Added (UI, 2026-12-25): a key from the other language (e.g. Latin letters while the words are Khmer)
            // shows "Switch your keyboard to ..." so the player knows why nothing happens. Typing logic unchanged.
            if (StartMenu.GameStarted && !GameUI.IsPaused && !GameUI.IsGameOver && GameUI.Instance != null)
            {
                GameUI.Instance.KeyboardHint(character);
            }
            return;
        }
        if (StartMenu.Typing != TypingMode.Khmer && KhmerWords.IsKhmer(character) && GameUI.Instance != null)
        {
            GameUI.Instance.KeyboardHint(character); // Added (UI, 2026-12-25): Khmer consonants count as letters, so hint here too
        }

        char typedCharacter = char.ToUpperInvariant(character);
        if (typingTarget != null && typingTarget.isActiveAndEnabled && !typingTarget.isDead)
        {
            string candidate = typedWord + typedCharacter;
            if (typingTarget.word.StartsWith(candidate, StringComparison.Ordinal))
            {
                OnEnemyHit?.Invoke(typingTarget); // Added
                enemy hitTarget = typingTarget;
                typedWord = candidate;
                if (candidate.Length == typingTarget.word.Length)
                {
                    enemy defeated = typingTarget;
                    typingTarget = null;
                    typedWord = "";
                    defeated.Die();
                }
                else
                {
                    hitTarget.PlayHit();
                }
                LastHitTarget = hitTarget;
                RefreshWordDisplays();
                OnLetterTyped?.Invoke(true); // Added
                return;
            }
        }

        typingTarget = FindMatchingEnemy(typedCharacter);
        typedWord = typingTarget != null ? typedCharacter.ToString() : "";
        LastHitTarget = typingTarget;
        RefreshWordDisplays();
        if (typingTarget != null)
        {
            OnEnemyHit?.Invoke(typingTarget); // Added: first letter of a new target is a hit too
            if (typingTarget.word.Length == 1)
            {
                enemy defeated = typingTarget;
                typingTarget = null;
                typedWord = "";
                defeated.Die();
            }
            else
            {
                typingTarget.PlayHit();
            }
        }
        OnLetterTyped?.Invoke(typingTarget != null); // Added: no enemy starts with this letter = mistake
    }

    // Changed: the search for visible enemies moved out of DefeatVisibleEnemies into its own method,
    // so GameSession can check that there is someone to hit before Kun leaps.
    // Tvear 12 only defeats enemies whose render bounds overlap the main camera's view.
    public static List<enemy> FindVisibleEnemies()
    {
        List<enemy> visibleEnemies = new List<enemy>();
        Camera camera = Camera.main;
        if (camera == null)
        {
            return visibleEnemies;
        }

        Plane[] cameraPlanes = GeometryUtility.CalculateFrustumPlanes(camera);
        foreach (enemy activeEnemy in activeEnemies)
        {
            if (activeEnemy == null || !activeEnemy.isActiveAndEnabled || activeEnemy.isDead)
            {
                continue;
            }

            Renderer enemyRenderer = activeEnemy.GetComponentInChildren<Renderer>();
            bool isVisible = enemyRenderer != null
                ? GeometryUtility.TestPlanesAABB(cameraPlanes, enemyRenderer.bounds)
                : IsPositionOnScreen(camera, activeEnemy.transform.position);
            if (isVisible)
            {
                visibleEnemies.Add(activeEnemy);
            }
        }

        return visibleEnemies;
    }

    // Changed: maxX lets Tvear 12 defeat enemies one by one as Hanuman reaches them (only those left of maxX).
    public static int DefeatVisibleEnemies(float maxX = float.PositiveInfinity)
    {
        List<enemy> visibleEnemies = FindVisibleEnemies(); // Changed
        visibleEnemies.RemoveAll(visibleEnemy => visibleEnemy.transform.position.x > maxX); // Added
        if (visibleEnemies.Contains(typingTarget))
        {
            typingTarget = null;
            typedWord = "";
        }

        foreach (enemy visibleEnemy in visibleEnemies)
        {
            visibleEnemy.DefeatedByTvear = true; // Added
            OnEnemyHit?.Invoke(visibleEnemy); // Added: flash and strike sound for each enemy Hanuman hits
            visibleEnemy.Die();
        }

        if (visibleEnemies.Count > 0)
        {
            RefreshWordDisplays();
        }

        return visibleEnemies.Count;
    }

    private static bool IsPositionOnScreen(Camera camera, Vector3 position)
    {
        Vector3 viewportPosition = camera.WorldToViewportPoint(position);
        return viewportPosition.z > 0f &&
            viewportPosition.x >= 0f && viewportPosition.x <= 1f &&
            viewportPosition.y >= 0f && viewportPosition.y <= 1f;
    }

    // Added: Khmer practice takes Khmer keys (letters, vowel signs and the ្ subscript key).
    // English practice takes letters, like before.
    private static bool IsTypingKey(char character)
    {
        if (StartMenu.Typing == TypingMode.Khmer)
        {
            return KhmerWords.IsKhmer(character);
        }
        return char.IsLetter(character);
    }

    private static enemy FindMatchingEnemy(char firstLetter)
    {
        enemy nearest = null;
        float nearestDistance = float.MaxValue;
        float playerX = GameUI.Instance != null && GameUI.Instance.player != null
            ? GameUI.Instance.player.position.x
            : 0f;

        foreach (enemy candidate in activeEnemies)
        {
            if (candidate == null || !candidate.isActiveAndEnabled || candidate.isDead ||
                string.IsNullOrEmpty(candidate.word) || candidate.word[0] != firstLetter)
            {
                continue;
            }

            float distance = Mathf.Abs(candidate.transform.position.x - playerX);
            if (distance < nearestDistance)
            {
                nearest = candidate;
                nearestDistance = distance;
            }
        }

        return nearest;
    }

    private static void RefreshWordDisplays()
    {
        GameUI ui = GameUI.Instance;
        if (ui == null)
        {
            return;
        }

        foreach (enemy activeEnemy in activeEnemies)
        {
            if (activeEnemy == null || !activeEnemy.isActiveAndEnabled || activeEnemy.isDead ||
                string.IsNullOrEmpty(activeEnemy.word))
            {
                continue;
            }

            bool isTarget = activeEnemy == typingTarget;
            ui.ShowWord(activeEnemy.transform, activeEnemy.word, isTarget ? typedWord.Length : 0, isTarget);
        }

        ui.SetTyping(typingTarget != null ? typingTarget.word : "", typingTarget != null ? typedWord.Length : 0);
    }

    private void PlayHit()
    {
        if (isDead || animator == null)
        {
            return;
        }

        animator.Play(GetStatePrefix() + "_Hit", 0, 0f);
    }

    private string GetStatePrefix()
    {
        switch (enemyType)
        {
            case 0: return "NeakTa";
            case 1: return "TigerSpirit";
            case 2: return "Dvarapala";
            case 3: return "Yaksha";
            default: return "";
        }
    }

    private void Die()
    {
        if (isDead)
        {
            return;
        }

        isDead = true;
        if (GameUI.Instance != null)
        {
            GameUI.Instance.HideWord(transform);
        }

        isStopped = true;
        if (animator == null)
        {
            Debug.LogWarning("Enemy has no Animator; removing it without a death animation.", this);
            CompleteDeath();
            return;
        }

        string deathState = GetDeathStatePath();
        int deathStateHash = Animator.StringToHash(deathState);
        if (!animator.HasState(0, deathStateHash))
        {
            Debug.LogError("Enemy Animator is missing death state '" + deathState + "'.", this);
            CompleteDeath();
            return;
        }

        animator.SetBool("isWalk", false);
        animator.SetBool("isDead", true);
        StartCoroutine(CompleteDeathAfterAnimation(deathStateHash));
    }

    // Added: the death pictures get shorter as the enemy falls, which left the body floating in the air.
    // This keeps the bottom of the picture on the ground. It runs after the animation changes the picture.
    private void LateUpdate()
    {
        if (!isDead)
        {
            return;
        }

        float groundY = enemyType == 1 ? -3.4f : -4f; // Tiger Spirit walks a little higher than the others
        float feetY = GetComponent<SpriteRenderer>().bounds.min.y;
        transform.position += new Vector3(0f, groundY - feetY, 0f);
    }

    private string GetDeathStatePath()
    {
        switch (enemyType)
        {
            case 0: return "Base Layer.NeakTa_Death";
            case 1: return "Base Layer.TigerSpirit_Death";
            case 2: return "Base Layer.Dvarapala_Death";
            case 3: return "Base Layer.Yaksha_Death";
            default: return "";
        }
    }

    private IEnumerator CompleteDeathAfterAnimation(int deathStateHash)
    {
        const float timeoutSeconds = 5f;
        float elapsed = 0f;

        while (elapsed < timeoutSeconds)
        {
            if (animator == null)
            {
                break;
            }

            AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);
            if (state.fullPathHash == deathStateHash && state.normalizedTime >= 1f)
            {
                break;
            }

            elapsed += Time.deltaTime;
            yield return null;
        }

        if (elapsed >= timeoutSeconds)
        {
            Debug.LogWarning("Enemy death animation did not finish in time; removing it.", this);
        }

        CompleteDeath();
    }

    private void CompleteDeath()
    {
        OnDefeated?.Invoke(this);
        Destroy(gameObject);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        StopIfPlayer(collision.gameObject);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        StopIfPlayer(other.gameObject);
    }

    private void StopIfPlayer(GameObject other)
    {
        if (!other.CompareTag("Player"))
        {
            return;
        }

        isStopped = true;
        if (animator != null)
        {
            animator.SetBool("isWalk", false);
        }

        // Added: start hitting the player.
        if (!attacking && !isDead)
        {
            attacking = true;
            StartCoroutine(AttackPlayer());
        }
    }

    // Added: hits the player once on arrival, then again every few seconds until this enemy is typed down.
    private IEnumerator AttackPlayer()
    {
        while (!isDead)
        {
            if (animator != null)
            {
                animator.Play(GetStatePrefix() + "_Attack", 0, 0f);
            }

            if (GameSession.Instance != null)
            {
                GameSession.Instance.TakeHit(IsBoss);
            }
            yield return new WaitForSeconds(secondsBetweenAttacks);
        }
    }
}
