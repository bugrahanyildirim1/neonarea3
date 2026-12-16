using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace NeonArena.EditorTools
{
    /// <summary>
    /// Projeyi ilk açışta hazırlar: Assets/Scenes/Main.unity yoksa oluşturur, Build Settings'e ekler
    /// ve "Active Input Handling" yalnızca yeni Input System ise "Both" yapar (kod eski Input sınıfını kullanır).
    /// </summary>
    [InitializeOnLoad]
    public static class ProjectBootstrap
    {
        public const string ScenePath = "Assets/Scenes/Main.unity";

        static ProjectBootstrap()
        {
            if (Application.isBatchMode) return;
            EditorApplication.delayCall += Run;
        }

        static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            EnsureScene();
            EnsureBuildSettings();
            EnsureInputHandler();
        }

        public static void EnsureScene()
        {
            if (File.Exists(ScenePath)) return;
            if (EditorSceneManager.GetActiveScene().isDirty) return; // kullanıcının kaydedilmemiş sahnesini ezme
            Directory.CreateDirectory("Assets/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.Refresh();
        }

        public static void EnsureBuildSettings()
        {
            if (!File.Exists(ScenePath)) return;
            foreach (var s in EditorBuildSettings.scenes) if (s.path == ScenePath) return;
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        static void EnsureInputHandler()
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (assets == null || assets.Length == 0) return;
            var so = new SerializedObject(assets[0]);
            var prop = so.FindProperty("activeInputHandler");
            if (prop != null && prop.intValue == 1) // 1 = yalnızca yeni Input System
            {
                prop.intValue = 2;                  // 2 = Both
                so.ApplyModifiedProperties();
                EditorUtility.DisplayDialog("Neon Arena",
                    "Active Input Handling 'Both' olarak ayarlandı. Değişikliğin etkili olması için Unity'yi yeniden başlatın.", "Tamam");
            }
        }
    }
}
