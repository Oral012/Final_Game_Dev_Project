using UnityEngine;

// Connects Kun to enemy.OnLetterTyped: dashes to the locked enemy on each correct letter,
// cycles through 5 Kun Lbokator strikes, and slides back to homePosition when you pause.
public class PlayerController : MonoBehaviour
{
    [SerializeField] private float strikeOffset = 1.6f;
    [SerializeField] private float returnDelay = 0.25f;
    [SerializeField] private float returnSpeed = 0.2f;

    // The 5 fighting animation names (must match the state names in Player_Controller)
    private string[] comboMoves =
    {
        "Kun_BatDai",
        "Kun_KaengBat",
        "Kun_JungkongHaoh",
        "Kun_ToatBat",
        "Kun_KroperBatKantuoy"
    };

    private Animator animator;
    private Collider2D playerCollider;
    private Vector3 homePosition;
    private Vector2 colliderOffset; // Added: where the collider sits on Kun normally
    private float returnTimer = 0f;
    private int comboIndex = 0;

    void Awake()
    {
        animator = GetComponent<Animator>();
        playerCollider = GetComponent<Collider2D>();
        colliderOffset = playerCollider.offset; // Added
    }

    void Start()
    {
        homePosition = transform.position;
    }

    void OnEnable()
    {
        enemy.OnLetterTyped += HandleLetterTyped;
    }

    void OnDisable()
    {
        enemy.OnLetterTyped -= HandleLetterTyped;
    }

    void Update()
    {
           

            if (returnTimer > 0f)
            {
                returnTimer -= 1f / 120f;
                return;
            }

        MoveTo(Vector3.MoveTowards(transform.position, homePosition, returnSpeed));
    }

    // Changed: the collider used to be turned off while Kun strikes, so enemies could walk past him.
    // Now it stays on and stays at homePosition, and only the picture of Kun dashes.
    private void MoveTo(Vector3 position)
    {
        transform.position = position;
        float awayFromHome = (homePosition.x - position.x) / transform.lossyScale.x;
        playerCollider.offset = colliderOffset + new Vector2(awayFromHome, 0f);
    }

    private void HandleLetterTyped(bool correct)
    {
        // Do nothing on wrong letters
        if (!correct)
        {
            return;
        }

        PerformStrike(enemy.LastHitTarget);
    }

    public void PerformStrike(enemy target)
    {
        if (target != null)
        {
            float targetX = Mathf.Max(homePosition.x, target.transform.position.x - strikeOffset);
            MoveTo(new Vector3(targetX, homePosition.y, homePosition.z)); // Changed
        }

        string moveName = comboMoves[comboIndex];
        animator.Play(moveName, 0, 0f);

        comboIndex++;
        if (comboIndex >= comboMoves.Length)
        {
            comboIndex = 0;
        }

        returnTimer = returnDelay;
    }

    public void PlayBlock()
    {
        animator.Play("Kun_Karpear", 0, 0f);
    }
}
