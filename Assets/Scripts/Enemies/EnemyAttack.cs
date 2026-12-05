using UnityEngine;

public class EnemyAttack : MonoBehaviour
{
    public int damage = 1;
    public float attackRange = 1.5f;
    public float attackCooldown = 1.5f;
    public string attackCause = "Un enemigo te atrapó";

    Transform player;
    PlayerHealth playerHealth;
    float cooldownTimer;

    void Update()
    {
        if (Time.timeScale == 0f) return;

        if (cooldownTimer > 0f) cooldownTimer -= Time.deltaTime;

        if (playerHealth == null)
        {
            GameObject found = GameObject.FindGameObjectWithTag("Player");
            if (found == null) return;

            player = found.transform;
            playerHealth = found.GetComponent<PlayerHealth>();
            if (playerHealth == null) return;
        }

        if (cooldownTimer > 0f) return;

        Vector3 offset = player.position - transform.position;
        offset.y = 0;

        if (offset.magnitude > attackRange) return;

        playerHealth.TakeDamage(damage, attackCause);
        cooldownTimer = attackCooldown;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.magenta;
        Gizmos.DrawWireSphere(transform.position, attackRange);
    }
}
