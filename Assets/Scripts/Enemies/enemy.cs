using UnityEngine;

public class enemy : MonoBehaviour
{
    // Neak Ta position Y= -2.87
    // Tiger Spirit position Y= -2.85
    // Dvarapala position Y= -2.63
    // Yaksha position Y= -2.40
    [SerializeField] private int enemyType; // 0=Neak Ta, 1=Tiger Spirit, 2=Dvarapala, 3=Yaksha

    private Animator animator;
    private float yPos;
    private float speedNeakTa = 0.5f;
    private float speedTigerSpirit = 1f;
    private float speedDvarapala = 0.5f;
    private float speedYaksha = 0.5f;
    private bool isStopped;

    private void Awake()
    {
        animator = GetComponent<Animator>();
    }

    void SetEnemyPosition()
    {
        switch (enemyType)
        {
            case 0:
                yPos = -2.87f;
                break;
            case 1:
                yPos = -2.85f;
                break;
            case 2:
                yPos = -2.63f;
                break;
            case 3:
                yPos = -2.40f;
                break;
        }
        transform.position = new Vector3(transform.position.x, yPos, transform.position.z);
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        SetEnemyPosition();

        if (animator != null)
        {
            animator.SetBool("isWalk", true);
        }
    }

    // Update is called once per frame
    void Update()
    {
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
        transform.position = new Vector3(transform.position.x - speed * Time.deltaTime, transform.position.y, transform.position.z);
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
    }
}
