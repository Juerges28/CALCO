using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    public static event System.Action<int, int> HealthChanged;
    public static event System.Action<string> Died;
    public static event System.Action Damaged;

    // Modo demostracion: se puede recorrer el nivel sin morir.
    public static bool Invulnerable;

    public int maxHealth = 4;
    public float invulnerabilityTime = 1f;

    public int health { get; private set; }

    float invulnerableUntil;

    void Start()
    {
        maxHealth += Upgrades.ExtraHealth;
        health = maxHealth;
        HealthChanged?.Invoke(health, maxHealth);
    }

    // Sube la vida maxima y cura lo mismo (perks de altar).
    public void AddMaxHealth(int amount)
    {
        maxHealth += amount;
        health = Mathf.Min(maxHealth, health + amount);
        HealthChanged?.Invoke(health, maxHealth);
    }

    public void TakeDamage(int amount, string cause)
    {
        if (health <= 0 || Invulnerable) return;
        if (Time.time < invulnerableUntil) return;

        health = Mathf.Max(0, health - amount);
        invulnerableUntil = Time.time + invulnerabilityTime;

        HealthChanged?.Invoke(health, maxHealth);
        Damaged?.Invoke();
        Sfx.Play(Sfx.Hurt);

        if (health == 0) Died?.Invoke(cause);
    }
}
