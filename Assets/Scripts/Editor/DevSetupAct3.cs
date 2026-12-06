using DarkFantasyGD.Camp;
using DarkFantasyGD.Combat;
using DarkFantasyGD.Companion;
using DarkFantasyGD.Core;
using DarkFantasyGD.Morality;
using DarkFantasyGD.Player;
using DarkFantasyGD.Raid;
using DarkFantasyGD.Story;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace DarkFantasyGD.EditorTools
{
    /// <summary>
    /// Parte de DevSetup para el Acto III: assets de datos y las escenas Act3_LastFire, Act3_Tessa, Act3_Boveda y
    /// Act3_Epilogue, más el Act3CampRouter en Camp. Idempotente: la segunda ejecución da "0 cambio(s)".
    /// Todos los visuales son placeholder.
    /// </summary>
    public static partial class DevSetup
    {
        public const string Act3DataAssetPath = StoryDataFolder + "/DefaultAct3.asset";
        public const string Act3MalenHealthAssetPath = StoryDataFolder + "/Act3MalenBossHealth.asset";
        public const string Act3VaultWeightyHealthAssetPath = StoryDataFolder + "/Act3VaultWeightyHealth.asset";
        public const string Act3MalenAttackerAssetPath = CombatDataFolder + "/Act3MalenBossAttacker.asset";
        public const string Act3VaultWeightyAttackerAssetPath = CombatDataFolder + "/Act3VaultWeightyAttacker.asset";

        public const string Act3LastFireScenePath = LevelsFolder + "/Act3_LastFire.unity";
        public const string Act3TessaScenePath = LevelsFolder + "/Act3_Tessa.unity";
        public const string Act3VaultScenePath = LevelsFolder + "/Act3_Boveda.unity";
        public const string Act3EpilogueScenePath = LevelsFolder + "/Act3_Epilogue.unity";

        public const string Act3CampRouterName = "Camp_Act3Router";

        public const string Act3LastFirePrefix = "LastFire_";
        public const string Act3TessaPrefix = "Tessa_";
        public const string Act3VaultPrefix = "Vault_";
        public const string Act3EpiloguePrefix = "Epilogue_";

        // Posiciones (PROPUESTA de maquetación).
        private static readonly Vector2 Act3LastFireMarchStart = new Vector2(-7f, -1f);
        private static readonly Vector2 Act3LastFireExitPosition = new Vector2(8.8f, 0f);
        private static readonly Vector2 Act3LastFireSide = new Vector2(-1.5f, -0.8f);
        private static readonly Vector2 Act3LastFireAcross = new Vector2(1.6f, 0.5f);
        private static readonly Vector2 Act3LastFireApart = new Vector2(2.8f, 2.8f);
        private static readonly Vector2 Act3LastFireLeave = new Vector2(-13f, 3f);

        private static readonly Vector2 Act3TessaStart = new Vector2(-7f, -1f);

        private static readonly Vector2[] Act3TessaBeatPositions =
        {
            new Vector2(-2.5f, 2.8f),
            new Vector2(2.5f, -2.5f),
            new Vector2(7f, 1.5f)
        };

        private static readonly Vector2 Act3VaultMarchStart = new Vector2(-8f, -1f);
        private static readonly Vector2 Act3VaultGatePosition = new Vector2(1.5f, 0f);
        private static readonly Vector2 Act3VaultArenaEntry = new Vector2(2.8f, 0f);
        private static readonly Vector2 Act3VaultMalenPosition = new Vector2(7f, 0f);
        private static readonly Vector2 Act3VaultKipLeave = new Vector2(-13f, 0f);

        private static readonly Vector2[] Act3VaultCommonPositions =
        {
            new Vector2(-4f, 3f),
            new Vector2(-3.5f, -3f),
            new Vector2(-0.5f, 2.5f),
            new Vector2(-0.5f, -2.5f)
        };

        private static readonly Vector2[] Act3VaultWeightyPositions =
        {
            new Vector2(-2.5f, 2f),
            new Vector2(-2.5f, -2f)
        };

        private static readonly Vector2 Act3EpilogueMarchStart = new Vector2(-6f, -1f);
        private static readonly Vector2 Act3EpilogueSide = new Vector2(-1.5f, -0.9f);
        private static readonly Vector2 Act3EpilogueAcross = new Vector2(1.6f, 0.3f);
        private static readonly Vector2 Act3EpilogueMalenPosition = new Vector2(5.5f, -3f);

        /// <summary>Recursos y datos comunes de una escena del Acto III.</summary>
        private sealed class Act3SceneKit
        {
            public Scene Scene;
            public bool Existed;
            public int Before;
            public string Prefix;
            public Sprite Square;
            public Sprite Circle;
            public Sprite Character;
            public Material Unlit;
            public Material Lit;
            public RunSession Session;
            public CampLoopData LoopData;
            public KipData KipData;
            public Act1Data Act1Data;
            public Act3Data Data;
        }

        // ------------------------------------------------------------------ Menú principal

        /// <summary>Crea o completa los assets y las cuatro escenas del Acto III y las añade al final de Build Settings.</summary>
        [MenuItem("DarkFantasyGD/Setup Act3")]
        public static void SetupAct3()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                Debug.Log("[DevSetup] Operación cancelada: hay escenas sin guardar.");
                return;
            }

            if (!System.IO.File.Exists(CampScenePath))
            {
                Debug.LogError("[DevSetup] Falta la escena Camp: ejecuta Setup Camp Scene antes de Setup Act3.");
                return;
            }

            int changes = 0;

            EnsureDataAsset<Act3Data>(Act3DataAssetPath, ref changes);
            TrainingAttackerData commonData = EnsureDefaultTrainingAttackerData();
            EnsureAct3AttackerData(Act3MalenAttackerAssetPath, commonData, 3.2f, 14f, 1.8f, 0.6f, 55f, 0.5f, 12f, 1f, 1.8f,
                ref changes);
            EnsureAct3AttackerData(Act3VaultWeightyAttackerAssetPath, commonData, 1.8f, 9f, 1.7f, 0.4f, 50f, 0.95f, 14f,
                1.6f, 1.2f, ref changes);
            EnsureHealthData(Act3MalenHealthAssetPath, 210f, 0.25f, 4f, 0.08f, ref changes);
            EnsureHealthData(Act3VaultWeightyHealthAssetPath, 90f, 0.25f, 6f, 0.1f, ref changes);

            if (!SetupAct3LastFireScene(ref changes)
                || !SetupAct3TessaScene(ref changes)
                || !SetupAct3VaultScene(ref changes)
                || !SetupAct3EpilogueScene(ref changes)
                || !SetupAct3Camp(ref changes))
            {
                return;
            }

            // Al final de Build Settings, en este orden y sin mover índices existentes.
            if (EnsureSceneInBuild(Act3LastFireScenePath)) changes++;
            if (EnsureSceneInBuild(Act3TessaScenePath)) changes++;
            if (EnsureSceneInBuild(Act3VaultScenePath)) changes++;
            if (EnsureSceneInBuild(Act3EpilogueScenePath)) changes++;

            AssetDatabase.SaveAssets();
            Debug.Log($"[DevSetup] Setup Act3: {changes} cambio(s) aplicados.");
        }

        // ------------------------------------------------------------------ Utilidades

        /// <summary>Crea (solo si falta) un TrainingAttackerData con peso copiando al común y fijando sus valores.</summary>
        private static TrainingAttackerData EnsureAct3AttackerData(
            string path, TrainingAttackerData source, float moveSpeed, float detectRange, float attackRange, float reachBonus,
            float halfAngle, float telegraph, float damage, float cooldown, float stunOnParry, ref int changes)
        {
            TrainingAttackerData asset = AssetDatabase.LoadAssetAtPath<TrainingAttackerData>(path);
            if (asset != null)
            {
                return asset;
            }

            EnsureFolder(System.IO.Path.GetDirectoryName(path).Replace('\\', '/'));
            asset = ScriptableObject.CreateInstance<TrainingAttackerData>();
            EditorUtility.CopySerialized(source, asset);
            asset.SetWeight(EnemyWeight.Weighty);

            SerializedObject so = new SerializedObject(asset);
            so.FindProperty("moveSpeed").floatValue = moveSpeed;
            so.FindProperty("detectRange").floatValue = detectRange;
            so.FindProperty("attackRange").floatValue = attackRange;
            so.FindProperty("strikeReachBonus").floatValue = reachBonus;
            so.FindProperty("attackHalfAngle").floatValue = halfAngle;
            so.FindProperty("telegraphDuration").floatValue = telegraph;
            so.FindProperty("damage").floatValue = damage;
            so.FindProperty("attackCooldown").floatValue = cooldown;
            so.FindProperty("stunOnParry").floatValue = stunOnParry;
            so.ApplyModifiedPropertiesWithoutUndo();

            AssetDatabase.CreateAsset(asset, path);
            AssetDatabase.SaveAssets();
            changes++;
            return asset;
        }

        /// <summary>Abre o crea la escena, la dota de cámara y recursos comunes. Devuelve false si falta algo.</summary>
        private static bool BeginAct3Scene(string path, string prefix, Color background, out Act3SceneKit kit, ref int changes)
        {
            kit = null;
            if (!OpenOrCreateStoryScene(path, out Scene scene, out bool existed, ref changes))
            {
                return false;
            }

            kit = new Act3SceneKit { Scene = scene, Existed = existed, Before = changes, Prefix = prefix };
            kit.Square = EnsurePlaceholderSprite(SquareSpritePath, false, 32, ref changes);
            kit.Circle = EnsurePlaceholderSprite(CircleSpritePath, true, 64, ref changes);
            kit.Character = EnsureCharacterSprite();
            if (kit.Square == null || kit.Circle == null || kit.Character == null)
            {
                Debug.LogError("[DevSetup] Faltan sprites placeholder; Setup Act3 detenido.");
                return false;
            }

            kit.Session = EnsureDataAsset<RunSession>(RunSessionAssetPath, ref changes);
            kit.LoopData = EnsureDataAsset<CampLoopData>(CampLoopAssetPath, ref changes);
            kit.KipData = EnsureDataAsset<KipData>(KipAssetPath, ref changes);
            kit.Act1Data = EnsureDataAsset<Act1Data>(Act1DataAssetPath, ref changes);
            kit.Data = EnsureDataAsset<Act3Data>(Act3DataAssetPath, ref changes);
            kit.Unlit = LoadUnlitMaterial();
            kit.Lit = LoadSpriteMaterial();

            if (!HasComponent<Camera>(scene))
            {
                CreateCampCamera();
                FindComponent<Camera>(scene).backgroundColor = background;
                changes++;
            }

            return true;
        }

        /// <summary>
        /// Kip con KipCompanion y Act3KipActor. Si followsMarch es false el KipCompanion queda desactivado
        /// (Kip se queda donde lo coloca el director).
        /// </summary>
        private static Act3KipActor EnsureAct3Kip(
            Act3SceneKit kit, PlayerController march, Vector2 position, bool followsMarch, out KipCompanion companion,
            ref int changes)
        {
            companion = FindComponent<KipCompanion>(kit.Scene);
            if (companion == null)
            {
                companion = CreateKip(kit.Circle, position);
                changes++;
            }

            AssignKipReferences(companion, kit.KipData, march, ref changes);

            Act3KipActor actor = companion.GetComponent<Act3KipActor>();
            if (actor == null)
            {
                actor = companion.gameObject.AddComponent<Act3KipActor>();
                changes++;
            }

            AssignReference(actor, "visual", companion.transform, ref changes);
            AssignReference(actor, "companion", companion, ref changes);

            if (!followsMarch && companion.enabled)
            {
                companion.enabled = false;
                EditorUtility.SetDirty(companion);
                changes++;
            }

            return actor;
        }

        private static void EnsureAct3Tint(SpriteRenderer renderer, Color tint, ref int changes)
        {
            if (renderer.color == tint)
            {
                return;
            }

            renderer.color = tint;
            EditorUtility.SetDirty(renderer);
            changes++;
        }

        /// <summary>Crea (solo si falta) un objeto raíz con un SpriteRenderer. Devuelve el objeto.</summary>
        private static GameObject EnsureAct3SpriteRoot(
            Scene scene, string name, Vector2 position, Sprite sprite, Color color, Vector3 scale, int sortingOrder,
            Material material, ref int changes)
        {
            GameObject go = FindRoot(scene, name);
            if (go == null)
            {
                SpriteRenderer renderer = CreateSpriteChild(null, name, sprite, color, position, scale, sortingOrder, material);
                go = renderer.gameObject;
                changes++;
            }

            return go;
        }

        // ------------------------------------------------------------------ Act3_LastFire

        private static bool SetupAct3LastFireScene(ref int changes)
        {
            if (!BeginAct3Scene(Act3LastFireScenePath, Act3LastFirePrefix, new Color(0.03f, 0.03f, 0.07f),
                    out Act3SceneKit kit, ref changes))
            {
                return false;
            }

            Scene scene = kit.Scene;
            string p = kit.Prefix;

            EnsureGlobalLight(scene, p + "SceneLight", new Color(0.45f, 0.5f, 0.7f), 0.5f, ref changes);
            EnsureGround(scene, p + "Ground", kit.Square, kit.Lit, new Color(0.12f, 0.1f, 0.14f), ref changes);
            EnsureStoryBounds(scene, p + "Bounds", ref changes);

            PlayerController march = EnsureStoryMarch(scene, Act3LastFireMarchStart, kit.Character, true, false, false, false,
                ref changes);
            PlayerMorality morality = march.GetComponent<PlayerMorality>();
            Health marchHealth = march.GetComponent<Health>();

            // Último fuego: el mismo Campfire del campamento con su mood según la moral de March.
            CampfireMoodData moodData = EnsureDataAsset<CampfireMoodData>(CampfireMoodAssetPath, ref changes);
            Campfire fire = FindComponent<Campfire>(scene);
            if (fire == null)
            {
                fire = CreateCampfire(kit.Circle, kit.Square, kit.Unlit);
                fire.gameObject.name = p + "Fire";
                fire.transform.position = Vector3.zero;
                changes++;
            }

            AssignReference(fire, "moodData", moodData, ref changes);
            AssignReference(fire, "playerMorality", morality, ref changes);

            Act3KipActor kip = EnsureAct3Kip(kit, march, Act3LastFireApart, false, out KipCompanion companion, ref changes);

            Transform side = EnsureMarker(scene, p + "KipSide", Act3LastFireSide, ref changes);
            Transform across = EnsureMarker(scene, p + "KipAcross", Act3LastFireAcross, ref changes);
            Transform apart = EnsureMarker(scene, p + "KipApart", Act3LastFireApart, ref changes);
            Transform leave = EnsureMarker(scene, p + "KipLeave", Act3LastFireLeave, ref changes);

            ScreenFadePlaceholder fade = EnsureAct2Fade(scene, p + "Fade", ref changes);
            ClosingSubtitle subtitle = EnsureAct2Subtitle(scene, p + "Subtitle", false, 26, ref changes);

            // Descenso al cráter: trigger pequeño (0.9 u) para que "callar" (2.2 u) ocurra antes de cruzarlo.
            SceneExit exit = FindComponentByName<SceneExit>(scene, p + "CraterExit");
            if (exit == null)
            {
                exit = CreateSceneExit(p + "CraterExit", Act3LastFireExitPosition, kit.Square, kit.Unlit,
                    new Color(0.05f, 0.04f, 0.08f, 0.9f));
                exit.GetComponent<BoxCollider2D>().size = new Vector2(0.9f, 0.9f);
                exit.transform.Find("Marker").localScale = new Vector3(0.9f, 0.9f, 1f);
                changes++;
            }

            AssignReference(exit, "loopData", kit.LoopData, ref changes);
            AssignReference(exit, "playerBody", march.GetComponent<Rigidbody2D>(), ref changes);
            AssignReference(exit, "session", null, ref changes);
            AssignReference(exit, "fade", fade, ref changes);
            EnsureEnum(exit, "destination", (int)SceneExit.Destination.Camp, ref changes);

            LastFireDirectorWiring(scene, kit, march, marchHealth, morality, kip, side, across, apart, leave, exit, subtitle,
                ref changes);

            EnsureAct2CameraFollow(scene, p + "Bounds", null, ref changes);
            return SaveStoryScene(scene, Act3LastFireScenePath, kit.Existed, kit.Before, changes);
        }

        private static void LastFireDirectorWiring(
            Scene scene, Act3SceneKit kit, PlayerController march, Health marchHealth, PlayerMorality morality,
            Act3KipActor kip, Transform side, Transform across, Transform apart, Transform leave, SceneExit exit,
            ClosingSubtitle subtitle, ref int changes)
        {
            Act3LastFireDirector director = FindComponent<Act3LastFireDirector>(scene);
            if (director == null)
            {
                director = new GameObject(kit.Prefix + "Director").AddComponent<Act3LastFireDirector>();
                changes++;
            }

            AssignReference(director, "session", kit.Session, ref changes);
            AssignReference(director, "data", kit.Data, ref changes);
            AssignReference(director, "march", march, ref changes);
            AssignReference(director, "marchHealth", marchHealth, ref changes);
            AssignReference(director, "morality", morality, ref changes);
            AssignReference(director, "kip", kip, ref changes);
            AssignReference(director, "kipSideMarker", side, ref changes);
            AssignReference(director, "kipAcrossMarker", across, ref changes);
            AssignReference(director, "kipApartMarker", apart, ref changes);
            AssignReference(director, "kipLeaveMarker", leave, ref changes);
            AssignReference(director, "exit", exit, ref changes);
            AssignReference(director, "subtitle", subtitle, ref changes);
        }

        // ------------------------------------------------------------------ Act3_Tessa

        private static bool SetupAct3TessaScene(ref int changes)
        {
            if (!BeginAct3Scene(Act3TessaScenePath, Act3TessaPrefix, new Color(0.5f, 0.62f, 0.45f),
                    out Act3SceneKit kit, ref changes))
            {
                return false;
            }

            Scene scene = kit.Scene;
            string p = kit.Prefix;

            EnsureGlobalLight(scene, p + "SceneLight", kit.Data.TessaLightColor, kit.Data.TessaLightIntensity, ref changes);
            Light2D sceneLight = FindComponentByName<Light2D>(scene, p + "SceneLight");
            EnsureGround(scene, p + "Ground", kit.Square, kit.Lit, new Color(0.62f, 0.75f, 0.5f), ref changes);
            EnsureStoryBounds(scene, p + "Bounds", ref changes);

            // Tessa: mismo PlayerController y datos que March, SIN moral, piedad, chatarra ni Resplandor.
            PlayerController tessa = EnsureStoryMarch(scene, Act3TessaStart, kit.Character, false, false, false, false,
                ref changes);
            if (tessa.gameObject.name != p + "Tessa")
            {
                tessa.gameObject.name = p + "Tessa";
                changes++;
            }

            SpriteRenderer tessaRenderer = tessa.GetComponent<SpriteRenderer>();
            EnsureAct3Tint(tessaRenderer, new Color(1f, 0.95f, 0.8f), ref changes);
            PaleMarks tessaMarks = EnsurePaleMarks(tessa.gameObject, tessa.transform, tessaRenderer, kit.Circle, kit.Unlit,
                kit.Act1Data, 0.35f, ref changes);

            // Tres días: brotes, pañuelo y March dormido. El director enciende un punto cada vez.
            GameObject beat1 = EnsureAct3SpriteRoot(scene, p + "Beat_1", Act3TessaBeatPositions[0], kit.Circle,
                new Color(0.3f, 0.7f, 0.3f), new Vector3(0.6f, 0.6f, 1f), -1800, kit.Lit, ref changes);
            GameObject beat2 = EnsureAct3SpriteRoot(scene, p + "Beat_2", Act3TessaBeatPositions[1], kit.Square,
                new Color(0.96f, 0.93f, 0.86f), new Vector3(0.6f, 0.5f, 1f), -1800, kit.Lit, ref changes);
            GameObject beat3 = FindRoot(scene, p + "Beat_3");
            if (beat3 == null)
            {
                beat3 = EnsureAct3SpriteRoot(scene, p + "Beat_3", Act3TessaBeatPositions[2], kit.Character,
                    new Color(0.55f, 0.55f, 0.7f), new Vector3(2f, 2f, 1f), -1800, kit.Lit, ref changes);
                beat3.transform.rotation = Quaternion.Euler(0f, 0f, 90f);
            }

            ClosingSubtitle subtitle = EnsureAct2Subtitle(scene, p + "Subtitle", false, 26, ref changes);
            ScreenFadePlaceholder fade = EnsureAct2Fade(scene, p + "Fade", ref changes);

            Act3TessaDirector director = FindComponent<Act3TessaDirector>(scene);
            if (director == null)
            {
                director = new GameObject(p + "Director").AddComponent<Act3TessaDirector>();
                changes++;
            }

            AssignReference(director, "session", kit.Session, ref changes);
            AssignReference(director, "data", kit.Data, ref changes);
            AssignReference(director, "loopData", kit.LoopData, ref changes);
            AssignReference(director, "tessa", tessa, ref changes);
            AssignReference(director, "tessaMarks", tessaMarks, ref changes);
            EnsureObjectArrayExact(director, "beatPoints",
                new UnityEngine.Object[] { beat1.transform, beat2.transform, beat3.transform }, ref changes);
            AssignReference(director, "subtitle", subtitle, ref changes);
            AssignReference(director, "fade", fade, ref changes);
            AssignReference(director, "sceneLight", sceneLight, ref changes);

            EnsureAct2CameraFollow(scene, p + "Bounds", null, ref changes);
            return SaveStoryScene(scene, Act3TessaScenePath, kit.Existed, kit.Before, changes);
        }

        // ------------------------------------------------------------------ Act3_Boveda

        private static bool SetupAct3VaultScene(ref int changes)
        {
            if (!BeginAct3Scene(Act3VaultScenePath, Act3VaultPrefix, new Color(0.08f, 0.09f, 0.14f),
                    out Act3SceneKit kit, ref changes))
            {
                return false;
            }

            Scene scene = kit.Scene;
            string p = kit.Prefix;

            MoralityData moralityData = EnsureDataAsset<MoralityData>(MoralityDataFolder + "/DefaultMorality.asset", ref changes);
            TrainingAttackerData commonData = EnsureDefaultTrainingAttackerData();
            TrainingAttackerData weightyData = AssetDatabase.LoadAssetAtPath<TrainingAttackerData>(Act3VaultWeightyAttackerAssetPath);
            TrainingAttackerData malenData = AssetDatabase.LoadAssetAtPath<TrainingAttackerData>(Act3MalenAttackerAssetPath);
            HealthData commonHealth = EnsureHealthData(Act1CommonHealthAssetPath, 40f, 0.25f, 6f, 0.1f, ref changes);
            HealthData weightyHealth = AssetDatabase.LoadAssetAtPath<HealthData>(Act3VaultWeightyHealthAssetPath);
            HealthData malenHealthData = AssetDatabase.LoadAssetAtPath<HealthData>(Act3MalenHealthAssetPath);
            if (weightyData == null || malenData == null || weightyHealth == null || malenHealthData == null)
            {
                Debug.LogError("[DevSetup] Faltan los assets de combate del Acto III; Setup Act3 detenido.");
                return false;
            }

            EnsureGlobalLight(scene, p + "ZoneLight", kit.Data.VaultLightColor, kit.Data.VaultLightIntensity, ref changes);
            Light2D zoneLight = FindComponentByName<Light2D>(scene, p + "ZoneLight");
            EnsureGround(scene, p + "Ground", kit.Square, kit.Lit, new Color(0.18f, 0.19f, 0.26f), ref changes);
            EnsureStoryBounds(scene, p + "Bounds", ref changes);

            PlayerController march = EnsureStoryMarch(scene, Act3VaultMarchStart, kit.Character, true, true, true, true,
                ref changes);
            PlayerMorality morality = march.GetComponent<PlayerMorality>();
            Health marchHealth = march.GetComponent<Health>();

            Color barColor = new Color(0.85f, 0.15f, 0.15f);

            // Comunes de la incursión.
            TrainingAttacker[] commons = new TrainingAttacker[Act3VaultCommonPositions.Length];
            for (int i = 0; i < commons.Length; i++)
            {
                commons[i] = EnsureAct1Enemy(scene, p + "CommonEnemy_" + (i + 1), Act3VaultCommonPositions[i], kit.Character,
                    new Color(0.5f, 0.55f, 0.75f), commonData, commonHealth, march.transform, barColor, ref changes);
            }

            // Enemigos con peso (activos al guardar; el director los oculta en Start y los activa después).
            TrainingAttacker[] weighties = new TrainingAttacker[Act3VaultWeightyPositions.Length];
            for (int i = 0; i < weighties.Length; i++)
            {
                weighties[i] = EnsureAct3Weighty(kit, p + "WeightyEnemy_" + (i + 1), Act3VaultWeightyPositions[i],
                    new Color(0.7f, 0.72f, 0.9f), weightyData, weightyHealth, march.transform, barColor, ref changes);
                EnsureActive(weighties[i].gameObject, true, ref changes);
            }

            // Arena: puerta sólida que separa la incursión del duelo y punto de entrada tras ella.
            GameObject gate = FindRoot(scene, p + "ArenaGate");
            if (gate == null)
            {
                gate = new GameObject(p + "ArenaGate");
                gate.transform.position = Act3VaultGatePosition;
                CreateSpriteChild(gate.transform, "Slab", kit.Square, new Color(0.3f, 0.32f, 0.42f), Vector2.zero,
                    new Vector3(0.8f, 12f, 1f), -800, kit.Lit);
                BoxCollider2D gateCollider = gate.AddComponent<BoxCollider2D>();
                gateCollider.size = new Vector2(0.8f, 12f);
                changes++;
            }

            EnsureActive(gate, true, ref changes);
            Transform arenaEntry = EnsureMarker(scene, p + "ArenaEntry", Act3VaultArenaEntry, ref changes);
            Transform kipLeave = EnsureMarker(scene, p + "KipLeave", Act3VaultKipLeave, ref changes);

            // Malen, jefe: inactivo hasta que el director lo activa.
            TrainingAttacker malen = EnsureAct3Weighty(kit, p + "Malen", Act3VaultMalenPosition,
                new Color(0.95f, 0.62f, 0.55f), malenData, malenHealthData, march.transform, new Color(0.9f, 0.3f, 0.2f),
                ref changes);
            Act3MalenBoss boss = malen.GetComponent<Act3MalenBoss>();
            if (boss == null)
            {
                boss = malen.gameObject.AddComponent<Act3MalenBoss>();
                changes++;
            }

            AssignReference(boss, "data", kit.Data, ref changes);
            AssignReference(boss, "attacker", malen, ref changes);
            AssignReference(boss, "target", march.transform, ref changes);
            AssignReference(boss, "visual", malen.transform.Find(ActorVisualName).GetComponent<SpriteRenderer>(), ref changes);
            EnsureActive(malen.gameObject, false, ref changes);

            // Kip sigue a March durante la incursión.
            Act3KipActor kip = EnsureAct3Kip(kit, march, Act3VaultMarchStart + new Vector2(-1f, -1.5f), true,
                out KipCompanion companion, ref changes);
            UnityEngine.Object[] threats = new UnityEngine.Object[commons.Length + weighties.Length];
            for (int i = 0; i < commons.Length; i++) threats[i] = commons[i];
            for (int i = 0; i < weighties.Length; i++) threats[commons.Length + i] = weighties[i];
            EnsureObjectArrayExact(companion, "threatSources", threats, ref changes);
            EnsureObjectArrayExact(companion, "scavengeTargets", new UnityEngine.Object[0], ref changes);
            EnsureObjectArrayExact(companion, "pointTargets",
                new UnityEngine.Object[] { weighties[0].transform, weighties[1].transform, arenaEntry }, ref changes);

            ScreenFadePlaceholder fade = EnsureAct2Fade(scene, p + "Fade", ref changes);
            ClosingSubtitle nameSubtitle = EnsureAct2Subtitle(scene, p + "NameSubtitle", true, 34, ref changes);
            ClosingSubtitle lineSubtitle = EnsureAct2Subtitle(scene, p + "LineSubtitle", false, 26, ref changes);

            // Cámara lenta de 1 s para los dos enemigos con peso y Malen.
            WeightyMercySlowMotion slowMotion = FindComponent<WeightyMercySlowMotion>(scene);
            if (slowMotion == null)
            {
                slowMotion = new GameObject(p + "SlowMotion").AddComponent<WeightyMercySlowMotion>();
                changes++;
            }

            AssignReference(slowMotion, "data", moralityData, ref changes);
            EnsureObjectArrayExact(slowMotion, "targets",
                new UnityEngine.Object[] { weighties[0], weighties[1], malen }, ref changes);

            // Muerte de March: igual que en las incursiones del Acto II (Kip lo arrastra y vuelve al campamento).
            RaidDeathLoop deathLoop = FindComponent<RaidDeathLoop>(scene);
            if (deathLoop == null)
            {
                deathLoop = new GameObject(p + "DeathLoop").AddComponent<RaidDeathLoop>();
                changes++;
            }

            AssignReference(deathLoop, "session", kit.Session, ref changes);
            AssignReference(deathLoop, "loopData", kit.LoopData, ref changes);
            AssignReference(deathLoop, "marchHealth", marchHealth, ref changes);
            AssignReference(deathLoop, "kip", companion, ref changes);
            AssignReference(deathLoop, "fade", fade, ref changes);
            EnsureVector2(deathLoop, "dragDirection", Vector2.left, ref changes);

            // Director.
            Act3VaultDirector director = FindComponent<Act3VaultDirector>(scene);
            if (director == null)
            {
                director = new GameObject(p + "Director").AddComponent<Act3VaultDirector>();
                changes++;
            }

            AssignReference(director, "session", kit.Session, ref changes);
            AssignReference(director, "data", kit.Data, ref changes);
            AssignReference(director, "loopData", kit.LoopData, ref changes);
            AssignReference(director, "playerMorality", morality, ref changes);
            AssignReference(director, "march", march, ref changes);
            AssignReference(director, "marchHealth", marchHealth, ref changes);
            EnsureObjectArrayExact(director, "commonEnemies", ToObjectArray(commons), ref changes);
            EnsureObjectArrayExact(director, "weightyEnemies", ToObjectArray(weighties), ref changes);
            AssignReference(director, "arenaGate", gate, ref changes);
            AssignReference(director, "arenaEntryPoint", arenaEntry, ref changes);
            EnsureFloat(director, "arenaEntryRadius", 1.5f, ref changes);
            AssignReference(director, "malen", malen, ref changes);
            AssignReference(director, "malenBoss", boss, ref changes);
            AssignReference(director, "kip", kip, ref changes);
            AssignReference(director, "kipLeaveMarker", kipLeave, ref changes);
            AssignReference(director, "nameSubtitle", nameSubtitle, ref changes);
            AssignReference(director, "lineSubtitle", lineSubtitle, ref changes);
            AssignReference(director, "fade", fade, ref changes);
            AssignReference(director, "zoneLight", zoneLight, ref changes);

            // Avisos mínimos de rematar/perdonar, uno por enemigo con peso (MercyHint no admite duplicados por objeto).
            TrainingAttacker[] hinted = { weighties[0], weighties[1], malen };
            for (int i = 0; i < hinted.Length; i++)
            {
                GameObject hintGo = FindRoot(scene, p + "MercyHint_" + (i + 1));
                if (hintGo == null)
                {
                    hintGo = new GameObject(p + "MercyHint_" + (i + 1));
                    hintGo.AddComponent<MercyHint>();
                    changes++;
                }

                MercyHint hint = hintGo.GetComponent<MercyHint>();
                AssignReference(hint, "data", kit.Act1Data, ref changes);
                AssignReference(hint, "attacker", hinted[i], ref changes);
            }

            EnsureAct2CameraFollow(scene, p + "Bounds", kip.transform, ref changes);
            return SaveStoryScene(scene, Act3VaultScenePath, kit.Existed, kit.Before, changes);
        }

        /// <summary>Enemigo con peso (o jefe) con marcas pálidas y postura de súplica.</summary>
        private static TrainingAttacker EnsureAct3Weighty(
            Act3SceneKit kit, string name, Vector2 position, Color color, TrainingAttackerData attackerData,
            HealthData healthData, Transform target, Color barColor, ref int changes)
        {
            TrainingAttacker enemy = EnsureAct1Enemy(kit.Scene, name, position, kit.Character, color, attackerData, healthData,
                target, barColor, ref changes);
            Transform visual = enemy.transform.Find(ActorVisualName);
            SpriteRenderer renderer = visual.GetComponent<SpriteRenderer>();
            EnsurePaleMarks(enemy.gameObject, visual, renderer, kit.Circle, kit.Unlit, kit.Act1Data, 1f, ref changes);
            EnsureBeggingVisual(enemy.gameObject, kit.Act1Data, visual, enemy, ref changes);
            return enemy;
        }

        // ------------------------------------------------------------------ Act3_Epilogue

        private static bool SetupAct3EpilogueScene(ref int changes)
        {
            if (!BeginAct3Scene(Act3EpilogueScenePath, Act3EpiloguePrefix, new Color(0.04f, 0.04f, 0.08f),
                    out Act3SceneKit kit, ref changes))
            {
                return false;
            }

            Scene scene = kit.Scene;
            string p = kit.Prefix;

            EnsureGlobalLight(scene, p + "SceneLight", new Color(0.5f, 0.55f, 0.7f), 0.5f, ref changes);
            EnsureGround(scene, p + "Ground", kit.Square, kit.Lit, new Color(0.17f, 0.15f, 0.15f), ref changes);
            EnsureStoryBounds(scene, p + "Bounds", ref changes);

            PlayerController march = EnsureStoryMarch(scene, Act3EpilogueMarchStart, kit.Character, true, false, false, false,
                ref changes);
            PlayerMorality morality = march.GetComponent<PlayerMorality>();

            // Fuego central con tres variantes hijas y su luz.
            GameObject fireRoot = FindRoot(scene, p + "Fire");
            if (fireRoot == null)
            {
                fireRoot = new GameObject(p + "Fire");
                fireRoot.transform.position = Vector3.zero;

                GameObject warm = new GameObject("FireWarm");
                warm.transform.SetParent(fireRoot.transform, false);
                CreateSpriteChild(warm.transform, "Embers", kit.Square, new Color(0.8f, 0.4f, 0.2f), new Vector2(0f, -0.1f),
                    new Vector3(1.3f, 0.4f, 1f), -10, kit.Unlit);
                CreateSpriteChild(warm.transform, "Flame", kit.Circle, new Color(1f, 0.7f, 0.3f), new Vector2(0f, 0.35f),
                    new Vector3(0.8f, 1f, 1f), 0, kit.Unlit);

                GameObject austere = new GameObject("FireAustere");
                austere.transform.SetParent(fireRoot.transform, false);
                CreateSpriteChild(austere.transform, "Embers", kit.Square, new Color(0.55f, 0.35f, 0.25f), new Vector2(0f, -0.1f),
                    new Vector3(1f, 0.3f, 1f), -10, kit.Unlit);
                CreateSpriteChild(austere.transform, "Flame", kit.Circle, new Color(0.9f, 0.55f, 0.3f), new Vector2(0f, 0.2f),
                    new Vector3(0.4f, 0.5f, 1f), 0, kit.Unlit);
                austere.SetActive(false);

                GameObject dead = new GameObject("FireDead");
                dead.transform.SetParent(fireRoot.transform, false);
                CreateSpriteChild(dead.transform, "Embers", kit.Square, new Color(0.25f, 0.25f, 0.27f), new Vector2(0f, -0.1f),
                    new Vector3(1.2f, 0.35f, 1f), -10, kit.Lit);
                CreateSpriteChild(dead.transform, "Ash", kit.Circle, new Color(0.4f, 0.4f, 0.42f), new Vector2(0f, -0.05f),
                    new Vector3(0.7f, 0.3f, 1f), -9, kit.Lit);
                dead.SetActive(false);

                GameObject lightGo = new GameObject("FireLight");
                lightGo.transform.SetParent(fireRoot.transform, false);
                lightGo.transform.localPosition = new Vector3(0f, 0.3f, 0f);
                Light2D fireLight = lightGo.AddComponent<Light2D>();
                fireLight.lightType = Light2D.LightType.Point;
                fireLight.color = new Color(1f, 0.7f, 0.35f);
                fireLight.pointLightInnerRadius = 0.3f;
                fireLight.pointLightOuterRadius = 5f;
                fireLight.intensity = kit.Data.FireLightWarmIntensity;
                changes++;
            }

            GameObject fireWarm = fireRoot.transform.Find("FireWarm").gameObject;
            GameObject fireAustere = fireRoot.transform.Find("FireAustere").gameObject;
            GameObject fireDead = fireRoot.transform.Find("FireDead").gameObject;
            Light2D fireLightRef = fireRoot.transform.Find("FireLight").GetComponent<Light2D>();

            // Elementos de estado, todos desactivados al guardar (el director activa los que tocan).
            GameObject sprouts = EnsureAct3ScatterRoot(scene, p + "Sprouts", kit.Circle, kit.Lit, new Color(0.35f, 0.75f, 0.35f),
                new Vector3(0.35f, 0.35f, 1f), new[]
                {
                    new Vector2(-2.2f, 1.2f), new Vector2(-1.2f, 2.0f), new Vector2(0.6f, 2.3f), new Vector2(2.1f, 1.4f),
                    new Vector2(2.4f, -1.2f), new Vector2(0.8f, -2.2f), new Vector2(-1.4f, -2.1f), new Vector2(-2.5f, -0.6f)
                }, ref changes);
            GameObject whiteAsh = EnsureAct3ScatterRoot(scene, p + "WhiteAsh", kit.Circle, kit.Lit, new Color(0.95f, 0.95f, 0.97f),
                new Vector3(0.5f, 0.3f, 1f), new[]
                {
                    new Vector2(-1.4f, 0.5f), new Vector2(1.3f, 0.7f), new Vector2(0.2f, -1.2f), new Vector2(-0.4f, 1.4f),
                    new Vector2(1.6f, -0.6f)
                }, ref changes);
            GameObject scattered = EnsureAct3ScatterRoot(scene, p + "ScatteredFire", kit.Circle, kit.Unlit,
                new Color(0.85f, 0.4f, 0.2f), new Vector3(0.18f, 0.18f, 1f), new[]
                {
                    new Vector2(-1.8f, 0.3f), new Vector2(-2.6f, -1.1f), new Vector2(1.9f, 0.8f), new Vector2(2.8f, -0.4f),
                    new Vector2(0.3f, 2.0f), new Vector2(-0.6f, -1.9f), new Vector2(1.2f, -1.7f)
                }, ref changes);
            GameObject brokenPiece = EnsureAct3ScatterRoot(scene, p + "BrokenPiece", kit.Square, kit.Lit,
                new Color(0.55f, 0.45f, 0.3f), new Vector3(0.35f, 0.2f, 1f), new[]
                {
                    Act3EpilogueAcross + new Vector2(0.8f, -0.3f), Act3EpilogueAcross + new Vector2(1.2f, -0.1f)
                }, ref changes);

            GameObject malenWounded = FindRoot(scene, p + "MalenWounded");
            if (malenWounded == null)
            {
                malenWounded = CreateMalenActor(p + "MalenWounded", Act3EpilogueMalenPosition, kit.Character, kit.Lit);
                malenWounded.transform.localScale = new Vector3(2f, 1.6f, 1f);
                malenWounded.GetComponent<SpriteRenderer>().color = new Color(0.8f, 0.55f, 0.5f);
                malenWounded.SetActive(false);
                changes++;
            }

            Act3KipActor kip = EnsureAct3Kip(kit, march, Act3EpilogueAcross, false, out KipCompanion companion, ref changes);
            Transform side = EnsureMarker(scene, p + "KipSide", Act3EpilogueSide, ref changes);
            Transform across = EnsureMarker(scene, p + "KipAcross", Act3EpilogueAcross, ref changes);

            ClosingSubtitle endCard = EnsureAct2Subtitle(scene, p + "EndCard", true, 40, ref changes);
            ScreenFadePlaceholder fade = EnsureAct2Fade(scene, p + "Fade", ref changes);

            Act3EpilogueDirector director = FindComponent<Act3EpilogueDirector>(scene);
            if (director == null)
            {
                director = new GameObject(p + "Director").AddComponent<Act3EpilogueDirector>();
                changes++;
            }

            AssignReference(director, "session", kit.Session, ref changes);
            AssignReference(director, "data", kit.Data, ref changes);
            AssignReference(director, "loopData", kit.LoopData, ref changes);
            AssignReference(director, "march", march, ref changes);
            AssignReference(director, "morality", morality, ref changes);
            AssignReference(director, "kip", kip, ref changes);
            AssignReference(director, "kipSideMarker", side, ref changes);
            AssignReference(director, "kipAcrossMarker", across, ref changes);
            AssignReference(director, "fireCenter", fireRoot.transform, ref changes);
            AssignReference(director, "fireWarm", fireWarm, ref changes);
            AssignReference(director, "fireAustere", fireAustere, ref changes);
            AssignReference(director, "fireDead", fireDead, ref changes);
            AssignReference(director, "sproutsRoot", sprouts, ref changes);
            AssignReference(director, "whiteAshRoot", whiteAsh, ref changes);
            AssignReference(director, "brokenPieceRoot", brokenPiece, ref changes);
            AssignReference(director, "scatteredFireRoot", scattered, ref changes);
            AssignReference(director, "malenWounded", malenWounded, ref changes);
            AssignReference(director, "endCard", endCard, ref changes);
            AssignReference(director, "fade", fade, ref changes);
            AssignReference(director, "fireLight", fireLightRef, ref changes);

            EnsureAct2CameraFollow(scene, p + "Bounds", null, ref changes);
            return SaveStoryScene(scene, Act3EpilogueScenePath, kit.Existed, kit.Before, changes);
        }

        /// <summary>Raíz con sprites repartidos en posiciones fijas; se crea desactivada.</summary>
        private static GameObject EnsureAct3ScatterRoot(
            Scene scene, string name, Sprite sprite, Material material, Color color, Vector3 scale, Vector2[] positions,
            ref int changes)
        {
            GameObject root = FindRoot(scene, name);
            if (root == null)
            {
                root = new GameObject(name);
                for (int i = 0; i < positions.Length; i++)
                {
                    CreateSpriteChild(root.transform, "Item_" + (i + 1), sprite, color, positions[i], scale,
                        Mathf.RoundToInt(-positions[i].y * 100f) - 500, material);
                }

                root.SetActive(false);
                changes++;
            }

            return root;
        }

        // ------------------------------------------------------------------ Camp

        private static bool SetupAct3Camp(ref int changes)
        {
            Scene scene = EditorSceneManager.OpenScene(CampScenePath, OpenSceneMode.Single);
            if (!scene.IsValid() || !scene.isLoaded)
            {
                Debug.LogError($"[DevSetup] No se pudo abrir la escena '{CampScenePath}'.");
                return false;
            }

            int before = changes;
            RunSession session = EnsureDataAsset<RunSession>(RunSessionAssetPath, ref changes);
            Act3Data act3Data = EnsureDataAsset<Act3Data>(Act3DataAssetPath, ref changes);

            // La misma salida que usan Act1CampRouter y Act2CampRouter.
            SceneExit exit = FindComponent<SceneExit>(scene);
            if (exit == null)
            {
                Debug.LogError("[DevSetup] Camp sin salida: ejecuta Setup Camp Scene antes.");
                return false;
            }

            Act3CampRouter router = FindComponent<Act3CampRouter>(scene);
            if (router == null)
            {
                router = new GameObject(Act3CampRouterName).AddComponent<Act3CampRouter>();
                changes++;
            }

            AssignReference(router, "session", session, ref changes);
            AssignReference(router, "data", act3Data, ref changes);
            AssignReference(router, "exit", exit, ref changes);

            if (changes > before)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene))
                {
                    Debug.LogError($"[DevSetup] No se pudo guardar '{scene.name}'.");
                    return false;
                }
            }

            return true;
        }
    }
}
