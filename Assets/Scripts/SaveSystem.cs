using System.IO;
using UnityEngine;

// Zapis gry do pliku JSON na telefonie / komputerze.
public static class SaveSystem
{
    static string FilePath => Path.Combine(Application.persistentDataPath, "farma_save.json");

    public static SaveData Load()
    {
        if (File.Exists(FilePath))
        {
            try { return JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath)); }
            catch { Debug.LogWarning("Save file corrupted - starting a new game."); }
        }
        return null;
    }

    public static void Save(SaveData data) => File.WriteAllText(FilePath, JsonUtility.ToJson(data, true));

    public static void Delete()
    {
        if (File.Exists(FilePath)) File.Delete(FilePath);
    }
}