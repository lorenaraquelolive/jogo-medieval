using System.Collections;
using UnityEngine;

// Abertura da fase: a tela clareia, mostra o título e depois as dicas de controle.
public class LevelIntro : MonoBehaviour
{
    [SerializeField] private CanvasGroup telaPreta;
    [SerializeField] private CanvasGroup titulo;
    [SerializeField] private CanvasGroup controles;

    private IEnumerator Start()
    {
        Definir(telaPreta, 1f);
        Definir(titulo, 0f);
        Definir(controles, 0f);

        yield return Fade(telaPreta, 1f, 0f, 1.4f);
        yield return Fade(titulo, 0f, 1f, 0.8f);
        StartCoroutine(Fade(controles, 0f, 1f, 0.8f));
        yield return new WaitForSeconds(2.6f);
        yield return Fade(titulo, 1f, 0f, 0.9f);
        yield return new WaitForSeconds(7f);
        yield return Fade(controles, 1f, 0.35f, 1.2f);
    }

    private static void Definir(CanvasGroup g, float a)
    {
        if (g != null)
        {
            g.alpha = a;
        }
    }

    private IEnumerator Fade(CanvasGroup g, float de, float para, float duracao)
    {
        if (g == null)
        {
            yield break;
        }

        float t = 0f;
        while (t < duracao)
        {
            t += Time.deltaTime;
            g.alpha = Mathf.Lerp(de, para, t / duracao);
            yield return null;
        }

        g.alpha = para;
    }
}
