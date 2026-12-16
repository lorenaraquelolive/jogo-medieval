using UnityEngine;
using UnityEngine.InputSystem;

// Pausa o jogo com a tecla P (congela o tempo, os sons e o controle do cavaleiro).
public class PauseMenu : MonoBehaviour
{
    [SerializeField] private GameObject painel;

    private bool pausado;
    private PlayerController jogador;

    private void Start()
    {
        jogador = FindAnyObjectByType<PlayerController>();
        if (painel != null)
        {
            painel.SetActive(false);
        }
    }

    private void Update()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null || !kb.pKey.wasPressedThisFrame)
        {
            return;
        }

        if (GameManager.Instance != null && GameManager.Instance.IsGameOver)
        {
            return;
        }

        Alternar();
    }

    public void Alternar()
    {
        pausado = !pausado;
        Time.timeScale = pausado ? 0f : 1f;
        AudioListener.pause = pausado;

        if (jogador != null)
        {
            jogador.SetControlEnabled(!pausado);
        }

        if (painel != null)
        {
            painel.SetActive(pausado);
        }
    }

    private void OnDestroy()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
    }
}
