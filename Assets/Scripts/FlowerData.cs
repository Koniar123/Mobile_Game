using UnityEngine;

public enum FlowerCategory { Polne, Lesne, Wodne, Miejskie, Gorskie, Tropikalne }
public enum FlowerRarity { Pospolity, Rzadki, BardzoRzadki }

// Jeden gatunek kwiatka. Tworzysz go w Unity: prawy klik > Create > Farma > Kwiat.
[CreateAssetMenu(menuName = "Farma/Kwiat", fileName = "NowyKwiat")]
public class FlowerData : ScriptableObject
{
    [Header("Podstawowe")]
    public string id = "mak";
    public string displayName = "Mak polny";
    [TextArea] public string description;
    public FlowerCategory category;
    public FlowerRarity rarity;

    [Header("Uprawa")]
    [Min(1)] public int daysToBloom = 3;     // ile dni podlewania do zakwitnięcia
    [Min(1)] public int harvestAmount = 3;   // ile kwiatów daje zbiór
    [Min(0)] public int seedPrice = 10;      // cena nasion w sklepie
    [Min(0)] public int sellPrice = 15;      // cena jednego kwiatu w skupie

    [Header("Grafika (opcjonalnie)")]
    public Sprite icon;
    [Tooltip("Etapy wzrostu: nasiono, kiełek, sadzonka, pąk, kwiat")]
    public Sprite[] growthStages;
    public Color color = Color.white;        // używany, dopóki nie masz grafik
}