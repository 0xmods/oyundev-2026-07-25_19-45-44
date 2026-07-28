using UnityEngine;

public class SentryRobotController : MonoBehaviour
{
    public float rotationSpeed = 90f;
    public float shootCooldown = 1.5f;
    public float health = 100f;
    public float lowHealthThreshold = 30f;
    public GameObject healthItemPrefab;
    public float shootAngle = 30f; // Angle at which the turret shoots
    
    private float lastShotTime;
    private bool isRotating = true;
    
    void Update()
    {
        // Continuous rotation
        if (isRotating)
        {
            transform.Rotate(0, rotationSpeed * Time.deltaTime, 0);
        }
        
        // Shooting logic
        if (Time.time - lastShotTime > shootCooldown)
        {
            Shoot();
            lastShotTime = Time.time;
        }
        
        // Health check
        if (health <= lowHealthThreshold)
        {
            UseHealthItem();
        }
    }
    
    void Shoot()
    {
        // Calculate direction with specified angle
        Vector3 direction = Quaternion.Euler(0, shootAngle, 0) * transform.forward;
        
        // Create a raycast to check for targets
        if (Physics.Raycast(transform.position, direction, out RaycastHit hit, 20f))
        {
            // Deal damage to enemy (assuming hit object has health component)
            var health = hit.collider.GetComponent<EnemyHealth>();
            if (health != null)
            {
                health.TakeDamage(20f);
            }
        }
    }
    
    void UseHealthItem()
    {
        // Instantiate health item at current position
        Instantiate(healthItemPrefab, transform.position, Quaternion.identity);
        health = Mathf.Min(100f, health + 50f); // Restore health
    }
    
    // Call this method to stop rotation (e.g., when targeting)
    public void StopRotation()
    {
        isRotating = false;
    }
}

// Simple health component for demonstration
public class EnemyHealth : MonoBehaviour
{
    public float currentHealth = 100f;
    
    public void TakeDamage(float damage)
    {
        currentHealth -= damage;
        if (currentHealth <= 0)
        {
            Die();
        }
    }
    
    void Die()
    {
        // Handle death (e.g., destroy object, play animation)
        Destroy(gameObject);
    }
}
