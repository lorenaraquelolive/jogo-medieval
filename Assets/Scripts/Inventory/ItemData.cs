using UnityEngine;

public enum ItemType
{
    HealthPotion,
    SpeedBoots,
    RuneShield,
    RoyalKey
}

[CreateAssetMenu(fileName = "NewItem", menuName = "Sonic Medieval/Item Data")]
public class ItemData : ScriptableObject
{
    public string itemName;
    public Sprite icon;
    public ItemType itemType;
    public float effectValue = 1f;
    public float duration = 5f;
    public bool consumable = true;
}
