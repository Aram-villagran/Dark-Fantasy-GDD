using System.Collections.Generic;
using DarkFantasyGD.Combat;
using DarkFantasyGD.Morality;
using DarkFantasyGD.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace DarkFantasyGD.EditorTools
{
    public static partial class DevSetup
    {
        public const string CharacterPng = "Assets/Art/Characters/TestCharacter.png";
        public const string LevelsFolder = "Assets/Scenes/Levels";
        public const string BootFolder = "Assets/Scenes/Boot";
        public const string TestScenePath = LevelsFolder + "/TestLighting.unity";
        public const string BootScenePath = BootFolder + "/Boot.unity";
        public const string PlayerDataFolder = "Assets/Data/Player";
        public const string DefaultMovementAssetPath = PlayerDataFolder + "/DefaultPlayerMovement.asset";
        public const string DefaultAttackAssetPath = PlayerDataFolder + "/DefaultPlayerAttack.asset";
        public const string DefaultParryAssetPath = PlayerDataFolder + "/DefaultPlayerParry.asset";
        public const string CombatDataFolder = "Assets/Data/Combat";
        public const string DefaultTrainingAttackerAssetPath = CombatDataFolder + "/DefaultTrainingAttacker.asset";
        public const string DefaultPlayerHealthAssetPath = PlayerDataFolder + "/DefaultPlayerHealth.asset";
        public const string DefaultTrainingAttackerHealthAssetPath = CombatDataFolder + "/DefaultTrainingAttackerHealth.asset";
        public const string MoralityDataFolder = "Assets/Data/Morality";
        public const string WeightyTrainingAttackerAssetPath = CombatDataFolder + "/WeightyTrainingAttacker.asset";
        public const string TestRestarterName = "Test_Restarter";
        public const string TrainingDummyName = "Training_Dummy";
        public const string TrainingAttackerName = "Training_Attacker";

        [MenuItem("DarkFantasyGD/Dev Setup/Create Test & Boot Scenes")]
        public static void CreateTestAndBootScenes()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                Debug.Log("[DevSetup] Operación cancelada: hay escenas sin guardar.");
                return;
            }

            AssetDatabase.Refresh();

            Sprite characterSprite = EnsureCharacterSprite();
            if (characterSprite == null)
            {
                Debug.LogError(
                    "[DevSetup] Operación detenida: no se pudo importar el sprite del personaje. " +
                    "El jugador habría quedado invisible.");
                return;
            }

            if (!CreateTestScene(characterSprite))
            {
                Debug.Log("[DevSetup] No se creó TestLighting; operación detenida.");
                return;
            }

            if (!CreateBootScene())
            {
                Debug.Log("[DevSetup] No se creó Boot; operación detenida.");
                return;
            }

            RegisterBootInBuild();
            Debug.Log("[DevSetup] Escenas TestLighting y Boot creadas correctamente.");
        }

        private static bool ImportCharacterTexture()
        {
            TextureImporter importer = AssetImporter.GetAtPath(CharacterPng) as TextureImporter;
            if (importer == null)
            {
                Debug.LogWarning("[DevSetup] No se encontro el importer de la textura.");
                return false;
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 32f;
            importer.filterMode = FilterMode.Point;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
            return true;
        }

        /// <summary>
        /// Devuelve el sprite del personaje, reparando su .meta si Unity lo ignoró por estar corrupto.
        /// </summary>
        private static Sprite EnsureCharacterSprite()
        {
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(CharacterPng);
            if (sprite != null)
            {
                return sprite;
            }

            if (!System.IO.File.Exists(CharacterPng))
            {
                Debug.LogError($"[DevSetup] No existe el archivo '{CharacterPng}'.");
                return null;
            }

            Debug.LogWarning(
                $"[DevSetup] '{CharacterPng}' no carga como Sprite. Se regenerará su .meta " +
                "(el asset no está referenciado por ninguna escena, así que es seguro).");

            RegenerateCharacterMeta();

            if (!ImportCharacterTexture())
            {
                return null;
            }

            sprite = AssetDatabase.LoadAssetAtPath<Sprite>(CharacterPng);
            if (sprite == null)
            {
                Debug.LogError(
                    $"[DevSetup] No se pudo importar '{CharacterPng}' como Sprite. " +
                    "Revisa que el PNG sea válido y vuelve a ejecutar la herramienta.");
            }

            return sprite;
        }

        private static void RegenerateCharacterMeta()
        {
            string metaPath = CharacterPng + ".meta";
            if (System.IO.File.Exists(metaPath))
            {
                System.IO.File.Delete(metaPath);
            }

            AssetDatabase.ImportAsset(CharacterPng, ImportAssetOptions.ForceSynchronousImport);
        }

        private static bool CreateTestScene(Sprite characterSprite)
        {
            if (!ConfirmOverwrite(TestScenePath))
            {
                return false;
            }

            EnsureFolder(LevelsFolder);

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            CreateCamera();
            CreateGlobalLight();
            CreateWarmLight();
            GameObject player = CreateCharacter(characterSprite);
            CreateTrainingDummy(characterSprite);
            CreateTrainingAttacker(characterSprite, player.transform);

            if (!EditorSceneManager.SaveScene(scene, TestScenePath))
            {
                Debug.LogError($"[DevSetup] No se pudo guardar la escena en '{TestScenePath}'.");
                return false;
            }

            return true;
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

        private static GameObject CreateCharacter(Sprite sprite)
        {
            Material material = LoadSpriteMaterial();
            PlayerMovementData movementData = EnsureDefaultMovementData();
            PlayerAttackData attackData = EnsureDefaultAttackData();
            PlayerParryData parryData = EnsureDefaultParryData();

            GameObject go = new GameObject("Player_Placeholder");
            go.transform.localScale = new Vector3(2f, 2f, 1f);

            SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            if (material != null) renderer.sharedMaterial = material;

            Rigidbody2D body = go.AddComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.constraints = RigidbodyConstraints2D.FreezeRotation;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            CapsuleCollider2D feetCollider = go.AddComponent<CapsuleCollider2D>();
            ConfigureFeetCollider(feetCollider, sprite);

            PlayerInputReader inputReader = go.AddComponent<PlayerInputReader>();
            PlayerController controller = go.AddComponent<PlayerController>();

            SerializedObject serializedController = new SerializedObject(controller);
            serializedController.FindProperty("movementData").objectReferenceValue = movementData;
            serializedController.FindProperty("attackData").objectReferenceValue = attackData;
            serializedController.FindProperty("parryData").objectReferenceValue = parryData;
            serializedController.FindProperty("inputReader").objectReferenceValue = inputReader;
            serializedController.FindProperty("spriteRenderer").objectReferenceValue = renderer;
            serializedController.ApplyModifiedPropertiesWithoutUndo();

            AddFeedbackTint(controller, renderer);
            return go;
        }

        /// <summary>Añade PlayerFeedbackTint con sus referencias asignadas.</summary>
        private static PlayerFeedbackTint AddFeedbackTint(PlayerController controller, SpriteRenderer renderer)
        {
            PlayerFeedbackTint tint = controller.gameObject.AddComponent<PlayerFeedbackTint>();
            ConfigureFeedbackTint(tint, controller, renderer);
            return tint;
        }

        private static void ConfigureFeedbackTint(
            PlayerFeedbackTint tint,
            PlayerController controller,
            SpriteRenderer renderer)
        {
            SerializedObject serializedTint = new SerializedObject(tint);
            serializedTint.FindProperty("controller").objectReferenceValue = controller;
            serializedTint.FindProperty("spriteRenderer").objectReferenceValue = renderer;
            serializedTint.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// Crea el enemigo de prueba completo en diagonal respecto al jugador (se acerca en ángulo).
        /// </summary>
        private static GameObject CreateTrainingAttacker(Sprite sprite, Transform target)
        {
            TrainingAttackerData attackerData = EnsureDefaultTrainingAttackerData();
            Material material = LoadSpriteMaterial();

            GameObject go = new GameObject(TrainingAttackerName);
            go.transform.position = new Vector3(-4f, 3f, 0f);
            go.transform.localScale = new Vector3(2f, 2f, 1f);

            SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = new Color(0.75f, 0.45f, 0.85f, 1f);
            if (material != null) renderer.sharedMaterial = material;

            Rigidbody2D body = go.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Dynamic;
            body.gravityScale = 0f;
            body.constraints = RigidbodyConstraints2D.FreezeRotation;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;

            // Collider sólido solo en los pies; el hurtbox trigger cubre el cuerpo para el hitbox del jugador.
            CapsuleCollider2D feet = go.AddComponent<CapsuleCollider2D>();
            ConfigureFeetCollider(feet, sprite);

            BoxCollider2D hurtbox = go.AddComponent<BoxCollider2D>();
            hurtbox.isTrigger = true;
            hurtbox.size = (Vector2)sprite.bounds.size * 0.8f;
            hurtbox.offset = Vector2.zero;

            LineRenderer outline = CreateTelegraphLine(go.transform, "TelegraphOutline", material);
            LineRenderer progress = CreateTelegraphLine(go.transform, "TelegraphProgress", material);

            TrainingAttacker attacker = go.AddComponent<TrainingAttacker>();

            SerializedObject serializedAttacker = new SerializedObject(attacker);
            serializedAttacker.FindProperty("data").objectReferenceValue = attackerData;
            serializedAttacker.FindProperty("spriteRenderer").objectReferenceValue = renderer;
            serializedAttacker.FindProperty("body").objectReferenceValue = body;
            serializedAttacker.FindProperty("telegraphOutline").objectReferenceValue = outline;
            serializedAttacker.FindProperty("telegraphProgress").objectReferenceValue = progress;
            serializedAttacker.FindProperty("target").objectReferenceValue = target;
            serializedAttacker.ApplyModifiedPropertiesWithoutUndo();
            return go;
        }

        private static LineRenderer CreateTelegraphLine(Transform parent, string name, Material material)
        {
            GameObject child = new GameObject(name);
            child.transform.SetParent(parent, false);

            LineRenderer line = child.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.widthMultiplier = 0.06f;
            line.numCapVertices = 2;
            line.numCornerVertices = 2;
            line.sortingOrder = 5000;
            if (material != null) line.sharedMaterial = material;
            line.enabled = false;
            return child.GetComponent<LineRenderer>();
        }

        public static TrainingAttackerData EnsureDefaultTrainingAttackerData()
        {
            EnsureFolder(CombatDataFolder);

            TrainingAttackerData attackerData =
                AssetDatabase.LoadAssetAtPath<TrainingAttackerData>(DefaultTrainingAttackerAssetPath);
            if (attackerData != null)
            {
                return attackerData;
            }

            attackerData = ScriptableObject.CreateInstance<TrainingAttackerData>();
            AssetDatabase.CreateAsset(attackerData, DefaultTrainingAttackerAssetPath);
            AssetDatabase.SaveAssets();
            return attackerData;
        }

        /// <summary>True si el enemigo tiene datos, referencias, física y colliders esperados.</summary>
        private static bool IsEnemyComplete(TrainingAttacker attacker)
        {
            SerializedObject so = new SerializedObject(attacker);
            Rigidbody2D body = attacker.GetComponent<Rigidbody2D>();

            bool hasTrigger = false;
            bool hasSolid = false;
            foreach (Collider2D collider in attacker.GetComponents<Collider2D>())
            {
                if (collider.isTrigger) hasTrigger = true;
                else hasSolid = true;
            }

            return so.FindProperty("data").objectReferenceValue != null
                && so.FindProperty("target").objectReferenceValue != null
                && so.FindProperty("spriteRenderer").objectReferenceValue != null
                && so.FindProperty("body").objectReferenceValue != null
                && so.FindProperty("telegraphOutline").objectReferenceValue != null
                && so.FindProperty("telegraphProgress").objectReferenceValue != null
                && body != null
                && body.bodyType == RigidbodyType2D.Dynamic
                && hasTrigger
                && hasSolid;
        }

        /// <summary>
        /// Prepara TestLighting para probar al enemigo (idempotente): deja exactamente un
        /// Training_Attacker completo y guarda solo si hubo cambios.
        /// </summary>
        [MenuItem("DarkFantasyGD/Dev Setup/Setup Enemy Test")]
        public static void SetupEnemyTest()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                Debug.Log("[DevSetup] Operación cancelada: hay escenas sin guardar.");
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(TestScenePath, OpenSceneMode.Single);
            if (!scene.IsValid() || !scene.isLoaded)
            {
                Debug.LogError($"[DevSetup] No se pudo abrir la escena '{TestScenePath}'.");
                return;
            }

            EnsureDefaultTrainingAttackerData();

            PlayerController player = null;
            List<TrainingAttacker> attackers = new List<TrainingAttacker>();
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (player == null)
                {
                    player = root.GetComponentInChildren<PlayerController>(true);
                }

                attackers.AddRange(root.GetComponentsInChildren<TrainingAttacker>(true));
            }

            if (player == null)
            {
                Debug.LogError("[DevSetup] No hay PlayerController en la escena de prueba.");
                return;
            }

            int changes = 0;
            bool valid = attackers.Count == 1 && IsEnemyComplete(attackers[0]);

            if (!valid)
            {
                foreach (TrainingAttacker attacker in attackers)
                {
                    UnityEngine.Object.DestroyImmediate(attacker.gameObject);
                    changes++;
                }

                SpriteRenderer playerRenderer = player.GetComponent<SpriteRenderer>();
                Sprite sprite = playerRenderer != null ? playerRenderer.sprite : null;
                if (sprite == null)
                {
                    sprite = EnsureCharacterSprite();
                }

                if (sprite == null)
                {
                    Debug.LogError("[DevSetup] No hay sprite para crear Training_Attacker.");
                    return;
                }

                CreateTrainingAttacker(sprite, player.transform);
                changes++;
            }

            if (changes > 0)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene))
                {
                    Debug.LogError($"[DevSetup] No se pudo guardar '{scene.name}'.");
                    return;
                }
            }

            Debug.Log($"[DevSetup] Setup Enemy Test: {changes} cambio(s) aplicados.");
        }

        /// <summary>
        /// Prepara TestLighting para probar el parry (idempotente): parryData, feedback y Training_Attacker.
        /// </summary>
        [MenuItem("DarkFantasyGD/Dev Setup/Setup Parry Test")]
        public static void SetupParryTest()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                Debug.Log("[DevSetup] Operación cancelada: hay escenas sin guardar.");
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(TestScenePath, OpenSceneMode.Single);
            if (!scene.IsValid() || !scene.isLoaded)
            {
                Debug.LogError($"[DevSetup] No se pudo abrir la escena '{TestScenePath}'.");
                return;
            }

            PlayerParryData parryData = EnsureDefaultParryData();
            PlayerAttackData attackData = EnsureDefaultAttackData();
            PlayerController player = null;
            bool attackerExists = false;
            int changes = 0;

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (player == null)
                {
                    player = root.GetComponentInChildren<PlayerController>(true);
                }

                if (root.GetComponentInChildren<TrainingAttacker>(true) != null)
                {
                    attackerExists = true;
                }
            }

            if (player == null)
            {
                Debug.LogError("[DevSetup] No hay PlayerController en la escena de prueba.");
                return;
            }

            SerializedObject serializedController = new SerializedObject(player);
            SerializedProperty parryProperty = serializedController.FindProperty("parryData");
            if (parryProperty.objectReferenceValue == null)
            {
                parryProperty.objectReferenceValue = parryData;
                changes++;
            }

            SerializedProperty attackProperty = serializedController.FindProperty("attackData");
            if (attackProperty.objectReferenceValue == null)
            {
                attackProperty.objectReferenceValue = attackData;
                changes++;
            }

            serializedController.ApplyModifiedPropertiesWithoutUndo();

            SpriteRenderer playerRenderer = player.GetComponent<SpriteRenderer>();
            PlayerFeedbackTint tint = player.GetComponent<PlayerFeedbackTint>();
            if (tint == null)
            {
                AddFeedbackTint(player, playerRenderer);
                changes++;
            }
            else
            {
                SerializedObject serializedTint = new SerializedObject(tint);
                if (serializedTint.FindProperty("controller").objectReferenceValue == null
                    || serializedTint.FindProperty("spriteRenderer").objectReferenceValue == null)
                {
                    ConfigureFeedbackTint(tint, player, playerRenderer);
                    changes++;
                }
            }

            if (!attackerExists)
            {
                Sprite sprite = playerRenderer != null ? playerRenderer.sprite : null;
                if (sprite == null)
                {
                    sprite = EnsureCharacterSprite();
                }

                if (sprite == null)
                {
                    Debug.LogError("[DevSetup] No hay sprite para crear Training_Attacker.");
                    return;
                }

                CreateTrainingAttacker(sprite, player.transform);
                changes++;
            }

            EditorUtility.SetDirty(player);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
            {
                Debug.LogError($"[DevSetup] No se pudo guardar '{scene.name}'.");
                return;
            }

            Debug.Log($"[DevSetup] Setup Parry Test: {changes} cambio(s) aplicados.");
        }

        /// <summary>
        /// Prepara TestLighting para probar vida, daño y reinicio (idempotente). Orden recomendado:
        /// ejecutar SetupEnemyTest primero y este menú después (si SetupEnemyTest recrea el enemigo,
        /// este menú le vuelve a añadir Health y la barra). Guarda solo si hubo cambios.
        /// </summary>
        [MenuItem("DarkFantasyGD/Dev Setup/Setup Health Test")]
        public static void SetupHealthTest()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                Debug.Log("[DevSetup] Operación cancelada: hay escenas sin guardar.");
                return;
            }

            int changes = 0;

            Scene scene = EditorSceneManager.OpenScene(TestScenePath, OpenSceneMode.Single);
            if (!scene.IsValid() || !scene.isLoaded)
            {
                Debug.LogError($"[DevSetup] No se pudo abrir la escena '{TestScenePath}'.");
                return;
            }

            PlayerController player = null;
            List<TrainingAttacker> attackers = new List<TrainingAttacker>();
            Core.TestSceneRestarter restarter = null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (player == null) player = root.GetComponentInChildren<PlayerController>(true);
                if (restarter == null) restarter = root.GetComponentInChildren<Core.TestSceneRestarter>(true);
                attackers.AddRange(root.GetComponentsInChildren<TrainingAttacker>(true));
            }

            if (player == null || attackers.Count != 1)
            {
                Debug.LogError("[DevSetup] Hace falta un PlayerController y exactamente un TrainingAttacker en la escena.");
                return;
            }

            TrainingAttacker attacker = attackers[0];

            // Se cargan tras abrir la escena (modo Single descarga assets no usados y dejaría referencias nulas).
            HealthData playerHealthData = EnsureHealthData(
                DefaultPlayerHealthAssetPath, 50f, 0.6f, 8f, 0.12f, ref changes);
            HealthData attackerHealthData = EnsureHealthData(
                DefaultTrainingAttackerHealthAssetPath, 60f, 0.25f, 6f, 0.1f, ref changes);

            Health playerHealth = EnsureHealthComponent(player.gameObject, playerHealthData, ref changes);
            Health attackerHealth = EnsureHealthComponent(attacker.gameObject, attackerHealthData, ref changes);
            EnsureHealthBar(player.gameObject, playerHealth, new Color(0.25f, 0.8f, 0.3f), ref changes);
            EnsureHealthBar(attacker.gameObject, attackerHealth, new Color(0.85f, 0.15f, 0.15f), ref changes);
            AssignReference(player, "health", playerHealth, ref changes);
            AssignReference(attacker, "health", attackerHealth, ref changes);

            if (restarter == null)
            {
                restarter = new GameObject(TestRestarterName).AddComponent<Core.TestSceneRestarter>();
                changes++;
            }

            AssignReference(restarter, "playerHealth", playerHealth, ref changes);
            AssignReference(restarter, "enemyHealth", attackerHealth, ref changes);

            if (EnsureSceneInBuild(TestScenePath))
            {
                changes++;
            }

            if (changes > 0)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene))
                {
                    Debug.LogError($"[DevSetup] No se pudo guardar '{scene.name}'.");
                    return;
                }
            }

            Debug.Log($"[DevSetup] Setup Health Test: {changes} cambio(s) aplicados.");
        }

        /// <summary>
        /// Prepara la moralidad en combate sobre la escena de prueba (ejecutar tras Setup Health Test).
        /// Idempotente: reutiliza assets y componentes existentes y guarda solo si hubo cambios.
        /// </summary>
        [MenuItem("DarkFantasyGD/Dev Setup/Setup Morality Test")]
        public static void SetupMoralityTest()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                Debug.Log("[DevSetup] Operación cancelada: hay escenas sin guardar.");
                return;
            }

            int changes = 0;

            Scene scene = EditorSceneManager.OpenScene(TestScenePath, OpenSceneMode.Single);
            if (!scene.IsValid() || !scene.isLoaded)
            {
                Debug.LogError($"[DevSetup] No se pudo abrir la escena '{TestScenePath}'.");
                return;
            }

            PlayerController player = null;
            Camera sceneCamera = null;
            MoralityDebugPanel debugPanel = null;
            List<TrainingAttacker> attackers = new List<TrainingAttacker>();
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (player == null) player = root.GetComponentInChildren<PlayerController>(true);
                if (sceneCamera == null) sceneCamera = root.GetComponentInChildren<Camera>(true);
                if (debugPanel == null) debugPanel = root.GetComponentInChildren<MoralityDebugPanel>(true);
                attackers.AddRange(root.GetComponentsInChildren<TrainingAttacker>(true));
            }

            if (player == null || attackers.Count != 1 || sceneCamera == null)
            {
                Debug.LogError("[DevSetup] Hace falta un PlayerController, una cámara y exactamente un TrainingAttacker en la escena.");
                return;
            }

            TrainingAttacker attacker = attackers[0];

            // Assets (se cargan tras abrir la escena: el modo Single descarga assets no usados).
            MoralityData moralityData = EnsureDataAsset<MoralityData>(MoralityDataFolder + "/DefaultMorality.asset", ref changes);
            MoralStyleData styleData = EnsureDataAsset<MoralStyleData>(MoralityDataFolder + "/DefaultMoralStyle.asset", ref changes);
            PlayerMercyData mercyData = EnsureDataAsset<PlayerMercyData>(PlayerDataFolder + "/DefaultPlayerMercy.asset", ref changes);
            PlayerRadianceData radianceData = EnsureDataAsset<PlayerRadianceData>(PlayerDataFolder + "/DefaultPlayerRadiance.asset", ref changes);
            TrainingAttackerData commonData = EnsureDefaultTrainingAttackerData();
            TrainingAttackerData weightyData = EnsureWeightyAttackerData(commonData, ref changes);

            // Jugador: moralidad y datos de piedad y Resplandor.
            PlayerMorality playerMorality = player.GetComponent<PlayerMorality>();
            if (playerMorality == null)
            {
                playerMorality = player.gameObject.AddComponent<PlayerMorality>();
                changes++;
            }

            AssignReference(playerMorality, "moralityData", moralityData, ref changes);
            AssignReference(playerMorality, "styleData", styleData, ref changes);
            AssignReference(player, "mercyData", mercyData, ref changes);
            AssignReference(player, "morality", playerMorality, ref changes);
            AssignReference(player, "radianceData", radianceData, ref changes);

            // La cámara lenta ya es del Veredicto del jugador: se retira el objeto de la antigua cámara lenta.
            RemoveLegacySlowMotion(scene, ref changes);

            // Aviso de rematar o perdonar sobre el enemigo.
            MercyPromptPlaceholder prompt = attacker.GetComponent<MercyPromptPlaceholder>();
            if (prompt == null)
            {
                prompt = attacker.gameObject.AddComponent<MercyPromptPlaceholder>();
                changes++;
            }

            AssignReference(prompt, "worldCamera", sceneCamera, ref changes);
            AssignReference(prompt, "attacker", attacker, ref changes);

            // Anillo del Resplandor como hijo del jugador.
            RadianceBurstPlaceholder burst = player.GetComponentInChildren<RadianceBurstPlaceholder>(true);
            if (burst == null)
            {
                GameObject burstObject = new GameObject("RadianceBurst");
                burstObject.transform.SetParent(player.transform, false);
                burst = burstObject.AddComponent<RadianceBurstPlaceholder>();
                LineRenderer ring = CreateTelegraphLine(burstObject.transform, "RadianceRing", LoadSpriteMaterial());
                AssignReference(burst, "ring", ring, ref changes);
                changes++;
            }

            AssignReference(burst, "player", player, ref changes);

            // Panel de depuración.
            if (debugPanel == null)
            {
                debugPanel = new GameObject("Morality_Debug").AddComponent<MoralityDebugPanel>();
                changes++;
            }

            AssignReference(debugPanel, "morality", playerMorality, ref changes);
            AssignReference(debugPanel, "attacker", attacker, ref changes);
            AssignReference(debugPanel, "commonData", commonData, ref changes);
            AssignReference(debugPanel, "weightyData", weightyData, ref changes);

            if (changes > 0)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene))
                {
                    Debug.LogError($"[DevSetup] No se pudo guardar '{scene.name}'.");
                    return;
                }
            }

            Debug.Log($"[DevSetup] Setup Morality Test: {changes} cambio(s) aplicados.");
        }

        private static T EnsureDataAsset<T>(string path, ref int changes) where T : ScriptableObject
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null)
            {
                return asset;
            }

            EnsureFolder(System.IO.Path.GetDirectoryName(path).Replace('\\', '/'));
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            AssetDatabase.SaveAssets();
            changes++;
            return asset;
        }

        /// <summary>Crea el TrainingAttackerData con peso copiando los valores del común.</summary>
        private static TrainingAttackerData EnsureWeightyAttackerData(TrainingAttackerData source, ref int changes)
        {
            TrainingAttackerData weighty = AssetDatabase.LoadAssetAtPath<TrainingAttackerData>(WeightyTrainingAttackerAssetPath);
            if (weighty != null)
            {
                return weighty;
            }

            weighty = ScriptableObject.CreateInstance<TrainingAttackerData>();
            EditorUtility.CopySerialized(source, weighty);
            weighty.SetWeight(EnemyWeight.Weighty);
            AssetDatabase.CreateAsset(weighty, WeightyTrainingAttackerAssetPath);
            AssetDatabase.SaveAssets();
            changes++;
            return weighty;
        }

        /// <summary>
        /// Elimina los objetos vacíos que alojaban el antiguo script de cámara lenta (WeightyMercySlowMotion, ya borrado):
        /// quedan en las escenas como GameObjects con un script perdido. Solo borra los que se llaman "...SlowMotion"
        /// y no tienen más componentes que el Transform y el script perdido.
        /// </summary>
        private static void RemoveLegacySlowMotion(Scene scene, ref int changes)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (!root.name.EndsWith("SlowMotion", System.StringComparison.Ordinal)
                    || GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(root) == 0
                    || root.transform.childCount > 0
                    || root.GetComponents<Component>().Length > 2)
                {
                    continue;
                }

                UnityEngine.Object.DestroyImmediate(root);
                changes++;
            }
        }

        /// <summary>True si algún objeto raíz de la escena tiene un nombre que termina en el sufijo dado (para checks).</summary>
        public static bool HasRootEndingWith(Scene scene, string suffix)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name.EndsWith(suffix, System.StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Deja el array serializado con un único elemento (idempotente).</summary>
        private static void EnsureObjectArray(
            UnityEngine.Object owner,
            string property,
            UnityEngine.Object element,
            ref int changes)
        {
            SerializedObject so = new SerializedObject(owner);
            SerializedProperty array = so.FindProperty(property);
            if (array.arraySize == 1 && array.GetArrayElementAtIndex(0).objectReferenceValue == element)
            {
                return;
            }

            array.arraySize = 1;
            array.GetArrayElementAtIndex(0).objectReferenceValue = element;
            so.ApplyModifiedPropertiesWithoutUndo();
            changes++;
        }

        private static HealthData EnsureHealthData(
            string path,
            float maxHealth,
            float invulnerability,
            float knockbackSpeed,
            float knockbackDuration,
            ref int changes)
        {
            HealthData data = AssetDatabase.LoadAssetAtPath<HealthData>(path);
            if (data != null)
            {
                return data;
            }

            EnsureFolder(System.IO.Path.GetDirectoryName(path).Replace('\\', '/'));
            data = ScriptableObject.CreateInstance<HealthData>();
            data.Configure(maxHealth, invulnerability, knockbackSpeed, knockbackDuration);
            AssetDatabase.CreateAsset(data, path);
            AssetDatabase.SaveAssets();
            changes++;
            return data;
        }

        private static Health EnsureHealthComponent(GameObject go, HealthData data, ref int changes)
        {
            Health health = go.GetComponent<Health>();
            if (health == null)
            {
                health = go.AddComponent<Health>();
                changes++;
            }

            AssignReference(health, "data", data, ref changes);
            return health;
        }

        private static void EnsureHealthBar(GameObject go, Health health, Color fillColor, ref int changes)
        {
            HealthBarPlaceholder bar = go.GetComponent<HealthBarPlaceholder>();
            if (bar == null)
            {
                bar = go.AddComponent<HealthBarPlaceholder>();
                SerializedObject created = new SerializedObject(bar);
                created.FindProperty("fillColor").colorValue = fillColor;
                created.ApplyModifiedPropertiesWithoutUndo();
                changes++;
            }

            AssignReference(bar, "health", health, ref changes);
            AssignReference(bar, "characterRenderer", go.GetComponentInChildren<SpriteRenderer>(), ref changes);
        }

        /// <summary>Asigna una referencia serializada solo si difiere (para que el menú sea idempotente).</summary>
        private static void AssignReference(
            UnityEngine.Object owner,
            string property,
            UnityEngine.Object value, ref int changes)
        {
            // Referencia destruida o descargada ("fake null"): no se puede asignar y no debe pasar por válida.
            if (!object.ReferenceEquals(value, null) && value == null)
            {
                Debug.LogError($"[DevSetup] La referencia para '{property}' en '{owner.name}' es inválida (fake null).");
                return;
            }

            SerializedObject so = new SerializedObject(owner);
            SerializedProperty prop = so.FindProperty(property);
            if (prop.objectReferenceValue == value)
            {
                return;
            }

            prop.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
            changes++;
        }

        /// <summary>Añade la escena a Build Settings sin tocar las existentes. Devuelve true si la añadió.</summary>
        private static bool EnsureSceneInBuild(string scenePath)
        {
            EditorBuildSettingsScene[] current = EditorBuildSettings.scenes;
            foreach (EditorBuildSettingsScene existing in current)
            {
                if (existing.path == scenePath)
                {
                    return false;
                }
            }

            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(current)
            {
                new EditorBuildSettingsScene(scenePath, true)
            };
            EditorBuildSettings.scenes = scenes.ToArray();
            return true;
        }

        /// <summary>True si la escena figura en Build Settings.</summary>
        public static bool IsSceneInBuild(string scenePath)
        {
            foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
            {
                if (scene.path == scenePath)
                {
                    return true;
                }
            }

            return false;
        }

        public static PlayerParryData EnsureDefaultParryData()
        {
            EnsureFolder(PlayerDataFolder);

            PlayerParryData parryData = AssetDatabase.LoadAssetAtPath<PlayerParryData>(DefaultParryAssetPath);
            if (parryData != null)
            {
                return parryData;
            }

            parryData = ScriptableObject.CreateInstance<PlayerParryData>();
            AssetDatabase.CreateAsset(parryData, DefaultParryAssetPath);
            AssetDatabase.SaveAssets();
            return parryData;
        }

        /// <summary>
        /// Crea el objetivo de práctica a la derecha del jugador.
        /// </summary>
        private static GameObject CreateTrainingDummy(Sprite sprite)
        {
            GameObject go = new GameObject(TrainingDummyName);
            go.transform.position = new Vector3(2.5f, 0f, 0f);
            go.transform.localScale = new Vector3(2f, 2f, 1f);

            SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = new Color(0.6f, 0.6f, 0.6f, 1f);
            Material material = LoadSpriteMaterial();
            if (material != null) renderer.sharedMaterial = material;

            go.AddComponent<BoxCollider2D>();
            TrainingDummy dummy = go.AddComponent<TrainingDummy>();

            SerializedObject serializedDummy = new SerializedObject(dummy);
            serializedDummy.FindProperty("spriteRenderer").objectReferenceValue = renderer;
            serializedDummy.ApplyModifiedPropertiesWithoutUndo();
            return go;
        }

        /// <summary>
        /// Prepara la escena de prueba para el ataque: asigna attackData y crea el Training_Dummy si faltan.
        /// </summary>
        [MenuItem("DarkFantasyGD/Dev Setup/Setup Attack Test")]
        public static void SetupAttackTest()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                Debug.Log("[DevSetup] Operación cancelada: hay escenas sin guardar.");
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(TestScenePath, OpenSceneMode.Single);
            if (!scene.IsValid() || !scene.isLoaded)
            {
                Debug.LogError($"[DevSetup] No se pudo abrir la escena '{TestScenePath}'.");
                return;
            }

            PlayerAttackData attackData = EnsureDefaultAttackData();
            int assigned = 0;
            bool dummyExists = false;
            Sprite playerSprite = null;

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (PlayerController controller in root.GetComponentsInChildren<PlayerController>(true))
                {
                    SerializedObject serializedController = new SerializedObject(controller);
                    SerializedProperty property = serializedController.FindProperty("attackData");
                    if (property.objectReferenceValue == null)
                    {
                        property.objectReferenceValue = attackData;
                        serializedController.ApplyModifiedPropertiesWithoutUndo();
                        EditorUtility.SetDirty(controller);
                        assigned++;
                    }

                    SpriteRenderer renderer = controller.GetComponent<SpriteRenderer>();
                    if (renderer != null)
                    {
                        playerSprite = renderer.sprite;
                    }
                }

                if (root.GetComponentInChildren<TrainingDummy>(true) != null)
                {
                    dummyExists = true;
                }
            }

            bool created = false;
            if (!dummyExists)
            {
                if (playerSprite == null)
                {
                    playerSprite = EnsureCharacterSprite();
                }

                if (playerSprite == null)
                {
                    Debug.LogError("[DevSetup] No hay sprite para crear Training_Dummy.");
                    return;
                }

                CreateTrainingDummy(playerSprite);
                created = true;
            }

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
            {
                Debug.LogError($"[DevSetup] No se pudo guardar '{scene.name}'.");
                return;
            }

            Debug.Log(
                $"[DevSetup] Setup Attack Test: attackData asignado en {assigned} jugador(es); " +
                $"Training_Dummy {(created ? "creado" : "ya existía")}.");
        }

        public static PlayerAttackData EnsureDefaultAttackData()
        {
            EnsureFolder(PlayerDataFolder);

            PlayerAttackData attackData = AssetDatabase.LoadAssetAtPath<PlayerAttackData>(DefaultAttackAssetPath);
            if (attackData != null)
            {
                return attackData;
            }

            attackData = ScriptableObject.CreateInstance<PlayerAttackData>();
            AssetDatabase.CreateAsset(attackData, DefaultAttackAssetPath);
            AssetDatabase.SaveAssets();
            return attackData;
        }

        /// <summary>
        /// Configura una cápsula horizontal en la franja de pies del sprite (borde inferior = base del sprite).
        /// </summary>
        private static void ConfigureFeetCollider(CapsuleCollider2D collider, Sprite sprite)
        {
            Vector2 spriteSize = sprite.bounds.size.sqrMagnitude > 0f
                ? (Vector2)sprite.bounds.size
                : Vector2.one;

            collider.direction = CapsuleDirection2D.Horizontal;
            collider.size = new Vector2(
                spriteSize.x * 0.6f,
                Mathf.Max(spriteSize.y * 0.15f, 0.1f));
            collider.offset = new Vector2(
                0f,
                -spriteSize.y * 0.5f + collider.size.y * 0.5f);
        }

        /// <summary>
        /// Repara el collider de pies del jugador en la escena de prueba (válido en batchmode).
        /// </summary>
        [MenuItem("DarkFantasyGD/Dev Setup/Repair Player Feet Collider")]
        public static void RepairPlayerFeetCollider()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                Debug.Log("[DevSetup] Operación cancelada: hay escenas sin guardar.");
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(TestScenePath, OpenSceneMode.Single);
            if (!scene.IsValid() || !scene.isLoaded)
            {
                Debug.LogError($"[DevSetup] No se pudo abrir la escena '{TestScenePath}'.");
                return;
            }

            int repaired = 0;

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (PlayerController controller in root.GetComponentsInChildren<PlayerController>(true))
                {
                    CapsuleCollider2D collider = controller.GetComponent<CapsuleCollider2D>();
                    SpriteRenderer renderer = controller.GetComponent<SpriteRenderer>();
                    Sprite sprite = renderer != null ? renderer.sprite : null;

                    if (collider == null || sprite == null)
                    {
                        Debug.LogError(
                            $"[DevSetup] '{controller.name}' no tiene CapsuleCollider2D o sprite; no se repara.");
                        return;
                    }

                    Undo.RecordObject(collider, "Repair Player Feet Collider");
                    ConfigureFeetCollider(collider, sprite);
                    EditorUtility.SetDirty(collider);
                    repaired++;
                }
            }

            if (repaired == 0)
            {
                Debug.LogError(
                    "[DevSetup] No se encontró ningún PlayerController en la escena abierta.");
                return;
            }

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
            {
                Debug.LogError($"[DevSetup] El collider se reparó, pero no se pudo guardar '{scene.name}'.");
                return;
            }

            Debug.Log($"[DevSetup] Collider de pies reparado en {repaired} jugador(es) de '{scene.name}'.");
        }

        public static PlayerMovementData EnsureDefaultMovementData()
        {
            EnsureFolder(PlayerDataFolder);

            PlayerMovementData movementData =
                AssetDatabase.LoadAssetAtPath<PlayerMovementData>(DefaultMovementAssetPath);

            if (movementData != null)
            {
                return movementData;
            }

            movementData = ScriptableObject.CreateInstance<PlayerMovementData>();
            AssetDatabase.CreateAsset(movementData, DefaultMovementAssetPath);
            AssetDatabase.SaveAssets();
            return movementData;
        }

        private static Material LoadSpriteMaterial()
        {
            return AssetDatabase.LoadAssetAtPath<Material>(
                "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Lit-Default.mat");
        }

        /// <summary>
        /// Repara el sprite del jugador en la escena abierta sin regenerar la escena.
        /// Útil cuando el SpriteRenderer quedó sin sprite por un .meta corrupto.
        /// </summary>
        [MenuItem("DarkFantasyGD/Dev Setup/Repair Player Sprite")]
        public static void RepairPlayerSprite()
        {
            Sprite sprite = EnsureCharacterSprite();
            if (sprite == null)
            {
                Debug.LogError("[DevSetup] No se pudo reparar el sprite del personaje.");
                return;
            }

            Scene scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || !scene.isLoaded)
            {
                Debug.LogError("[DevSetup] No hay una escena válida abierta.");
                return;
            }

            Material material = LoadSpriteMaterial();
            int repaired = 0;

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (SpriteRenderer renderer in root.GetComponentsInChildren<SpriteRenderer>(true))
                {
                    if (renderer.GetComponentInParent<PlayerController>() == null)
                    {
                        continue;
                    }

                    Undo.RecordObject(renderer, "Repair Player Sprite");
                    renderer.sprite = sprite;
                    if (renderer.sharedMaterial == null && material != null)
                    {
                        renderer.sharedMaterial = material;
                    }

                    EditorUtility.SetDirty(renderer);
                    repaired++;
                }
            }

            if (repaired == 0)
            {
                Debug.LogError(
                    "[DevSetup] No se encontró ningún PlayerController con SpriteRenderer en la escena abierta.");
                return;
            }

            EditorSceneManager.MarkSceneDirty(scene);
            if (string.IsNullOrEmpty(scene.path) || !EditorSceneManager.SaveScene(scene))
            {
                Debug.LogWarning(
                    "[DevSetup] El sprite se reparó, pero la escena no se pudo guardar. Guarda con Ctrl+S.");
                return;
            }

            Debug.Log($"[DevSetup] Sprite del jugador reparado en {repaired} renderer(s) de '{scene.name}'.");
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }

            string parent = System.IO.Path.GetDirectoryName(path)?.Replace('\\', '/');
            string folderName = System.IO.Path.GetFileName(path);

            if (string.IsNullOrEmpty(parent) || string.IsNullOrEmpty(folderName))
            {
                return;
            }

            if (!AssetDatabase.IsValidFolder(parent))
            {
                EnsureFolder(parent);
            }

            AssetDatabase.CreateFolder(parent, folderName);
        }

        private static bool CreateBootScene()
        {
            if (!ConfirmOverwrite(BootScenePath))
            {
                return false;
            }

            EnsureFolder(BootFolder);

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject gameManager = new GameObject("GameManager");
            gameManager.AddComponent<Core.GameManager>();

            GameObject inventory = new GameObject("Inventory");
            inventory.AddComponent<Inventory.PlayerInventory>();

            if (!EditorSceneManager.SaveScene(scene, BootScenePath))
            {
                Debug.LogError($"[DevSetup] No se pudo guardar la escena en '{BootScenePath}'.");
                return false;
            }

            return true;
        }

        private static bool ConfirmOverwrite(string scenePath)
        {
            if (!System.IO.File.Exists(scenePath))
            {
                return true;
            }

            return EditorUtility.DisplayDialog(
                "Sobrescribir escena",
                $"La escena '{scenePath}' ya existe.\n\n¿Quieres sobrescribirla?",
                "Sobrescribir",
                "Cancelar");
        }

        private static void RegisterBootInBuild()
        {
            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            scenes.RemoveAll(s => s.path == BootScenePath);
            scenes.Insert(0, new EditorBuildSettingsScene(BootScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}