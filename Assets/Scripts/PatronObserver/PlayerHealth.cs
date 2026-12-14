using System;
using UnityEngine;
using UnityEngine.InputSystem; // <-- Agrega esta librería arriba

public class PlayerHealth : MonoBehaviour
{
    [Header("Configuración")]
    [SerializeField] private int maxHealth = 100;
    private int currentHealth;

    public event Action<int, int> OnHealthChanged;
    public event Action<int> OnDamaged;
    public event Action<int> OnHealed;
    public event Action OnPlayerDied;

    private void Start()
    {
        currentHealth = maxHealth;
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    private void Update()
    {
        // Lectura compatible con el nuevo Input System
        if (Keyboard.current == null) return;

        if (Keyboard.current.dKey.wasPressedThisFrame) TakeDamage(20);
        if (Keyboard.current.hKey.wasPressedThisFrame) Heal(15);
    }

    public void TakeDamage(int amount)
    {
        if (currentHealth <= 0) return;

        currentHealth = Mathf.Max(0, currentHealth - amount);
        OnDamaged?.Invoke(amount);
        OnHealthChanged?.Invoke(currentHealth, maxHealth);

        if (currentHealth == 0)
        {
            OnPlayerDied?.Invoke();
        }
    }

    public void Heal(int amount)
    {
        if (currentHealth <= 0) return;

        currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
        OnHealed?.Invoke(amount);
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }
}