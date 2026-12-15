using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
public class FallingBridge : MonoBehaviour
{
    [SerializeField] private float fallDelay = 0.5f;
    [SerializeField] private float respawnDelay = 3f;
    [SerializeField] private float fallGravityScale = 3f;

    private Rigidbody2D rb;
    private Collider2D col;
    private Vector3 startPosition;
    private Quaternion startRotation;
    private bool isTriggered;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();
        startPosition = transform.position;
        startRotation = transform.rotation;
        rb.bodyType = RigidbodyType2D.Kinematic;
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (isTriggered || !collision.gameObject.CompareTag("Player"))
        {
            return;
        }

        if (collision.contactCount > 0 && collision.GetContact(0).normal.y < -0.5f)
        {
            StartCoroutine(FallAndRespawnRoutine());
        }
    }

    private IEnumerator FallAndRespawnRoutine()
    {
        isTriggered = true;

        yield return new WaitForSeconds(fallDelay);

        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = fallGravityScale;
        col.enabled = false;

        yield return new WaitForSeconds(respawnDelay);

        rb.linearVelocity = Vector2.zero;
        rb.angularVelocity = 0f;
        rb.bodyType = RigidbodyType2D.Kinematic;
        transform.position = startPosition;
        transform.rotation = startRotation;
        col.enabled = true;
        isTriggered = false;
    }
}
