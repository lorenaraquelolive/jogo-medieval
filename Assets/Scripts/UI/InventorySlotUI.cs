using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class InventorySlotUI : MonoBehaviour
{
    [SerializeField] private Image iconImage;
    [SerializeField] private TMP_Text quantityText;
    [SerializeField] private TMP_Text keyLabelText;
    [SerializeField] private Button button;

    public void Initialize(int index, Action<int> onClick)
    {
        if (keyLabelText != null)
        {
            keyLabelText.text = (index + 1).ToString();
        }

        if (button != null)
        {
            button.onClick.RemoveAllListeners();
            int slotIndex = index;
            button.onClick.AddListener(() => onClick?.Invoke(slotIndex));
        }
    }

    public void SetSlot(InventorySlot slot)
    {
        bool hasItem = slot != null && !slot.IsEmpty;

        if (iconImage != null)
        {
            iconImage.enabled = hasItem && slot.item.icon != null;
            iconImage.sprite = hasItem ? slot.item.icon : null;
        }

        if (quantityText != null)
        {
            quantityText.text = hasItem && slot.quantity > 1 ? slot.quantity.ToString() : string.Empty;
        }

        if (button != null)
        {
            button.interactable = hasItem;
        }
    }
}
