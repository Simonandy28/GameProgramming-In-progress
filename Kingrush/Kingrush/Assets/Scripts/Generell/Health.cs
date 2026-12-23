using System;
using UnityEngine;

public class Health : MonoBehaviour, IDamageable
{
    public int maxHealth = 100;
    public int currentHealth { get; private set; }
    public bool IsAlive => currentHealth > 0;

    private float damageReduction;
    public float DamageReduction
    {
        get => damageReduction;
        set => damageReduction = Mathf.Clamp01(value);
    }

    [Tooltip("If true, this GameObject is destroyed automatically when health reaches 0.")]
    public bool destroyOnDeath = true;

    public event Action<int, int> OnHealthChanged; 
    public event Action OnDeath;
    private void Start()
    {
        currentHealth = maxHealth;
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    public void TakeDamage(int damageAmount)
    {
        if (currentHealth <= 0 || damageAmount <= 0) return;

        int finalDamage = damageAmount;
        if (damageReduction > 0f)
        {
            finalDamage = damageReduction >= 1f
                ? 0
                : Mathf.Max(1, Mathf.RoundToInt(damageAmount * (1f - damageReduction)));
        }

        if (finalDamage <= 0) return;

        currentHealth -= finalDamage;
        
        OnHealthChanged?.Invoke(currentHealth, maxHealth);

        if (currentHealth <= 0)
        {
            currentHealth = 0;
            OnDeath?.Invoke(); 

            if (destroyOnDeath)
            {
                Destroy(gameObject);
            }
        }
    }
}