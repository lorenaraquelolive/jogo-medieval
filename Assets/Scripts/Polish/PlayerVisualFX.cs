using UnityEngine;

// "Game feel" do cavaleiro. Fica no filho "Visual" (que tem o SpriteRenderer, com o pivô nos pés):
// - estica ao pular e amassa ao aterrissar (squash & stretch);
// - balança e inclina para a frente ao correr;
// - deixa rastro no dash e com as Botas de Agilidade;
// - posiciona uma sombra no chão logo abaixo dele;
// - toca os sons de pulo, runa de salto, aterrissagem e dash.
public class PlayerVisualFX : MonoBehaviour
{
    [SerializeField] private Rigidbody2D body;
    [SerializeField] private SpriteRenderer sprite;
    [SerializeField] private Transform groundCheck;
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private float groundRadius = 0.35f;
    [SerializeField] private SpriteRenderer sombra;

    [Header("Ajustes")]
    [SerializeField] private float bobAltura = 0.14f;
    [SerializeField] private float bobVelocidade = 16f;
    [SerializeField] private float inclinacaoMax = 7f;
    [SerializeField] private Color corRastro = new Color(0.45f, 0.85f, 1f, 0.55f);

    private Vector3 basePos;
    private Vector3 baseScale;
    private Vector2 squash = Vector2.one;
    private bool estavaNoChao = true;
    private bool estavaRapido;
    private float vyAnterior;
    private float faseBob;
    private float timerRastro;
    private float inclinacao;
    private Color corSombra;

    private FXLibrary L => FXLibrary.Instance;

    private void Awake()
    {
        basePos = transform.localPosition;
        baseScale = transform.localScale;

        if (body == null)
        {
            body = GetComponentInParent<Rigidbody2D>();
        }

        if (sprite == null)
        {
            sprite = GetComponent<SpriteRenderer>();
        }

        if (sombra != null)
        {
            corSombra = sombra.color;
        }
    }

    private void Update()
    {
        if (body == null)
        {
            return;
        }

        float dt = Time.deltaTime;
        if (dt <= 0f)
        {
            return;
        }

        Vector2 v = body.linearVelocity;
        bool noChao = groundCheck != null
            ? Physics2D.OverlapCircle(groundCheck.position, groundRadius, groundLayer) != null
            : Mathf.Abs(v.y) < 0.05f;

        Vector3 pes = groundCheck != null ? groundCheck.position : transform.position;

        // Pulo ou runa de salto (subida brusca)
        if (v.y > 8f && vyAnterior <= 2f)
        {
            if (v.y > 17f)
            {
                if (L != null) FXLibrary.Tocar(L.runa, 0.9f);
                squash = new Vector2(0.7f, 1.35f);
                FXLibrary.Explosao(pes, new Color(0.4f, 0.9f, 1f), 22, 5f, 0.2f, 0.7f, -0.2f);
            }
            else
            {
                if (L != null) FXLibrary.Tocar(L.pulo, 0.7f);
                squash = new Vector2(0.8f, 1.25f);
                FXLibrary.Explosao(pes, new Color(0.75f, 0.68f, 0.6f, 0.8f), 8, 2.5f, 0.25f, 0.45f, 0.4f, false);
            }
        }

        // Aterrissagem
        if (noChao && !estavaNoChao && vyAnterior < -4f)
        {
            float forca = Mathf.Clamp01(-vyAnterior / 25f);
            if (L != null) FXLibrary.Tocar(L.aterrissagem, 0.4f + 0.5f * forca);
            squash = new Vector2(1.1f + 0.35f * forca, 0.92f - 0.3f * forca);
            FXLibrary.Explosao(pes, new Color(0.7f, 0.64f, 0.56f, 0.7f), 6 + (int)(10 * forca),
                2f + 3f * forca, 0.28f, 0.5f, 0.3f, false);
            if (forca > 0.8f)
            {
                CameraFollow.Shake(0.18f, 0.18f);
            }
        }

        // Dash / velocidade muito alta: rastro
        bool rapido = Mathf.Abs(v.x) > 16f && Mathf.Abs(v.y) < 1.5f;
        if (rapido)
        {
            if (!estavaRapido && L != null) FXLibrary.Tocar(L.dash, 0.8f);
            timerRastro -= dt;
            if (timerRastro <= 0f)
            {
                FXLibrary.Rastro(sprite, corRastro, 0.25f);
                timerRastro = 0.03f;
            }
        }

        estavaRapido = rapido;

        // Volta suave do squash
        squash = Vector2.Lerp(squash, Vector2.one, 12f * dt);

        // Estica no ar conforme a velocidade vertical
        float estica = noChao ? 0f : Mathf.Clamp(Mathf.Abs(v.y) * 0.006f, 0f, 0.12f);

        // Corrida: balanço e inclinação para a frente
        float ritmo = Mathf.Clamp01(Mathf.Abs(v.x) / 12f);
        float bob = 0f;
        float alvoInclinacao = 0f;
        if (noChao && ritmo > 0.1f)
        {
            faseBob += bobVelocidade * ritmo * dt;
            bob = Mathf.Abs(Mathf.Sin(faseBob)) * bobAltura * ritmo;
            alvoInclinacao = -inclinacaoMax * ritmo;
        }
        else if (!noChao)
        {
            alvoInclinacao = -inclinacaoMax * 0.5f * ritmo;
        }

        inclinacao = Mathf.Lerp(inclinacao, alvoInclinacao, 10f * dt);

        transform.localPosition = basePos + new Vector3(0f, bob, 0f);
        transform.localScale = new Vector3(
            baseScale.x * squash.x * (1f - estica * 0.6f),
            baseScale.y * squash.y * (1f + estica),
            baseScale.z);
        transform.localRotation = Quaternion.Euler(0f, 0f, inclinacao);

        AtualizarSombra();

        estavaNoChao = noChao;
        vyAnterior = v.y;
    }

    // Sombra redonda no chão (fica parada no piso mesmo quando ele pula).
    private void AtualizarSombra()
    {
        if (sombra == null)
        {
            return;
        }

        RaycastHit2D hit = Physics2D.Raycast(body.position, Vector2.down, 14f, groundLayer);
        if (hit.collider == null)
        {
            Color c0 = corSombra;
            c0.a = 0f;
            sombra.color = c0;
            return;
        }

        float altura = Mathf.Max(0f, body.position.y - hit.point.y - 1f);
        float k = Mathf.Clamp01(1f - altura / 7f);
        sombra.transform.position = new Vector3(hit.point.x, hit.point.y + 0.03f, 0.05f);
        sombra.transform.localScale = new Vector3(1.9f * (0.5f + 0.5f * k), 0.45f * (0.5f + 0.5f * k), 1f);
        Color c = corSombra;
        c.a = corSombra.a * k;
        sombra.color = c;
    }
}
