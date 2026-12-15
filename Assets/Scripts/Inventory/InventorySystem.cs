using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[Serializable]
public class InventorySlot
{
    public ItemData item;
    public int quantity;

    public bool IsEmpty => item == null || quantity <= 0;
}

public class InventorySystem : MonoBehaviour
{
    [SerializeField] private int slotCount = 3;
    [SerializeField] private PlayerController playerController;
    [SerializeField] private PlayerHealth playerHealth;

    private readonly List<InventorySlot> slots = new List<InventorySlot>();
    private RoyalGate nearbyGate;

    public IReadOnlyList<InventorySlot> Slots => slots;

    public event Action OnInventoryChanged;

    private void Awake()
    {
        for (int i = 0; i < slotCount; i++)
        {
            slots.Add(new InventorySlot());
        }

        if (playerController == null)
        {
            playerController = GetComponent<PlayerController>();
        }

        if (playerHealth == null)
        {
            playerHealth = GetComponent<PlayerHealth>();
        }
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
        {
            return;
        }

        if (slotCount >= 1 && keyboard.digit1Key.wasPressedThisFrame)
        {
            UseSlot(0);
        }

        if (slotCount >= 2 && keyboard.digit2Key.wasPressedThisFrame)
        {
            UseSlot(1);
        }

        if (slotCount >= 3 && keyboard.digit3Key.wasPressedThisFrame)
        {
            UseSlot(2);
        }

        if (slotCount >= 4 && keyboard.digit4Key.wasPressedThisFrame)
        {
            UseSlot(3);
        }
    }

    public bool AddItem(ItemData item, int amount = 1)
    {
        if (item == null || amount <= 0)
        {
            return false;
        }

        for (int i = 0; i < slots.Count; i++)
        {
            if (slots[i].item == item)
            {
                slots[i].quantity += amount;
                OnInventoryChanged?.Invoke();
                return true;
            }
        }

        for (int i = 0; i < slots.Count; i++)
        {
            if (slots[i].IsEmpty)
            {
                slots[i].item = item;
                slots[i].quantity = amount;
                OnInventoryChanged?.Invoke();
                return true;
            }
        }

        return false;
    }

    public bool UseSlot(int index)
    {
        if (index < 0 || index >= slots.Count)
        {
            return false;
        }

        InventorySlot slot = slots[index];
        if (slot.IsEmpty)
        {
            return false;
        }

        ItemData item = slot.item;
        bool used = false;

        switch (item.itemType)
        {
            case ItemType.HealthPotion:
                if (playerHealth != null && playerHealth.CanHeal())
                {
                    playerHealth.Heal(Mathf.RoundToInt(item.effectValue));
                    used = true;
                }
                break;

            case ItemType.SpeedBoots:
                if (playerController != null)
                {
                    playerController.ApplySpeedBoost(item.effectValue, item.duration);
                    used = true;
                }
                break;

            case ItemType.RuneShield:
                if (playerHealth != null)
                {
                    playerHealth.ActivateShield(item.duration);
                    used = true;
                }
                break;

            case ItemType.RoyalKey:
                if (nearbyGate != null && !nearbyGate.IsOpen)
                {
                    nearbyGate.Open();
                    used = true;
                }
                break;
        }

        if (!used)
        {
            return false;
        }

        if (item.consumable)
        {
            slot.quantity--;
            if (slot.quantity <= 0)
            {
                slot.item = null;
                slot.quantity = 0;
            }
        }

        OnInventoryChanged?.Invoke();
        return true;
    }

    public bool UseItemByType(ItemType type)
    {
        for (int i = 0; i < slots.Count; i++)
        {
            if (!slots[i].IsEmpty && slots[i].item.itemType == type)
            {
                return UseSlot(i);
            }
        }

        return false;
    }

    public bool HasItem(ItemType type)
    {
        for (int i = 0; i < slots.Count; i++)
        {
            if (!slots[i].IsEmpty && slots[i].item.itemType == type)
            {
                return true;
            }
        }

        return false;
    }

    public void SetNearbyGate(RoyalGate gate)
    {
        nearbyGate = gate;
    }
}
