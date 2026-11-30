using System.Collections.Generic;
using UnityEngine;
using static UnityEditor.Progress;

public static class PlayerContext
{
    private static int hpLeft;

    public static bool HasSavedData { get; private set; }
    public static void Save(Player player)
    {
        if (player == null)
            return;

        hpLeft = player.hp;

        HasSavedData = true;
    }

    // LOAD
    public static bool Load(Player player)
    {
        if (player == null || !HasSavedData)
            return false;

        player.LoadHealthData(
            hpLeft
        );

        return true;
    }

    // CLEAR
    public static void Clear()
    {
        hpLeft = 0;

        HasSavedData = false;
    }
}
