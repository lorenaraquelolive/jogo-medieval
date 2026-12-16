using UnityEngine;

// Efeito visual e sonoro ao coletar moedas e itens (fica junto do RingCollectible / CollectibleItem).
public class PickupFX : MonoBehaviour
{
    public enum Tipo { Moeda, Item }

    [SerializeField] private Tipo tipo = Tipo.Moeda;
    [SerializeField] private Color cor = new Color(1f, 0.82f, 0.3f);

    private bool coletado;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (coletado || !other.CompareTag("Player"))
        {
            return;
        }

        if (tipo == Tipo.Item && other.GetComponent<InventorySystem>() == null)
        {
            return;
        }

        coletado = true;

        if (tipo == Tipo.Moeda)
        {
            FXLibrary.TocarMoeda();
            FXLibrary.Explosao(transform.position, cor, 10, 3.5f, 0.16f, 0.45f, -0.3f);
        }
        else
        {
            if (FXLibrary.Instance != null)
            {
                FXLibrary.Tocar(FXLibrary.Instance.item, 0.9f, 0f);
            }

            FXLibrary.Explosao(transform.position, cor, 26, 5f, 0.22f, 0.8f, -0.2f);
        }
    }
}
