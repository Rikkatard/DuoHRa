using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class InventoryUI : MonoBehaviour
{
    [Header("Hlavní okno")]
    [SerializeField] private GameObject inventoryPanel; // Objekt "Inventory" pod Canvasem

    [Header("Stats Panel - TextMeshPro odkazy")]
    [SerializeField] private TMP_Text healthText;
    [SerializeField] private TMP_Text damageText;
    [SerializeField] private TMP_Text speedText;
    [SerializeField] private TMP_Text defenseText;
    [SerializeField] private TMP_Text rangedText;
    [SerializeField] private TMP_Text swingText;


    [SerializeField] private Stats playerStats;


    private PlayerInputs playerInputs;
    [SerializeField] private PlayerInvetory playerInvetory; 
    [SerializeField] private Transform slotsParent;          
    public ItemSlot[] slots;
    private bool isOpen;

    private void Awake()
    {
        playerInputs = new PlayerInputs();
        // Uprav název mapy/akce podle toho, jak jsi ji pojmenoval v PlayerInputs
        playerInputs.UI.ToggleInventory.started += _ => Toggle();

        // Na startu hry inventář skryjeme
        isOpen = false;
        inventoryPanel.SetActive(false);
    }

    private void OnEnable() => playerInputs.Enable();
    private void OnDisable() => playerInputs.Disable();

    public void Toggle()
    {
        isOpen = !isOpen;
        inventoryPanel.SetActive(isOpen);

        if (isOpen)
        {
            RefreshStats();
            Time.timeScale = 0f; 
        }
        else
        {
            Time.timeScale = 1f;
        }
    }

    public void RefreshStats()
    {
        if (playerStats == null) return;

        // Názvy vlastností uprav podle své třídy Stats.cs
        healthText.text = $"Health: {playerStats.CurrentHealth / playerStats.MaxHealth * 100:F0}%";
        damageText.text = $"Damage: {playerStats.Damage}";
        speedText.text = $"Speed: {playerStats.MoveSpeed}";
        defenseText.text = $"Defense: {playerStats.Defense}";
        rangedText.text = $"Ranged: {playerStats.RangedDamage}";
        swingText.text = $"Swing: {playerStats.SwingForce}";
    }
    public void RefreshSlots()
    {
        if (playerInvetory == null || slots == null) return;

        for (int i = 0; i < slots.Length; i++)
        {
            ItemData item = i < playerInvetory.items.Count ? playerInvetory.items[i] : null;
            slots[i].Setup(i, item, playerInvetory);
        }
    }
    

}