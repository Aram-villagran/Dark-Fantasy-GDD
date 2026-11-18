using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace DarkFantasyGD.EditorTools
{
    public static class DevSetup
    {
        public const string CharacterPng = "Assets/Art/Characters/TestCharacter.png";
        public const string TestScenePath = "Assets/Scenes/Levels/TestLighting.unity";
        public const string BootScenePath = "Assets/Scenes/Boot/Boot.unity";

        [MenuItem("DarkFantasyGD/Dev Setup/Create Test & Boot Scenes")]
        public static void CreateTestAndBootScenes()
        {
            AssetDatabase.Refresh();
            ImportCharacterTexture();
            CreateTestScene();
            CreateBootScene();
            RegisterBootInBuild();
            Debug.Log("[DevSetup] Escenas TestLighting y Boot creadas correctamente.");
        }

        private static void ImportCharacterTexture()
        {
            TextureImporter importer = AssetImporter.GetAtPath(CharacterPng) as TextureImporter;
            if (importer == null)
            {
                Debug.LogWarning("[DevSetup] No se encontro el importer de la textura.");
                return;
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 32f;
            importer.filterMode = FilterMode.Point;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
        }

        private static void CreateTestScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            CreateCamera();
            CreateGlobalLight();
            CreateWarmLight();
            CreateCharacter();

            EditorSceneManager.SaveScene(scene, TestScenePath);
        }

        private static void CreateCamera()
        {
            GameObject go = new GameObject("Main Camera");
            go.transform.position = new Vector3(0f, 0f, -10f);

            Camera camera = go.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 6f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.19f, 0.30f, 0.47f);

            go.AddComponent<AudioListener>();
            go.AddComponent<UniversalAdditionalCameraData>();
            go.tag = "MainCamera";
        }

        private static void CreateGlobalLight()
        {
            Light2D light = new GameObject("Global Light 2D").AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Global;
            light.color = new Color(0.25f, 0.32f, 0.55f);
            light.intensity = 1f;
        }

        private static void CreateWarmLight()
        {
            GameObject go = new GameObject("Warm Light");
            go.transform.position = new Vector3(-1.8f, 1.2f, 0f);

            Light2D light = go.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Point;
            light.color = new Color(1f, 0.61f, 0.26f);
            light.intensity = 1.5f;
            light.pointLightOuterRadius = 3f;
            light.pointLightInnerRadius = 0.5f;
        }

        private static void CreateCharacter()
        {
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(CharacterPng);
            Material material = AssetDatabase.LoadAssetAtPath<Material>(
                "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Lit-Default.mat");

            GameObject go = new GameObject("Player_Placeholder");
            go.transform.localScale = new Vector3(2f, 2f, 1f);

            SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            if (material != null) renderer.sharedMaterial = material;
        }

        private static void CreateBootScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject gameManager = new GameObject("GameManager");
            gameManager.AddComponent<Core.GameManager>();

            GameObject inventory = new GameObject("Inventory");
            inventory.AddComponent<Inventory.PlayerInventory>();

            EditorSceneManager.SaveScene(scene, BootScenePath);
        }

        private static void RegisterBootInBuild()
        {
            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!scenes.Exists(s => s.path == BootScenePath))
            {
                scenes.Add(new EditorBuildSettingsScene(BootScenePath, true));
                EditorBuildSettings.scenes = scenes.ToArray();
            }
        }
    }
}