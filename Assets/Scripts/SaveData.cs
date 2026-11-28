using System;
using System.Collections.Generic;

public enum ItemType { Nasiono, Kwiat }

[Serializable]
public class PlotSave
{
    public string flowerId;      // pusty = grządka wolna
    public int plantedDay;
    public int lastWateredDay;
    public int daysWatered;      // ile dni był podlewany (to jest "wzrost")
    public int hearts;           // zdrowie 0-3, traci 1 za każdy dzień bez wody
    public int lastPenaltyDay;
    public bool dead;

    public bool IsEmpty => string.IsNullOrEmpty(flowerId);
}

[Serializable]
public class ItemStack
{
    public string flowerId;
    public ItemType type;
    public int count;
}

[Serializable]
public class SaveData
{
    public int petals = 50;              // waluta gry: "płatki"
    public int streak;                   // seria dni opieki
    public int lastCareDay = -100;       // ostatni dzień, w którym coś podlałeś
    public int streakFreezes;            // "zamrożenia serii" (do kupienia)
    public List<PlotSave> plots = new List<PlotSave>();
    public List<ItemStack> items = new List<ItemStack>();
    public List<string> atlas = new List<string>();   // znalezione gatunki
    public int adsDay = -1;              // dzień, w którym liczymy obejrzane reklamy
    public int adsWatched;               // ile reklam z nagrodą obejrzano tego dnia
    public long debugOffsetTicks;
}