using System.Collections;
using UnityEngine;

// Tocha tremulando: a intensidade da luz e o tamanho da chama variam com uma corrotina.
public class TorchFlicker : MonoBehaviour
{
    [SerializeField] private Light luz;
    [SerializeField] private Transform chama;
    [SerializeField] private float intensidadeBase = 3f;
    [SerializeField] private float variacao = 0.8f;
    [SerializeField] private float intervalo = 0.09f;

    private Vector3 escalaChama = Vector3.one;

    private void Start()
    {
        if (luz == null)
        {
            luz = GetComponentInChildren<Light>();
        }

        if (chama != null)
        {
            escalaChama = chama.localScale;
        }

        StartCoroutine(Tremular());
    }

    private IEnumerator Tremular()
    {
        while (true)
        {
            float alvo = intensidadeBase + Random.Range(-variacao, variacao);
            float duracao = Random.Range(intervalo * 0.5f, intervalo * 1.6f);
            float inicio = luz != null ? luz.intensity : intensidadeBase;
            float t = 0f;

            while (t < duracao)
            {
                t += Time.deltaTime;
                float i = Mathf.Lerp(inicio, alvo, t / duracao);
                if (luz != null)
                {
                    luz.intensity = i;
                }

                if (chama != null)
                {
                    float k = Mathf.InverseLerp(intensidadeBase - variacao, intensidadeBase + variacao, i);
                    chama.localScale = new Vector3(
                        escalaChama.x * Mathf.Lerp(0.85f, 1.1f, k),
                        escalaChama.y * Mathf.Lerp(0.8f, 1.2f, k),
                        escalaChama.z * Mathf.Lerp(0.85f, 1.1f, k));
                }

                yield return null;
            }
        }
    }
}
