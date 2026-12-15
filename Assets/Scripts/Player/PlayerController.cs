using UnityEngine;
using UnityEngine.InputSystem;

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

    void Update()
    {

        if (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame)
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
