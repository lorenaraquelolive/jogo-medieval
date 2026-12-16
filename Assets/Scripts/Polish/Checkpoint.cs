using UnityEngine;

// Ponto de retorno. Ao cair no abismo, o cavaleiro renasce no último checkpoint ativado.
public class Checkpoint : MonoBehaviour
{
    public static Vector3 PontoDeRetorno { get; private set; }

    [SerializeField] private bool pontoInicial;
    [SerializeField] private Renderer bandeira;
    [SerializeField] private Material materialAtivo;
    [SerializeField] private Light luz;

    private bool ativo;

    private void Awake()
    {
        if (pontoInicial)
        {
            PontoDeRetorno = transform.position;
            ativo = true;
        }
        else if (luz != null)
        {
            luz.enabled = false;
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (ativo || !other.CompareTag("Player"))
        {
            return;
        }

        ativo = true;
        PontoDeRetorno = transform.position + Vector3.up * 1.2f;

        if (bandeira != null && materialAtivo != null)
        {
            bandeira.sharedMaterial = materialAtivo;
        }

        if (luz != null)
        {
            luz.enabled = true;
        }

        if (FXLibrary.Instance != null)
        {
            FXLibrary.Tocar(FXLibrary.Instance.checkpoint, 0.9f, 0f);
        }

        FXLibrary.Explosao(transform.position + Vector3.up * 3f, new Color(1f, 0.75f, 0.3f), 30, 4f, 0.2f, 1f, -0.3f);
    }
}
