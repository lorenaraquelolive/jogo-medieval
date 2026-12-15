using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class GameHUD : MonoBehaviour
{
    [SerializeField] private TMP_Text ringsText;
    [SerializeField] private TMP_Text healthText;
    [SerializeField] private TMP_Text timerText;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private InventorySlotUI[] slotUIs;
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private InventorySystem inventory;

    private GameManager gameManager;

    private void Start()
    {
        gameManager = GameManager.Instance;

        if (playerHealth == null)
        {
            playerHealth = FindFirstObjectByType<PlayerHealth>();
        }

        if (inventory == null)
        {
            inventory = FindFirstObjectByType<InventorySystem>();
        }

        if (slotUIs != null)
        {
            for (int i = 0; i < slotUIs.Length; i++)
            {
                if (slotUIs[i] != null)
                {
                    slotUIs[i].Initialize(i, OnSlotClicked);
                }
            }
        }

        if (gameManager != null)
        {
            gameManager.OnRingsChanged += UpdateRings;
            gameManager.OnTimerChanged += UpdateTimer;
            UpdateRings(gameManager.Rings);
            UpdateTimer(gameManager.ElapsedTime);
        }

        if (playerHealth != null)
        {
            playerHealth.OnHealthChanged += UpdateHealth;
            playerHealth.OnShieldChanged += UpdateShieldStatus;
            UpdateHealth(playerHealth.CurrentHealth, playerHealth.MaxHealth);
            UpdateShieldStatus(playerHealth.HasShield);
        }

        if (inventory != null)
        {
            inventory.OnInventoryChanged += RefreshInventory;
            RefreshInventory();
        }
    }

    private void OnDestroy()
    {
        if (gameManager != null)
        {
            gameManager.OnRingsChanged -= UpdateRings;
            gameManager.OnTimerChanged -= UpdateTimer;
        }

        if (playerHealth != null)
        {
            playerHealth.OnHealthChanged -= UpdateHealth;
            playerHealth.OnShieldChanged -= UpdateShieldStatus;
        }

        if (inventory != null)
        {
            inventory.OnInventoryChanged -= RefreshInventory;
        }
    }

    private void OnSlotClicked(int index)
    {
        if (inventory != null)
        {
            inventory.UseSlot(index);
        }
    }

    private void UpdateRings(int rings)
    {
        if (ringsText != null)
        {
            ringsText.text = rings.ToString();
        }
    }

    private void UpdateHealth(int current, int max)
    {
        if (healthText != null)
        {
            healthText.text = $"{current}/{max}";
        }
    }

    private void UpdateTimer(float elapsedSeconds)
    {
        if (timerText == null)
        {
            return;
        }

        int minutes = Mathf.FloorToInt(elapsedSeconds / 60f);
        int seconds = Mathf.FloorToInt(elapsedSeconds % 60f);
        int centiseconds = Mathf.FloorToInt((elapsedSeconds * 100f) % 100f);
        timerText.text = $"{minutes:00}:{seconds:00}.{centiseconds:00}";
    }

    private void UpdateShieldStatus(bool active)
    {
        if (statusText != null)
        {
            statusText.text = active ? "Escudo Ativo" : string.Empty;
        }
    }

    private void RefreshInventory()
    {
        if (inventory == null || slotUIs == null)
        {
            return;
        }

        IReadOnlyList<InventorySlot> slots = inventory.Slots;
        for (int i = 0; i < slotUIs.Length; i++)
        {
            if (slotUIs[i] == null)
            {
                continue;
            }

            InventorySlot slot = i < slots.Count ? slots[i] : null;
            slotUIs[i].SetSlot(slot);
        }
    }
}
