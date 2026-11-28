using System.Collections.Generic;
using UnityEngine;

// Lista wszystkich kwiatów w grze. Tworzysz: Create > Farma > Baza kwiatów.
[CreateAssetMenu(menuName = "Farma/Baza kwiatów", fileName = "FlowerDatabase")]
public class FlowerDatabase : ScriptableObject
{
    public List<FlowerData> flowers = new List<FlowerData>();

    public FlowerData Get(string id) => flowers.Find(f => f != null && f.id == id);
}