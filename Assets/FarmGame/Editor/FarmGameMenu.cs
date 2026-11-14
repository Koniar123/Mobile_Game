using System.Linq;
using FarmGame.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FarmGame.EditorTools
{
    /// <summary>
    /// Menu "FarmGame" w górnym pasku Unity. Gra działa tylko w scenie, do której ją dodasz.
    /// </summary>
    public static class FarmGameMenu
    {
        const string ScenePath = "Assets/Scenes/Farm.unity";

        [MenuItem("FarmGame/Dodaj grę do otwartej sceny", priority = 0)]
        static void AddToOpenScene()
        {
            var existing = Object.FindAnyObjectByType<GameManager>();
            if (existing != null)
            {
                Selection.activeGameObject = existing.gameObject;
                Debug.Log("[FarmGame] Gra jest już na tej scenie.");
                return;
            }

            var go = new GameObject("FarmGame");
            go.AddComponent<GameManager>();
            Undo.RegisterCreatedObjectUndo(go, "Dodaj FarmGame");
            EditorSceneManager.MarkSceneDirty(go.scene);
            Selection.activeGameObject = go;
            Debug.Log("[FarmGame] Dodano grę do sceny. Zapisz scenę (Ctrl+S) i wciśnij Play.");
        }

        [MenuItem("FarmGame/Usuń grę z otwartej sceny", priority = 1)]
        static void RemoveFromOpenScene()
        {
            var existing = Object.FindObjectsByType<GameManager>();
            if (existing.Length == 0)
            {
                Debug.Log("[FarmGame] Na tej scenie nie ma gry.");
                return;
            }
            foreach (var gm in existing)
            {
                EditorSceneManager.MarkSceneDirty(gm.gameObject.scene);
                Undo.DestroyObjectImmediate(gm.gameObject);
            }
            Debug.Log("[FarmGame] Usunięto grę ze sceny. Zapisz scenę (Ctrl+S).");
        }

        [MenuItem("FarmGame/Utwórz osobną scenę gry (Farm)", priority = 20)]
        static void CreateFarmScene()
        {
            if (!EditorSceneManager.SaveModifiedScenesIfUserWantsTo(new[] { SceneManager.GetActiveScene() })) return;

            if (System.IO.File.Exists(ScenePath))
            {
                EditorSceneManager.OpenScene(ScenePath);
                Debug.Log($"[FarmGame] Scena już istnieje - otwarto {ScenePath}.");
                return;
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            new GameObject("FarmGame").AddComponent<GameManager>();
            System.IO.Directory.CreateDirectory("Assets/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);

            // Scena gry jako pierwsza w buildzie (to ona odpali się na telefonie).
            var scenes = EditorBuildSettings.scenes.Where(s => s.path != ScenePath).ToList();
            scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();

            Debug.Log($"[FarmGame] Utworzono {ScenePath} i ustawiono ją jako pierwszą scenę w buildzie.");
        }

        [MenuItem("FarmGame/Usuń zapis gry (nowa gra)", priority = 40)]
        static void DeleteSave()
        {
            if (Application.isPlaying)
            {
                Debug.LogWarning("[FarmGame] Najpierw zatrzymaj grę (Play), albo użyj przycisku TEST > RESET w grze.");
                return;
            }
            SaveSystem.Delete();
            Debug.Log("[FarmGame] Zapis usunięty - następne Play to nowa gra.");
        }

        [MenuItem("FarmGame/Otwórz folder z zapisem", priority = 41)]
        static void OpenSaveFolder() => EditorUtility.RevealInFinder(Application.persistentDataPath);
    }
}
