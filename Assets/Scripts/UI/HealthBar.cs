using UnityEngine;
using UnityEngine.UI;

public class HealthBar : MonoBehaviour
{
    public Image healthImage;
    public Sprite[] healthSprites;

    void OnEnable()
    {
        PlayerHealth.HealthChanged += Refresh;
    }

    void OnDisable()
    {
        PlayerHealth.HealthChanged -= Refresh;
    }

    void Refresh(int health, int maxHealth)
    {
        if (healthSprites == null || healthSprites.Length == 0) return;

        healthImage.sprite = healthSprites[Mathf.Clamp(health, 0, healthSprites.Length - 1)];
    }
}
