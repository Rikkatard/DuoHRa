using UnityEngine;

[CreateAssetMenu(fileName = "ItemData", menuName = "Game/ItemData")]
public class ItemData : ScriptableObject
{
    public string itemName ;
    public Sprite Icon;
    public string itemDescription;
    public bool IsConsumable;


}
