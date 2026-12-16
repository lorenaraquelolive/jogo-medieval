using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Mostra a vida do cavaleiro como corações e anima o coração que mudou.
public class HeartsUI : MonoBehaviour
{
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private Image[] coracoes;
    [SerializeField] private Sprite cheio;
    [SerializeField] private Sprite vazio;

    private int ultimo = -1;

    private void Start()
    {
        if (playerHealth == null)
        {
            playerHealth = FindAnyObjectByType<PlayerHealth>();
        }

        if (playerHealth != null)
        {
            playerHealth.OnHealthChanged += Atualizar;
            Atualizar(playerHealth.CurrentHealth, playerHealth.MaxHealth);
        }
    }

    private void OnDestroy()
    {
        if (playerHealth != null)
        {
            playerHealth.OnHealthChanged -= Atualizar;
        }
    }

    private void Atualizar(int atual, int max)
    {
        if (coracoes == null)
        {
            return;
        }

        for (int i = 0; i < coracoes.Length; i++)
        {
            if (coracoes[i] == null)
            {
                continue;
            }

            coracoes[i].gameObject.SetActive(i < max);
            coracoes[i].sprite = i < atual ? cheio : vazio;

            bool mudou = ultimo >= 0 && ((i < atual) != (i < ultimo));
            if (mudou)
            {
                StartCoroutine(Pulsar(coracoes[i].rectTransform));
            }
        }

        ultimo = atual;
    }

    private IEnumerator Pulsar(RectTransform rt)
    {
        float t = 0f;
        while (t < 0.35f)
        {
            t += Time.unscaledDeltaTime;
            float s = 1f + 0.5f * Mathf.Sin(t / 0.35f * Mathf.PI);
            rt.localScale = new Vector3(s, s, 1f);
            yield return null;
        }

        rt.localScale = Vector3.one;
    }
}
