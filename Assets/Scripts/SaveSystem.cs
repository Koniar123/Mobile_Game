using System;
using System.IO;
using UnityEngine;

// Zapis gry do pliku JSON na telefonie / komputerze.
// Zapis jest "bezpieczny": najpierw piszemy do pliku tymczasowego, a stary zapis zostaje jako kopia.
// Dzięki temu wyłączenie telefonu w trakcie zapisu nie kasuje postępów gracza.
public static class SaveSystem
{
    static string FilePath => Path.Combine(Application.persistentDataPath, "farma_save.json");
    static string TempPath => FilePath + ".tmp";
    static string BackupPath => FilePath + ".bak";

    public static SaveData Load()
    {
        var data = TryLoad(FilePath);
        if (data != null) return data;

        // Główny plik uszkodzony albo go nie ma - próbujemy kopii zapasowej.
        data = TryLoad(BackupPath);
        if (data != null) Debug.LogWarning("Main save was damaged - restored from backup.");
        return data;
    }

    static SaveData TryLoad(string path)
    {
        if (!File.Exists(path)) return null;
        try
        {
            string json = File.ReadAllText(path);
            if (string.IsNullOrWhiteSpace(json)) return null;
            var data = JsonUtility.FromJson<SaveData>(json);
            return data != null && data.plots != null ? data : null;
        }
        catch (Exception e)
        {
            Debug.LogWarning($"Save file {Path.GetFileName(path)} is corrupted: {e.Message}");
            return null;
        }
    }

    public static void Save(SaveData data)
    {
        try
        {
            File.WriteAllText(TempPath, JsonUtility.ToJson(data, true));
            if (File.Exists(FilePath))
            {
                if (File.Exists(BackupPath)) File.Delete(BackupPath);
                File.Move(FilePath, BackupPath);
            }
            File.Move(TempPath, FilePath);
        }
        catch (Exception e)
        {
            Debug.LogError("Saving failed: " + e.Message);
        }
    }

    public static void Delete()
    {
        foreach (var path in new[] { FilePath, TempPath, BackupPath })
            if (File.Exists(path)) File.Delete(path);
    }
}
