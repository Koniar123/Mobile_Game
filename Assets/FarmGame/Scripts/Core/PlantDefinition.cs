using System;
using System.Collections.Generic;
using UnityEngine;

namespace FarmGame.Core
{
    public enum Rarity { Common, Uncommon, Rare, Epic, Legendary }

    public static class RarityInfo
    {
        public static readonly string[] Names = { "Zwykła", "Niepospolita", "Rzadka", "Epicka", "Legendarna" };
        public static readonly float[] PriceMultiplier = { 1f, 1.5f, 3f, 6f, 15f };
        // Szansa (w %) na daną rzadkość przy zbiorze. Suma = 100.
        public static readonly float[] DropChance = { 60f, 25f, 10f, 4f, 1f };
        public static readonly Color[] Colors =
        {
            new Color(0.85f, 0.85f, 0.85f),
            new Color(0.45f, 0.85f, 0.45f),
            new Color(0.35f, 0.6f, 1f),
            new Color(0.75f, 0.4f, 1f),
            new Color(1f, 0.75f, 0.2f),
        };

        public static string Name(Rarity r) => Names[(int)r];

        public static Rarity Roll(System.Random rng)
        {
            double roll = rng.NextDouble() * 100.0;
            double acc = 0;
            for (int i = 0; i < DropChance.Length; i++)
            {
                acc += DropChance[i];
                if (roll < acc) return (Rarity)i;
            }
            return Rarity.Common;
        }
    }

    /// <summary>
    /// Opis gatunku rośliny. Czasy są prawdziwe (w minutach czasu rzeczywistego).
    /// icon / growthStages są opcjonalne - UI pokazuje kolorowy kwadrat, dopóki nie wrzucisz grafik.
    /// </summary>
    [Serializable]
    public class PlantDefinition
    {
        public string id;
        public string displayName;
        public int seedPrice;
        public int baseSellPrice;
        [Tooltip("Ile minut prawdziwego czasu roślina musi rosnąć (gdy jest podlana).")]
        public float growMinutes;
        [Tooltip("Na ile minut wystarcza jedno podlanie.")]
        public float waterEveryMinutes;
        [Tooltip("Po ilu minutach bez wody roślina usycha.")]
        public float witherAfterDryMinutes;
        public int unlockLevel;
        public int xpOnHarvest;
        public Color color = Color.green;
        public Sprite icon;
        public Sprite[] growthStages;
    }

    public static class DefaultPlants
    {
        public static List<PlantDefinition> Create() => new List<PlantDefinition>
        {
            P("cress",      "Rzeżucha",   2,   4,    10,   5,  30, 1, 2,  new Color(0.6f, 0.9f, 0.4f)),
            P("radish",     "Rzodkiewka", 5,   12,   60,   30, 90, 1, 5,  new Color(0.95f, 0.35f, 0.45f)),
            P("lettuce",    "Sałata",     8,   20,   120,  60, 120, 2, 8, new Color(0.45f, 0.8f, 0.3f)),
            P("carrot",     "Marchew",    12,  35,   240,  90, 180, 3, 12, new Color(1f, 0.55f, 0.15f)),
            P("tomato",     "Pomidor",    20,  60,   480,  120, 240, 4, 20, new Color(0.9f, 0.2f, 0.15f)),
            P("strawberry", "Truskawka",  35,  110,  720,  180, 300, 5, 35, new Color(0.95f, 0.15f, 0.35f)),
            P("pumpkin",    "Dynia",      60,  220,  1440, 240, 480, 7, 70, new Color(0.95f, 0.5f, 0.05f)),
        };

        static PlantDefinition P(string id, string name, int seed, int sell, float grow, float water,
            float wither, int lvl, int xp, Color c) => new PlantDefinition
        {
            id = id, displayName = name, seedPrice = seed, baseSellPrice = sell,
            growMinutes = grow, waterEveryMinutes = water, witherAfterDryMinutes = wither,
            unlockLevel = lvl, xpOnHarvest = xp, color = c,
        };
    }
}
