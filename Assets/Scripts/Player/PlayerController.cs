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
    private float returnTimer = 0f;
    private int comboIndex = 0;

    void Awake()
    {
        animator = GetComponent<Animator>();
        playerCollider = GetComponent<Collider2D>();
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

        transform.position = Vector3.MoveTowards(transform.position, homePosition, returnSpeed);

        if (transform.position == homePosition)
        {
            playerCollider.enabled = true;
        }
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
            playerCollider.enabled = false;

            float targetX = Mathf.Max(homePosition.x, target.transform.position.x - strikeOffset);
            transform.position = new Vector3(targetX, homePosition.y, homePosition.z);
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
}
