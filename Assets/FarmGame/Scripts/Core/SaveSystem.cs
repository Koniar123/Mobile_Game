using System;
using System.IO;
using UnityEngine;

namespace FarmGame.Core
{
    /// <summary>Zapis lokalny w JSON (Application.persistentDataPath/farm_save.json).</summary>
    public static class SaveSystem
    {
        const string FileName = "farm_save.json";

        public static string SavePath => Path.Combine(Application.persistentDataPath, FileName);

        public static SaveData Load()
        {
            try
            {
                if (File.Exists(SavePath))
                {
                    var data = JsonUtility.FromJson<SaveData>(File.ReadAllText(SavePath));
                    if (data != null && data.plots != null && data.plots.Count > 0) return data;
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Farm] Nie udało się wczytać zapisu, zaczynam nową grę. {e.Message}");
            }
            return SaveData.NewGame();
        }

        public static void Save(SaveData data)
        {
            try
            {
                string tmp = SavePath + ".tmp";
                File.WriteAllText(tmp, JsonUtility.ToJson(data, true));
                if (File.Exists(SavePath)) File.Delete(SavePath);
                File.Move(tmp, SavePath);
            }
            catch (Exception e)
            {
                Debug.LogError($"[Farm] Błąd zapisu: {e.Message}");
            }
        }

        public static void Delete()
        {
            if (File.Exists(SavePath)) File.Delete(SavePath);
        }
    }
}
