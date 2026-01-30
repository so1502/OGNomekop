using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    public int maxHP = 3;
    private int currentHP;

    void Start()
    {
        ResetHealth();  // beim ersten Start initialisieren
    }

    public void ResetHealth()          // ← NEU
    {
        currentHP = maxHP;
        UIManager.Instance?.UpdateHP(currentHP);
        Debug.Log("Player HP reset to: " + currentHP);
    }

    public void TakeHit()
    {
        currentHP--;
        UIManager.Instance?.UpdateHP(currentHP);
        Debug.Log("Player HIT! HP now: " + currentHP);
        UIManager.Instance?.DoHitFlash();   // ← Screen-Flash auslösen


        if (currentHP <= 0)
        {
            Debug.Log("Player DEAD -> Game Over");
            GameManager.Instance.PlayerDied();
        }
    }

    public void Heal(int amount)
    {
        currentHP += amount;
        if (currentHP > maxHP) currentHP = maxHP;
        UIManager.Instance?.UpdateHP(currentHP);
        Debug.Log("Player Healed! HP now: " + currentHP);
    }
}
