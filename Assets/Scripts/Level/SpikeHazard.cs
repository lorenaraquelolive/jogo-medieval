using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class SpikeHazard : MonoBehaviour
{
    [SerializeField] private int damage = 1;

    private void OnTriggerEnter2D(Collider2D other)
    {
        PlayerHealth health = other.GetComponent<PlayerHealth>();
        if (health == null)
        {
            return;
        }

        Vector2 direction = ((Vector2)other.transform.position - (Vector2)transform.position).normalized;
        if (direction.sqrMagnitude < 0.001f)
        {
            direction = Vector2.up;
        }

        direction.y = Mathf.Max(direction.y, 0.5f);
        health.TakeDamage(damage, direction.normalized);
    }
}
