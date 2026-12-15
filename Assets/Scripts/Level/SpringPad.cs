using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class SpringPad : MonoBehaviour
{
    [SerializeField] private Vector2 launchForce = new Vector2(0f, 20f);
    [SerializeField] private float cooldown = 0.25f;

    private float nextUseTime;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (Time.time < nextUseTime)
        {
            return;
        }

        PlayerController player = other.GetComponent<PlayerController>();
        if (player != null)
        {
            player.Launch(launchForce);
            nextUseTime = Time.time + cooldown;
        }
    }
}
