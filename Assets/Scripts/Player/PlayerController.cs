using UnityEngine;

public class PlayerController : MonoBehaviour
{
  
    private string[] comboMoves =
    {
        "Kun_BatDai",
        "Kun_KaengBat",
        "Kun_JungkongHaoh",
        "Kun_ToatBat",
        "Kun_KroperBatKantuoy"
    };

    private Animator animator;
    private int comboIndex = 0;
  
    void Start()
    {
        animator = GetComponent<Animator>();
    }

    // Changed: the old Update() attacked on ANY key. Now Kun attacks only on a correct letter.
    // enemy.cs decides if a letter is correct and fires OnLetterTyped.
    void OnEnable()
    {
        enemy.OnLetterTyped += OnLetterTyped;
    }

    void OnDisable()
    {
        enemy.OnLetterTyped -= OnLetterTyped;
    }

    void OnLetterTyped(bool correct)
    {
        if (correct)
        {
            PerformStrike();
        }
    }

    public void PerformStrike()
    {
        string moveName = comboMoves[comboIndex];
        animator.Play(moveName, 0, 0f);
        comboIndex++;
        if (comboIndex >= comboMoves.Length)
        {
            comboIndex = 0;
        }
    }
}
