using System.Collections.Generic;
using UnityEngine;

public static class PlayerInventoryContext
{
    private static List<ItemInstance> items = new();
    private static int selectedSlot;

    private static int pistolAmmo;
    private static int rifleAmmo;
    private static int sniperAmmo;

    public static bool HasSavedData { get; private set; }

    // SAVE
    public static void Save(PlayerInventory inventory)
    {
        if (inventory == null)
            return;

        // Copy the list so the context does not share the list itself.
        items = new List<ItemInstance>(inventory.Items);

        selectedSlot = inventory.SelectedSlot;

        pistolAmmo = inventory.pistolAmmo;
        rifleAmmo = inventory.rifleAmmo;
        sniperAmmo = inventory.sniperAmmo;

        HasSavedData = true;
    }

    // LOAD
    public static bool Load(PlayerInventory inventory)
    {
        if (inventory == null || !HasSavedData)
            return false;

        inventory.LoadInventoryData(
            items,
            selectedSlot,
            pistolAmmo,
            rifleAmmo,
            sniperAmmo
        );

        return true;
    }

    // CLEAR
    public static void Clear()
    {
        items.Clear();

        selectedSlot = 0;

        pistolAmmo = 0;
        rifleAmmo = 0;
        sniperAmmo = 0;

        HasSavedData = false;
    }
}
