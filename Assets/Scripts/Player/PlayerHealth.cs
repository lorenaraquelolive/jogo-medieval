using System;
using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerHealth : MonoBehaviour
{
    [SerializeField] private int maxHealth = 3;
    [SerializeField] private float invulnerabilityDuration = 1.5f;
    [SerializeField] private float blinkInterval = 0.1f;
    [SerializeField] private float knockbackForce = 8f;
    [SerializeField] private GameObject shieldVisual;

    public int CurrentHealth { get; private set; }
    public int MaxHealth => maxHealth;
    public bool HasShield { get; private set; }
    public bool IsDead { get; private set; }

    public event Action<int, int> OnHealthChanged;
    public event Action<bool> OnShieldChanged;
    public event Action OnDied;

    private Rigidbody2D rb;
    private Renderer[] renderers;
    private bool isInvulnerable;
    private Coroutine invulnerabilityCoroutine;
    private Coroutine shieldCoroutine;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        renderers = GetComponentsInChildren<Renderer>();
        CurrentHealth = maxHealth;

        if (shieldVisual != null)
        {
            shieldVisual.SetActive(false);
        }
    }

    public void TakeDamage(int amount, Vector2 hitDirection)
    {
        if (isInvulnerable || IsDead || amount <= 0)
        {
            return;
        }

        if (HasShield)
        {
            if (shieldCoroutine != null)
            {
                StopCoroutine(shieldCoroutine);
                shieldCoroutine = null;
            }

            HasShield = false;

            if (shieldVisual != null)
            {
                shieldVisual.SetActive(false);
            }

            OnShieldChanged?.Invoke(false);
            StartInvulnerability();
            return;
        }

        CurrentHealth = Mathf.Max(0, CurrentHealth - amount);
        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);

        Vector2 direction = hitDirection.sqrMagnitude > 0.001f
            ? hitDirection.normalized
            : Vector2.up;

        rb.linearVelocity = new Vector2(direction.x * knockbackForce, Mathf.Max(direction.y, 0.5f) * knockbackForce);

        if (CurrentHealth <= 0)
        {
            IsDead = true;
            OnDied?.Invoke();
            if (GameManager.Instance != null)
            {
                GameManager.Instance.TriggerGameOver();
            }
            return;
        }

        StartInvulnerability();
    }

    public bool CanHeal()
    {
        return !IsDead && CurrentHealth < maxHealth;
    }

    public void Heal(int amount)
    {
        if (!CanHeal() || amount <= 0)
        {
            return;
        }

        CurrentHealth = Mathf.Min(maxHealth, CurrentHealth + amount);
        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
    }

    public void ActivateShield(float duration)
    {
        if (IsDead)
        {
            return;
        }

        if (shieldCoroutine != null)
        {
            StopCoroutine(shieldCoroutine);
        }

        shieldCoroutine = StartCoroutine(ShieldRoutine(duration));
    }

    private void StartInvulnerability()
    {
        if (invulnerabilityCoroutine != null)
        {
            StopCoroutine(invulnerabilityCoroutine);
        }

        invulnerabilityCoroutine = StartCoroutine(InvulnerabilityRoutine());
    }

    private IEnumerator InvulnerabilityRoutine()
    {
        isInvulnerable = true;
        float elapsed = 0f;
        bool visible = true;

        while (elapsed < invulnerabilityDuration)
        {
            visible = !visible;
            SetRenderersEnabled(visible);
            yield return new WaitForSeconds(blinkInterval);
            elapsed += blinkInterval;
        }

        SetRenderersEnabled(true);
        isInvulnerable = false;
        invulnerabilityCoroutine = null;
    }

    private IEnumerator ShieldRoutine(float duration)
    {
        HasShield = true;

        if (shieldVisual != null)
        {
            shieldVisual.SetActive(true);
        }

        OnShieldChanged?.Invoke(true);

        yield return new WaitForSeconds(duration);

        HasShield = false;

        if (shieldVisual != null)
        {
            shieldVisual.SetActive(false);
        }

        OnShieldChanged?.Invoke(false);
        shieldCoroutine = null;
    }

    private void SetRenderersEnabled(bool enabled)
    {
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] != null)
            {
                renderers[i].enabled = enabled;
            }
        }
    }
}
