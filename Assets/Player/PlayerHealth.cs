using System;
using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    [SerializeField] private int maxHealth = 5;

    private int currentHealth;
    private bool isDead;

    public int CurrentHealth => currentHealth;
    public int MaxHealth => maxHealth;
    public bool IsDead => isDead;

    // Outros scripts (ex: GameManager) escutam estes eventos em vez de checar a vida todo frame.
    public event Action OnDeath;
    public event Action<int, int> OnHealthChanged; // (atual, máximo)

    void Start()
    {
        currentHealth = maxHealth;
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    public void TakeDamage(int amount)
    {
        if (isDead) return;

        currentHealth = Mathf.Max(0, currentHealth - amount);
        Debug.Log($"Jogador tomou {amount} de dano ({currentHealth}/{maxHealth})");
        OnHealthChanged?.Invoke(currentHealth, maxHealth);

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    void Die()
    {
        isDead = true;
        Debug.Log("Jogador morreu");

        // O jogo trava o cursor durante o gameplay - libera pra dar pra clicar no menu de derrota.
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        OnDeath?.Invoke();
    }
}
