using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Telas de vitória e game over: mostra as estatísticas e oferece reiniciar ou voltar ao menu.
public class EndScreen : MonoBehaviour
{
    [SerializeField] private TMP_Text estatisticasVitoria;
    [SerializeField] private TMP_Text estatisticasDerrota;
    [SerializeField] private string cenaMenu = "MenuInicial";

    private GameManager gm;

    private void Start()
    {
        gm = GameManager.Instance;
        if (gm != null)
        {
            gm.OnVictory += MostrarVitoria;
            gm.OnGameOver += MostrarDerrota;
        }
    }

    private void OnDestroy()
    {
        if (gm != null)
        {
            gm.OnVictory -= MostrarVitoria;
            gm.OnGameOver -= MostrarDerrota;
        }
    }

    private void MostrarVitoria()
    {
        if (estatisticasVitoria != null && gm != null)
        {
            estatisticasVitoria.text = "Tempo: " + Formatar(gm.ElapsedTime) + "\nMoedas: " + gm.Rings;
        }
    }

    private void MostrarDerrota()
    {
        if (estatisticasDerrota != null && gm != null)
        {
            estatisticasDerrota.text = "Moedas coletadas: " + gm.Rings + "\nPressione R para tentar de novo";
        }
    }

    private static string Formatar(float s)
    {
        int m = Mathf.FloorToInt(s / 60f);
        int sec = Mathf.FloorToInt(s % 60f);
        int c = Mathf.FloorToInt((s * 100f) % 100f);
        return m.ToString("00") + ":" + sec.ToString("00") + "." + c.ToString("00");
    }

    private void Update()
    {
        if (gm == null || !gm.IsGameOver)
        {
            return;
        }

        Keyboard kb = Keyboard.current;
        if (kb != null && kb.rKey.wasPressedThisFrame)
        {
            Reiniciar();
        }
    }

    public void Reiniciar()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void IrParaMenu()
    {
        Time.timeScale = 1f;
        if (Application.CanStreamedLevelBeLoaded(cenaMenu))
        {
            SceneManager.LoadScene(cenaMenu);
        }
        else
        {
            Reiniciar();
        }
    }
}
