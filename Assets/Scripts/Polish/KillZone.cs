using UnityEngine;

// Abismo: quem cai perde 1 de vida e renasce no último checkpoint.
public class KillZone : MonoBehaviour
{
    [SerializeField] private int dano = 1;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player"))
        {
            return;
        }

        PlayerHealth vida = other.GetComponent<PlayerHealth>();
        Rigidbody2D rb = other.GetComponent<Rigidbody2D>();

        if (vida != null)
        {
            vida.TakeDamage(dano, Vector2.up);
            if (vida.IsDead)
            {
                return;
            }
        }

        Vector3 p = Checkpoint.PontoDeRetorno;
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.position = p;
        }

        other.transform.position = p;
        CameraFollow.Snap();
        FXLibrary.Explosao(p + Vector3.up * 0.5f, new Color(0.5f, 0.85f, 1f), 24, 4f, 0.2f, 0.7f, -0.3f);
    }
}
