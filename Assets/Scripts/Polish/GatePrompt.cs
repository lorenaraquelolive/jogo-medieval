using TMPro;
using UnityEngine;

// Dica flutuante acima do Portão do Trono e reação quando ele abre
// (som de portão, tremor de tela e a luz dourada do trono acendendo).
public class GatePrompt : MonoBehaviour
{
    [SerializeField] private RoyalGate portao;
    [SerializeField] private TMP_Text texto;
    [SerializeField] private Light luzTrono;
    [SerializeField] private float intensidadeTrono = 6f;

    private InventorySystem jogador;
    private bool estavaAberto;
    private Vector3 posTexto;

    private void Start()
    {
        if (portao == null)
        {
            portao = GetComponent<RoyalGate>();
        }

        if (texto != null)
        {
            posTexto = texto.transform.localPosition;
            texto.gameObject.SetActive(false);
        }

        if (luzTrono != null)
        {
            luzTrono.intensity = 0f;
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        InventorySystem inv = other.GetComponent<InventorySystem>();
        if (inv != null)
        {
            jogador = inv;
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        InventorySystem inv = other.GetComponent<InventorySystem>();
        if (inv != null && inv == jogador)
        {
            jogador = null;
        }
    }

    private void Update()
    {
        if (portao == null)
        {
            return;
        }

        if (portao.IsOpen && !estavaAberto)
        {
            estavaAberto = true;
            if (FXLibrary.Instance != null)
            {
                FXLibrary.Tocar(FXLibrary.Instance.portao, 1f, 0f);
            }

            CameraFollow.Shake(0.22f, 1.3f);
        }

        if (estavaAberto && luzTrono != null)
        {
            luzTrono.intensity = Mathf.MoveTowards(luzTrono.intensity, intensidadeTrono, 4f * Time.deltaTime);
        }

        if (texto == null)
        {
            return;
        }

        bool mostrar = jogador != null && !portao.IsOpen;
        if (texto.gameObject.activeSelf != mostrar)
        {
            texto.gameObject.SetActive(mostrar);
        }

        if (mostrar)
        {
            texto.text = jogador.HasItem(ItemType.RoyalKey)
                ? "[E] Usar a Chave Real"
                : "Trancado... encontre a Chave Real";
            texto.transform.localPosition = posTexto + Vector3.up * Mathf.Sin(Time.time * 3f) * 0.08f;
        }
    }
}
