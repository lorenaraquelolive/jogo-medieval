using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Reage aos eventos do jogo com efeitos: dano (tremor + flash vermelho + som),
// cura (flash verde), escudo, vitória e game over.
public class GameFeedback : MonoBehaviour
{
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private Image flashTela;

    private int vidaAnterior;
    private bool escudoAnterior;
    private Coroutine flashRotina;
    private GameManager gm;

    private FXLibrary L => FXLibrary.Instance;

    private void Start()
    {
        if (playerHealth == null)
        {
            playerHealth = FindAnyObjectByType<PlayerHealth>();
        }

        if (playerHealth != null)
        {
            vidaAnterior = playerHealth.CurrentHealth;
            playerHealth.OnHealthChanged += AoMudarVida;
            playerHealth.OnShieldChanged += AoMudarEscudo;
        }

        gm = GameManager.Instance;
        if (gm != null)
        {
            gm.OnVictory += AoVencer;
            gm.OnGameOver += AoPerder;
        }

        if (flashTela != null)
        {
            Color c = flashTela.color;
            c.a = 0f;
            flashTela.color = c;
        }
    }

    private void OnDestroy()
    {
        if (playerHealth != null)
        {
            playerHealth.OnHealthChanged -= AoMudarVida;
            playerHealth.OnShieldChanged -= AoMudarEscudo;
        }

        if (gm != null)
        {
            gm.OnVictory -= AoVencer;
            gm.OnGameOver -= AoPerder;
        }
    }

    private void AoMudarVida(int atual, int max)
    {
        Vector3 p = playerHealth.transform.position + Vector3.up * 0.5f;
        if (atual < vidaAnterior)
        {
            if (L != null) FXLibrary.Tocar(L.dano, 1f);
            CameraFollow.Shake(0.4f, 0.32f);
            Flash(new Color(0.85f, 0.05f, 0.05f, 0.45f), 0.35f);
            FXLibrary.Explosao(p, new Color(1f, 0.25f, 0.2f), 18, 5f, 0.2f, 0.6f, 0.8f);
        }
        else if (atual > vidaAnterior)
        {
            if (L != null) FXLibrary.Tocar(L.cura, 0.9f, 0f);
            Flash(new Color(0.2f, 0.9f, 0.35f, 0.25f), 0.4f);
            FXLibrary.Explosao(p, new Color(0.4f, 1f, 0.5f), 22, 3f, 0.2f, 0.9f, -0.4f);
        }

        vidaAnterior = atual;
    }

    private void AoMudarEscudo(bool ativo)
    {
        Vector3 p = playerHealth.transform.position + Vector3.up * 0.5f;
        if (ativo)
        {
            if (L != null) FXLibrary.Tocar(L.escudo, 0.9f, 0f);
            FXLibrary.Explosao(p, new Color(0.4f, 0.75f, 1f), 26, 4f, 0.2f, 0.8f, -0.2f);
        }
        else if (escudoAnterior)
        {
            if (L != null) FXLibrary.Tocar(L.dano, 0.6f, 0.02f, 1.6f);
            FXLibrary.Explosao(p, new Color(0.6f, 0.85f, 1f), 18, 6f, 0.18f, 0.5f, 0.5f);
        }

        escudoAnterior = ativo;
    }

    private void AoVencer()
    {
        FXLibrary.AbaixarAmbiente(0.12f, 1.5f);
        StartCoroutine(TocarDepois(L != null ? L.vitoria : null, 0.3f));
    }

    private void AoPerder()
    {
        if (L != null) FXLibrary.Tocar(L.gameOver, 1f, 0f);
        FXLibrary.AbaixarAmbiente(0.08f, 1.5f);
        Flash(new Color(0.3f, 0f, 0f, 0.5f), 1.2f);
    }

    private IEnumerator TocarDepois(AudioClip clip, float espera)
    {
        yield return new WaitForSeconds(espera);
        FXLibrary.Tocar(clip, 1f, 0f);
    }

    private void Flash(Color cor, float duracao)
    {
        if (flashTela == null)
        {
            return;
        }

        if (flashRotina != null)
        {
            StopCoroutine(flashRotina);
        }

        flashRotina = StartCoroutine(FlashRotina(cor, duracao));
    }

    private IEnumerator FlashRotina(Color cor, float duracao)
    {
        float t = 0f;
        while (t < duracao)
        {
            t += Time.unscaledDeltaTime;
            Color c = cor;
            c.a = cor.a * (1f - t / duracao);
            flashTela.color = c;
            yield return null;
        }

        Color fim = cor;
        fim.a = 0f;
        flashTela.color = fim;
    }
}
