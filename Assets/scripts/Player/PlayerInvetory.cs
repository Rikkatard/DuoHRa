using NUnit.Framework;
using NUnit.Framework.Internal.Execution;
using System;
using System.Collections.Generic;
using UnityEngine;

public class PlayerInvetory : MonoBehaviour

{
    private int capacity = 24;
    public List<ItemData> items = new List<ItemData>();
    public event Action OnInventoryChanged;
    private Stats playerStats;
    private void Awake()
    {
        
        playerStats = GetComponent<Stats>();
        
    }
    public bool AddItem(ItemData item)
    {
        if (item==null ||items.Count >= capacity)return false;

        items.Add(item);
        OnInventoryChanged?.Invoke();
        return true;
    }
    public void RemoveItem(ItemData item)
    {
        if (item == null) return;
        items.Remove(item);
        OnInventoryChanged?.Invoke();
    }
    public void UseItem(int slotIndex)
    {
        if (slotIndex < 0 || slotIndex >= items.Count) return;
        ItemData item = items[slotIndex];
        if (item == null) return;
        
        if (item.IsConsumable)
        {
            items.RemoveAt(slotIndex);
            OnInventoryChanged?.Invoke();
        }
    }
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
