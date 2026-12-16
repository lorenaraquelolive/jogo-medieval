using UnityEngine;

// Câmera de jogo: segue o cavaleiro com suavização (SmoothDamp), olha à frente na
// direção do movimento, respeita os limites da fase e tem tremor de tela (screen shake).
public class CameraFollow : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private Vector3 offset = new Vector3(0f, 2.8f, -16f);
    [SerializeField] private float smoothTime = 0.16f;

    [Header("Olhar à frente")]
    [SerializeField] private float lookAhead = 2.5f;
    [SerializeField] private float lookAheadSmooth = 3f;

    [Header("Limites da fase")]
    [SerializeField] private bool useBounds = true;
    [SerializeField] private Vector2 minBounds = new Vector2(-10f, -0.5f);
    [SerializeField] private Vector2 maxBounds = new Vector2(98f, 8f);

    private static CameraFollow instance;
    private Rigidbody2D targetBody;
    private Vector3 basePosition;
    private Vector3 velocity;
    private float currentLook;
    private float shakeTimer;
    private float shakeDuration = 0.1f;
    private float shakeMagnitude;

    private void Awake()
    {
        instance = this;
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            instance = null;
        }
    }

    private void Start()
    {
        if (target != null)
        {
            targetBody = target.GetComponent<Rigidbody2D>();
        }

        SnapToTarget();
    }

    public void SetTarget(Transform t)
    {
        target = t;
        targetBody = t != null ? t.GetComponent<Rigidbody2D>() : null;
    }

    // Tremor de tela: intensidade em unidades do mundo, duração em segundos.
    public static void Shake(float magnitude, float duration)
    {
        if (instance == null)
        {
            return;
        }

        if (instance.shakeTimer > 0f && magnitude < instance.shakeMagnitude)
        {
            return;
        }

        instance.shakeMagnitude = magnitude;
        instance.shakeDuration = Mathf.Max(0.01f, duration);
        instance.shakeTimer = instance.shakeDuration;
    }

    // Leva a câmera direto até o alvo (usado no respawn).
    public static void Snap()
    {
        if (instance != null)
        {
            instance.SnapToTarget();
        }
    }

    public void SnapToTarget()
    {
        if (target == null)
        {
            basePosition = transform.position;
            return;
        }

        currentLook = 0f;
        velocity = Vector3.zero;
        basePosition = Desired(0f);
        transform.position = basePosition;
    }

    private Vector3 Desired(float look)
    {
        Vector3 d = new Vector3(target.position.x + offset.x + look, target.position.y + offset.y, offset.z);
        if (useBounds)
        {
            d.x = Mathf.Clamp(d.x, minBounds.x, maxBounds.x);
            d.y = Mathf.Clamp(d.y, minBounds.y, maxBounds.y);
        }

        return d;
    }

    private void LateUpdate()
    {
        if (target == null)
        {
            return;
        }

        float vx = targetBody != null ? targetBody.linearVelocity.x : 0f;
        float desiredLook = Mathf.Clamp(vx / 12f, -1f, 1f) * lookAhead;
        currentLook = Mathf.Lerp(currentLook, desiredLook, lookAheadSmooth * Time.deltaTime);

        basePosition = Vector3.SmoothDamp(basePosition, Desired(currentLook), ref velocity, smoothTime);

        Vector3 shake = Vector3.zero;
        if (shakeTimer > 0f)
        {
            shakeTimer -= Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(shakeTimer / shakeDuration);
            Vector2 r = Random.insideUnitCircle * shakeMagnitude * k;
            shake = new Vector3(r.x, r.y, 0f);
        }

        transform.position = basePosition + shake;
    }
}
