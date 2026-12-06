using System.Collections.Generic;
using DarkFantasyGD.Camp;
using DarkFantasyGD.Combat;
using DarkFantasyGD.Companion;
using DarkFantasyGD.Core;
using DarkFantasyGD.Morality;
using DarkFantasyGD.Player;
using DarkFantasyGD.Raid;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace DarkFantasyGD.EditorTools
{
    /// <summary>
    /// Parte de DevSetup para el campamento y el bucle incursión-campamento (archivo aparte para no inflar DevSetup.cs).
    /// Todos los menús son idempotentes: la segunda ejecución da "0 cambio(s)".
    /// </summary>
    public static partial class DevSetup
    {
        public const string CampScenePath = LevelsFolder + "/Camp.unity";
        public const string SessionDataFolder = "Assets/Data/Session";
        public const string CampDataFolder = "Assets/Data/Camp";
        public const string CompanionDataFolder = "Assets/Data/Companion";
        public const string KipStoneName = "Stone";
        public const string RunSessionAssetPath = SessionDataFolder + "/RunSession.asset";
        public const string CampLoopAssetPath = CampDataFolder + "/DefaultCampLoop.asset";
        public const string CampfireMoodAssetPath = CampDataFolder + "/DefaultCampfireMood.asset";
        public const string KipAssetPath = CompanionDataFolder + "/DefaultKip.asset";
        public const string PlaceholderFolder = "Assets/Art/Placeholders";
        public const string SquareSpritePath = PlaceholderFolder + "/WhiteSquare.png";
        public const string CircleSpritePath = PlaceholderFolder + "/WhiteCircle.png";

        public const string CampFireName = "Camp_Fire";
        public const string CampRefugeName = "Camp_Refuge";
        public const string CampRestPointName = "RestPoint";
        public const string CampKipRestPointName = "KipRestPoint";
        public const string CampSpawnName = "Camp_SpawnPoint";
        public const string CampAmbientName = "Camp_AmbientLight";
        public const string CampArrivalName = "Camp_Arrival";
        public const string CampFadeName = "Camp_Fade";
        public const string CampRaidExitName = "Camp_RaidExit";
        public const string KipName = "Kip";
        public const string RaidDirectorName = "Raid_Director";
        public const string RaidDeathLoopName = "Raid_DeathLoop";
        public const string RaidFadeName = "Raid_Fade";
        public const string RaidCampReturnName = "Raid_CampReturn";
        public const string RaidScrapPrefix = "Raid_Scrap_";

        private static readonly Vector2[] RaidScrapPositions =
        {
            new Vector2(3.5f, -2.5f),
            new Vector2(-3f, -3.5f),
            new Vector2(0.5f, -4.5f),
            new Vector2(5.5f, 2.5f)
        };

        // ------------------------------------------------------------------ Escena Camp

        /// <summary>Crea o completa la escena Camp (idempotente) y la deja en Build Settings.</summary>
        [MenuItem("DarkFantasyGD/Setup Camp Scene")]
        public static void SetupCampScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                Debug.Log("[DevSetup] Operación cancelada: hay escenas sin guardar.");
                return;
            }

            int changes = 0;
            bool exists = System.IO.File.Exists(CampScenePath);
            EnsureFolder(LevelsFolder);

            Scene scene = exists
                ? EditorSceneManager.OpenScene(CampScenePath, OpenSceneMode.Single)
                : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            if (!scene.IsValid() || !scene.isLoaded)
            {
                Debug.LogError($"[DevSetup] No se pudo abrir/crear la escena '{CampScenePath}'.");
                return;
            }

            if (!exists)
            {
                changes++;
            }

            // Los assets se cargan tras abrir la escena (el modo Single descarga assets no usados).
            Sprite square = EnsurePlaceholderSprite(SquareSpritePath, false, 32, ref changes);
            Sprite circle = EnsurePlaceholderSprite(CircleSpritePath, true, 64, ref changes);
            Sprite characterSprite = EnsureCharacterSprite();
            if (square == null || circle == null || characterSprite == null)
            {
                Debug.LogError("[DevSetup] Faltan sprites placeholder; Setup Camp Scene detenido.");
                return;
            }

            RunSession session = EnsureDataAsset<RunSession>(RunSessionAssetPath, ref changes);
            CampLoopData loopData = EnsureDataAsset<CampLoopData>(CampLoopAssetPath, ref changes);
            CampfireMoodData moodData = EnsureDataAsset<CampfireMoodData>(CampfireMoodAssetPath, ref changes);
            KipData kipData = EnsureDataAsset<KipData>(KipAssetPath, ref changes);
            MoralityData moralityData = EnsureDataAsset<MoralityData>(MoralityDataFolder + "/DefaultMorality.asset", ref changes);
            MoralStyleData styleData = EnsureDataAsset<MoralStyleData>(MoralityDataFolder + "/DefaultMoralStyle.asset", ref changes);
            PlayerMercyData mercyData = EnsureDataAsset<PlayerMercyData>(PlayerDataFolder + "/DefaultPlayerMercy.asset", ref changes);
            PlayerRadianceData radianceData = EnsureDataAsset<PlayerRadianceData>(PlayerDataFolder + "/DefaultPlayerRadiance.asset", ref changes);
            HealthData playerHealthData = EnsureHealthData(DefaultPlayerHealthAssetPath, 50f, 0.6f, 8f, 0.12f, ref changes);
            Material unlit = LoadUnlitMaterial();

            // Estructura estática.
            if (!HasComponent<Camera>(scene))
            {
                CreateCampCamera();
                changes++;
            }

            Light2D ambient = FindComponentByName<Light2D>(scene, CampAmbientName);
            if (ambient == null)
            {
                GameObject go = new GameObject(CampAmbientName);
                ambient = go.AddComponent<Light2D>();
                ambient.lightType = Light2D.LightType.Global;
                changes++;
            }

            Campfire campfire = FindComponent<Campfire>(scene);
            if (campfire == null)
            {
                campfire = CreateCampfire(circle, square, unlit);
                changes++;
            }

            GameObject refuge = FindRoot(scene, CampRefugeName);
            if (refuge == null)
            {
                refuge = CreateRefuge(square);
                changes++;
            }

            Transform restPoint = refuge.transform.Find(CampRestPointName);
            Transform kipRestPoint = refuge.transform.Find(CampKipRestPointName);

            GameObject spawn = FindRoot(scene, CampSpawnName);
            if (spawn == null)
            {
                spawn = new GameObject(CampSpawnName);
                spawn.transform.position = new Vector3(5f, -1.5f, 0f);
                changes++;
            }

            // March.
            PlayerController march = FindComponent<PlayerController>(scene);
            if (march == null)
            {
                GameObject go = CreateCharacter(characterSprite);
                go.transform.position = restPoint.position;
                march = go.GetComponent<PlayerController>();
                changes++;
            }

            Health marchHealth = EnsureHealthComponent(march.gameObject, playerHealthData, ref changes);
            PlayerMorality morality = march.GetComponent<PlayerMorality>();
            if (morality == null)
            {
                morality = march.gameObject.AddComponent<PlayerMorality>();
                changes++;
            }

            if (march.GetComponent<ScrapCollector>() == null)
            {
                march.gameObject.AddComponent<ScrapCollector>();
                changes++;
            }

            AssignReference(morality, "moralityData", moralityData, ref changes);
            AssignReference(morality, "styleData", styleData, ref changes);
            AssignReference(morality, "session", session, ref changes);
            AssignReference(march, "health", marchHealth, ref changes);
            AssignReference(march, "morality", morality, ref changes);
            AssignReference(march, "mercyData", mercyData, ref changes);
            AssignReference(march, "radianceData", radianceData, ref changes);

            // Kip.
            KipCompanion kip = FindComponent<KipCompanion>(scene);
            if (kip == null)
            {
                kip = CreateKip(circle, kipRestPoint.position);
                changes++;
            }

            AssignKipReferences(kip, kipData, march, ref changes);
            EnsureObjectArrayExact(kip, "threatSources", new UnityEngine.Object[0], ref changes);
            EnsureObjectArrayExact(kip, "scavengeTargets", new UnityEngine.Object[0], ref changes);

            // Fundido, llegada y salida.
            ScreenFadePlaceholder fade = FindComponentByName<ScreenFadePlaceholder>(scene, CampFadeName);
            if (fade == null)
            {
                fade = new GameObject(CampFadeName).AddComponent<ScreenFadePlaceholder>();
                changes++;
            }

            CampArrival arrival = FindComponent<CampArrival>(scene);
            if (arrival == null)
            {
                arrival = new GameObject(CampArrivalName).AddComponent<CampArrival>();
                changes++;
            }

            AssignReference(arrival, "session", session, ref changes);
            AssignReference(arrival, "loopData", loopData, ref changes);
            AssignReference(arrival, "march", march, ref changes);
            AssignReference(arrival, "kip", kip, ref changes);
            AssignReference(arrival, "restPoint", restPoint, ref changes);
            AssignReference(arrival, "kipRestPoint", kipRestPoint, ref changes);
            AssignReference(arrival, "spawnPoint", spawn.transform, ref changes);
            AssignReference(arrival, "fade", fade, ref changes);

            SceneExit exit = FindComponent<SceneExit>(scene);
            if (exit == null)
            {
                exit = CreateSceneExit(CampRaidExitName, new Vector2(8.5f, 0f), square, unlit,
                    new Color(0.35f, 0.55f, 0.35f, 0.7f));
                changes++;
            }

            AssignReference(exit, "loopData", loopData, ref changes);
            AssignReference(exit, "playerBody", march.GetComponent<Rigidbody2D>(), ref changes);
            AssignReference(exit, "session", session, ref changes);
            AssignReference(exit, "fade", fade, ref changes);
            EnsureEnum(exit, "destination", (int)SceneExit.Destination.Raid, ref changes);

            // Hoguera.
            AssignReference(campfire, "moodData", moodData, ref changes);
            AssignReference(campfire, "playerMorality", morality, ref changes);
            AssignReference(campfire, "ambientLight", ambient, ref changes);

            // El panel de depuración de moral ya no vive en Camp (solo en TestLighting); lo retira "Setup HUD".

            EnsureCameraFollow(scene, CampScenePath, ref changes);

            if (!exists)
            {
                if (!EditorSceneManager.SaveScene(scene, CampScenePath))
                {
                    Debug.LogError($"[DevSetup] No se pudo guardar '{CampScenePath}'.");
                    return;
                }
            }
            else if (changes > 0)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene))
                {
                    Debug.LogError($"[DevSetup] No se pudo guardar '{scene.name}'.");
                    return;
                }
            }

            if (EnsureSceneInBuild(CampScenePath))
            {
                changes++;
            }

            Debug.Log($"[DevSetup] Setup Camp Scene: {changes} cambio(s) aplicados.");
        }

        // ------------------------------------------------------------------ Cableado de TestLighting

        /// <summary>Cablea TestLighting con el bucle incursión-campamento (ejecutar tras Setup Morality Test).</summary>
        [MenuItem("DarkFantasyGD/Setup Camp Loop (TestLighting)")]
        public static void SetupCampLoop()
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

            PlayerController player = FindComponent<PlayerController>(scene);
            PlayerMorality morality = FindComponent<PlayerMorality>(scene);
            TestSceneRestarter restarter = FindComponent<TestSceneRestarter>(scene);
            List<TrainingAttacker> attackers = new List<TrainingAttacker>();
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                attackers.AddRange(root.GetComponentsInChildren<TrainingAttacker>(true));
            }

            if (player == null || morality == null || restarter == null || attackers.Count != 1)
            {
                Debug.LogError(
                    "[DevSetup] Hace falta jugador, PlayerMorality, Test_Restarter y un TrainingAttacker " +
                    "(ejecuta antes Setup Enemy/Health/Morality Test).");
                return;
            }

            TrainingAttacker attacker = attackers[0];
            Health marchHealth = player.GetComponent<Health>();

            Sprite square = EnsurePlaceholderSprite(SquareSpritePath, false, 32, ref changes);
            Sprite circle = EnsurePlaceholderSprite(CircleSpritePath, true, 64, ref changes);
            RunSession session = EnsureDataAsset<RunSession>(RunSessionAssetPath, ref changes);
            CampLoopData loopData = EnsureDataAsset<CampLoopData>(CampLoopAssetPath, ref changes);
            KipData kipData = EnsureDataAsset<KipData>(KipAssetPath, ref changes);
            Material unlit = LoadUnlitMaterial();
            if (square == null || circle == null || marchHealth == null)
            {
                Debug.LogError("[DevSetup] Faltan sprites placeholder o Health de March; Setup Camp Loop detenido.");
                return;
            }

            AssignReference(morality, "session", session, ref changes);
            if (player.GetComponent<ScrapCollector>() == null)
            {
                player.gameObject.AddComponent<ScrapCollector>();
                changes++;
            }

            // Chatarra de la incursión.
            List<UnityEngine.Object> pickups = new List<UnityEngine.Object>();
            for (int i = 0; i < RaidScrapPositions.Length; i++)
            {
                string name = RaidScrapPrefix + (i + 1);
                GameObject go = FindRoot(scene, name);
                if (go == null)
                {
                    go = CreateScrapPickup(name, RaidScrapPositions[i], circle);
                    changes++;
                }

                ScrapPickup pickup = go.GetComponent<ScrapPickup>();
                AssignReference(pickup, "session", session, ref changes);
                pickups.Add(pickup);
            }

            // Kip.
            KipCompanion kip = FindComponent<KipCompanion>(scene);
            if (kip == null)
            {
                kip = CreateKip(circle, (Vector2)player.transform.position + new Vector2(1f, -1.5f));
                changes++;
            }

            AssignKipReferences(kip, kipData, player, ref changes);
            EnsureObjectArrayExact(kip, "threatSources", new UnityEngine.Object[] { attacker }, ref changes);
            EnsureObjectArrayExact(kip, "scavengeTargets", pickups.ToArray(), ref changes);

            // Fundido, director y bucle de muerte.
            ScreenFadePlaceholder fade = FindComponentByName<ScreenFadePlaceholder>(scene, RaidFadeName);
            if (fade == null)
            {
                fade = new GameObject(RaidFadeName).AddComponent<ScreenFadePlaceholder>();
                changes++;
            }

            RaidDirector director = FindComponent<RaidDirector>(scene);
            if (director == null)
            {
                director = new GameObject(RaidDirectorName).AddComponent<RaidDirector>();
                changes++;
            }

            AssignReference(director, "session", session, ref changes);
            AssignReference(director, "playerMorality", morality, ref changes);

            RaidDeathLoop deathLoop = FindComponent<RaidDeathLoop>(scene);
            if (deathLoop == null)
            {
                deathLoop = new GameObject(RaidDeathLoopName).AddComponent<RaidDeathLoop>();
                changes++;
            }

            AssignReference(deathLoop, "session", session, ref changes);
            AssignReference(deathLoop, "loopData", loopData, ref changes);
            AssignReference(deathLoop, "marchHealth", marchHealth, ref changes);
            AssignReference(deathLoop, "kip", kip, ref changes);
            AssignReference(deathLoop, "fade", fade, ref changes);
            EnsureVector2(deathLoop, "dragDirection", Vector2.left, ref changes);

            // Salida de vuelta al campamento (a la izquierda, la misma dirección del arrastre).
            SceneExit exit = FindComponentByName<SceneExit>(scene, RaidCampReturnName);
            if (exit == null)
            {
                exit = CreateSceneExit(RaidCampReturnName, new Vector2(-8.5f, 0f), square, unlit,
                    new Color(0.85f, 0.65f, 0.3f, 0.7f));
                changes++;
            }

            AssignReference(exit, "loopData", loopData, ref changes);
            AssignReference(exit, "playerBody", player.GetComponent<Rigidbody2D>(), ref changes);
            AssignReference(exit, "session", session, ref changes);
            AssignReference(exit, "fade", fade, ref changes);
            EnsureEnum(exit, "destination", (int)SceneExit.Destination.Camp, ref changes);

            // La muerte de March la gestiona RaidDeathLoop.
            EnsureBool(restarter, "reloadOnPlayerDeath", false, ref changes);

            if (changes > 0)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene))
                {
                    Debug.LogError($"[DevSetup] No se pudo guardar '{scene.name}'.");
                    return;
                }
            }

            Debug.Log($"[DevSetup] Setup Camp Loop: {changes} cambio(s) aplicados.");
        }

        // ------------------------------------------------------------------ Creación de objetos

        private static void CreateCampCamera()
        {
            GameObject go = new GameObject("Main Camera");
            go.transform.position = new Vector3(0f, 0f, -10f);

            Camera camera = go.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 6f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.02f, 0.03f, 0.06f);

            go.AddComponent<AudioListener>();
            go.AddComponent<UniversalAdditionalCameraData>();
            go.tag = "MainCamera";
        }

        private static Campfire CreateCampfire(Sprite circle, Sprite square, Material unlit)
        {
            GameObject root = new GameObject(CampFireName);
            root.transform.position = Vector3.zero;

            SpriteRenderer embers = CreateSpriteChild(
                root.transform, "Embers", square, new Color(0.8f, 0.4f, 0.2f), new Vector2(0f, -0.1f),
                new Vector3(1.3f, 0.4f, 1f), -10, unlit);
            SpriteRenderer flame = CreateSpriteChild(
                root.transform, "Flame", circle, new Color(1f, 0.7f, 0.3f), new Vector2(0f, 0.35f),
                new Vector3(0.8f, 1f, 1f), 0, unlit);
            SpriteRenderer spark = CreateSpriteChild(
                root.transform, "SparkTemplate", circle, Color.white, new Vector2(0f, 0.5f),
                new Vector3(0.12f, 0.12f, 1f), 5, unlit);
            spark.gameObject.SetActive(false);

            GameObject lightGo = new GameObject("FireLight");
            lightGo.transform.SetParent(root.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 0.3f, 0f);
            Light2D fireLight = lightGo.AddComponent<Light2D>();
            fireLight.lightType = Light2D.LightType.Point;
            fireLight.pointLightInnerRadius = 0.3f;
            fireLight.pointLightOuterRadius = 5f;

            Campfire campfire = root.AddComponent<Campfire>();
            SerializedObject so = new SerializedObject(campfire);
            so.FindProperty("flame").objectReferenceValue = flame;
            so.FindProperty("embers").objectReferenceValue = embers;
            so.FindProperty("fireLight").objectReferenceValue = fireLight;
            so.FindProperty("sparkTemplate").objectReferenceValue = spark;
            so.ApplyModifiedPropertiesWithoutUndo();
            return campfire;
        }

        private static GameObject CreateRefuge(Sprite square)
        {
            GameObject root = new GameObject(CampRefugeName);
            root.transform.position = new Vector3(-5.5f, 1f, 0f);

            // Manta en el suelo y techo inclinado improvisado detrás; sin colliders (no estorban y no hay nada que proteger).
            CreateSpriteChild(root.transform, "Blanket", square, new Color(0.35f, 0.27f, 0.2f),
                Vector2.zero, new Vector3(3.6f, 2.2f, 1f), -1000, null);
            SpriteRenderer roof = CreateSpriteChild(root.transform, "LeanToRoof", square, new Color(0.2f, 0.16f, 0.14f),
                new Vector2(0f, 1.5f), new Vector3(4.2f, 0.6f, 1f), -500, null);
            roof.transform.localRotation = Quaternion.Euler(0f, 0f, -6f);

            GameObject rest = new GameObject(CampRestPointName);
            rest.transform.SetParent(root.transform, false);
            rest.transform.localPosition = new Vector3(-0.6f, -0.1f, 0f);

            GameObject kipRest = new GameObject(CampKipRestPointName);
            kipRest.transform.SetParent(root.transform, false);
            kipRest.transform.localPosition = new Vector3(0.9f, -0.4f, 0f);
            return root;
        }

        private static KipCompanion CreateKip(Sprite circle, Vector2 position)
        {
            GameObject go = new GameObject(KipName);
            go.transform.position = position;
            go.transform.localScale = new Vector3(0.9f, 0.9f, 1f);

            SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = circle;
            renderer.color = new Color(0.8f, 0.65f, 0.4f);
            Material material = LoadSpriteMaterial();
            if (material != null) renderer.sharedMaterial = material;

            Rigidbody2D body = go.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.gravityScale = 0f;

            // Solo un trigger pequeño para recoger chatarra: Kip nunca colisiona.
            CircleCollider2D trigger = go.AddComponent<CircleCollider2D>();
            trigger.isTrigger = true;
            trigger.radius = 0.35f;
            go.AddComponent<ScrapCollector>();

            return go.AddComponent<KipCompanion>();
        }

        private static void AssignKipReferences(KipCompanion kip, KipData data, PlayerController march, ref int changes)
        {
            AssignReference(kip, "data", data, ref changes);
            AssignReference(kip, "march", march, ref changes);
            AssignReference(kip, "visual", kip.GetComponent<SpriteRenderer>(), ref changes);
            AssignReference(kip, "stone", EnsureKipStone(kip, data, ref changes), ref changes);
        }

        /// <summary>
        /// Piedra placeholder de Kip (testigo del Veredicto): hijo "Stone" con el mismo sprite circular que Kip. Su color,
        /// escala y posición las fija KipCompanion en Awake desde KipData; aquí solo se crea con valores iniciales.
        /// </summary>
        private static Transform EnsureKipStone(KipCompanion kip, KipData data, ref int changes)
        {
            Transform stone = kip.transform.Find(KipStoneName);
            if (stone == null)
            {
                GameObject go = new GameObject(KipStoneName);
                go.transform.SetParent(kip.transform, false);
                stone = go.transform;
                changes++;
            }

            SpriteRenderer renderer = stone.GetComponent<SpriteRenderer>();
            if (renderer == null)
            {
                renderer = stone.gameObject.AddComponent<SpriteRenderer>();
                renderer.sprite = kip.GetComponent<SpriteRenderer>().sprite;
                renderer.color = data.StoneColor;
                Material material = LoadSpriteMaterial();
                if (material != null) renderer.sharedMaterial = material;
                stone.localScale = new Vector3(data.StoneScale, data.StoneScale, 1f);
                stone.localPosition = new Vector3(data.StoneRestOffset.x, data.StoneRestOffset.y, 0f);
                changes++;
            }

            return stone;
        }

        private static GameObject CreateScrapPickup(string name, Vector2 position, Sprite circle)
        {
            GameObject go = new GameObject(name);
            go.transform.position = position;
            go.transform.localScale = new Vector3(0.5f, 0.5f, 1f);

            SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = circle;
            renderer.color = new Color(0.8f, 0.7f, 0.3f);
            Material material = LoadSpriteMaterial();
            if (material != null) renderer.sharedMaterial = material;

            CircleCollider2D trigger = go.AddComponent<CircleCollider2D>();
            trigger.isTrigger = true;
            trigger.radius = 0.6f;

            go.AddComponent<ScrapPickup>();
            return go;
        }

        private static SceneExit CreateSceneExit(string name, Vector2 position, Sprite square, Material unlit, Color markerColor)
        {
            GameObject go = new GameObject(name);
            go.transform.position = position;

            BoxCollider2D trigger = go.AddComponent<BoxCollider2D>();
            trigger.isTrigger = true;
            trigger.size = new Vector2(1.2f, 4f);

            CreateSpriteChild(go.transform, "Marker", square, markerColor, Vector2.zero,
                new Vector3(0.4f, 4f, 1f), -900, unlit);
            return go.AddComponent<SceneExit>();
        }

        private static SpriteRenderer CreateSpriteChild(
            Transform parent, string name, Sprite sprite, Color color, Vector2 localPosition,
            Vector3 localScale, int sortingOrder, Material material)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localScale = localScale;

            SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = color;
            renderer.sortingOrder = sortingOrder;
            if (material != null) renderer.sharedMaterial = material;
            return renderer;
        }

        // ------------------------------------------------------------------ Sprites y utilidades

        private static Material LoadUnlitMaterial()
        {
            return AssetDatabase.LoadAssetAtPath<Material>(
                "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat");
        }

        /// <summary>
        /// Genera un PNG blanco (cuadrado o círculo) si no existe. Decisión: sprites propios en
        /// Assets/Art/Placeholders (más limpio que tintar TestCharacter, que ya es el arte de March).
        /// 1 unidad de mundo por sprite, filtro Point.
        /// </summary>
        private static Sprite EnsurePlaceholderSprite(string path, bool circle, int size, ref int changes)
        {
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite != null)
            {
                return sprite;
            }

            EnsureFolder(PlaceholderFolder);

            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float radius = size * 0.5f;
            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - radius;
                    float dy = y + 0.5f - radius;
                    bool inside = !circle || dx * dx + dy * dy <= radius * radius;
                    pixels[y * size + x] = inside ? Color.white : new Color(1f, 1f, 1f, 0f);
                }
            }

            texture.SetPixels(pixels);
            texture.Apply();
            System.IO.File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                Debug.LogError($"[DevSetup] No se pudo importar '{path}'.");
                return null;
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = size;
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();

            changes++;
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static GameObject FindRoot(Scene scene, string name)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == name)
                {
                    return root;
                }
            }

            return null;
        }

        private static T FindComponent<T>(Scene scene) where T : Component
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                T found = root.GetComponentInChildren<T>(true);
                if (found != null)
                {
                    return found;
                }
            }

            return null;
        }

        private static bool HasComponent<T>(Scene scene) where T : Component
        {
            return FindComponent<T>(scene) != null;
        }

        /// <summary>Busca un componente en el objeto raíz con ese nombre (así se distinguen varios del mismo tipo).</summary>
        private static T FindComponentByName<T>(Scene scene, string rootName) where T : Component
        {
            GameObject go = FindRoot(scene, rootName);
            return go != null ? go.GetComponent<T>() : null;
        }

        private static void EnsureObjectArrayExact(
            UnityEngine.Object owner, string property, UnityEngine.Object[] elements, ref int changes)
        {
            SerializedObject so = new SerializedObject(owner);
            SerializedProperty array = so.FindProperty(property);
            bool same = array.arraySize == elements.Length;
            for (int i = 0; same && i < elements.Length; i++)
            {
                same = array.GetArrayElementAtIndex(i).objectReferenceValue == elements[i];
            }

            if (same)
            {
                return;
            }

            array.arraySize = elements.Length;
            for (int i = 0; i < elements.Length; i++)
            {
                array.GetArrayElementAtIndex(i).objectReferenceValue = elements[i];
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            changes++;
        }

        private static void EnsureVector2(UnityEngine.Object owner, string property, Vector2 value, ref int changes)
        {
            SerializedObject so = new SerializedObject(owner);
            SerializedProperty prop = so.FindProperty(property);
            if (prop.vector2Value == value)
            {
                return;
            }

            prop.vector2Value = value;
            so.ApplyModifiedPropertiesWithoutUndo();
            changes++;
        }

        private static void EnsureBool(UnityEngine.Object owner, string property, bool value, ref int changes)
        {
            SerializedObject so = new SerializedObject(owner);
            SerializedProperty prop = so.FindProperty(property);
            if (prop.boolValue == value)
            {
                return;
            }

            prop.boolValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
            changes++;
        }

        private static void EnsureEnum(UnityEngine.Object owner, string property, int index, ref int changes)
        {
            SerializedObject so = new SerializedObject(owner);
            SerializedProperty prop = so.FindProperty(property);
            if (prop.enumValueIndex == index)
            {
                return;
            }

            prop.enumValueIndex = index;
            so.ApplyModifiedPropertiesWithoutUndo();
            changes++;
        }
    }
}
