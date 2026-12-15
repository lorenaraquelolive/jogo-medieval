using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class CollectibleItem : MonoBehaviour
{
    [SerializeField] private ItemData itemData;
    [SerializeField] private int amount = 1;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (itemData == null)
        {
            return;
        }

        InventorySystem inventory = other.GetComponent<InventorySystem>();
        if (inventory != null && inventory.AddItem(itemData, amount))
        {
            Destroy(gameObject);
        }
    }
}
