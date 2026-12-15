using UnityEngine;

[CreateAssetMenu(fileName = "ItemData", menuName = "Game/ItemData")]
public class ItemData : ScriptableObject
{
    public string itemName ;
    public Sprite itemIcon;
    public string itemDescription;
    public bool IsConsumable;

}
