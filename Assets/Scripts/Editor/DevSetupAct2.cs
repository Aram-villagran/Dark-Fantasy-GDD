using DarkFantasyGD.CameraRig;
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
    /// Parte de DevSetup para el Acto II: assets de datos y las escenas Act2_Grieta, Act2_Malen, Act2_Monasterio y
    /// Act2_Revelation, más el Act2CampRouter en Camp. Idempotente: la segunda ejecución da "0 cambio(s)".
    /// Todos los visuales son placeholder.
    /// </summary>
    public static partial class DevSetup
    {
        public const string Act2DataAssetPath = StoryDataFolder + "/DefaultAct2.asset";
        public const string Act2GrietaZoneAssetPath = StoryDataFolder + "/Act2GrietaZone.asset";
        public const string Act2MonasteryZoneAssetPath = StoryDataFolder + "/Act2MonasteryZone.asset";
        public const string Act2WeightyHealthAssetPath = StoryDataFolder + "/Act2WeightyEnemyHealth.asset";

        /// <summary>Datos de la fauna mutada del Acto II: los mismos valores que el común, pero sin conciencia (bestia).</summary>
        public const string Act2BeastAttackerAssetPath = CombatDataFolder + "/Act2BeastAttacker.asset";

        public const string Act2GrietaScenePath = LevelsFolder + "/Act2_Grieta.unity";
        public const string Act2MalenScenePath = LevelsFolder + "/Act2_Malen.unity";
        public const string Act2MonasteryScenePath = LevelsFolder + "/Act2_Monasterio.unity";
        public const string Act2RevelationScenePath = LevelsFolder + "/Act2_Revelation.unity";

        public const string Act2CampRouterName = "Camp_Act2Router";

        // Prefijos de nombres de objeto por escena.
        public const string Act2GrietaPrefix = "Grieta_";
        public const string Act2MonasteryPrefix = "Monastery_";
        public const string Act2MalenPrefix = "Malen_";
        public const string Act2RevelationPrefix = "Revelation_";

        // Posiciones (PROPUESTA de maquetación).
        private static readonly Vector2 Act2RaidMarchStart = new Vector2(-6f, -1f);
        private static readonly Vector2 Act2RaidWeightyPosition = new Vector2(5.5f, -2f);
        private static readonly Vector2 Act2RaidExitPosition = new Vector2(9.3f, 0f);

        private static readonly Vector2[] Act2RaidCommonPositions =
        {
            new Vector2(-1f, 2.5f),
            new Vector2(2f, -1.5f),
            new Vector2(3.5f, 2f)
        };

        private static readonly Vector2 Act2MalenStart = new Vector2(-6f, 0f);
        private static readonly Vector2 Act2LeverPosition = new Vector2(5f, -2.5f);
        private static readonly Vector2 Act2GateOpenPosition = new Vector2(6.5f, 3.8f);
        private static readonly Vector2 Act2GateClosedPosition = new Vector2(6.5f, 0f);
        private static readonly Vector2 Act2WoundedPosition = new Vector2(8.8f, 0f);
        private static readonly Vector2 Act2WoundedStopPosition = new Vector2(7.4f, 0f);

        private static readonly Vector2[] Act2MalenEnemyPositions =
        {
            new Vector2(-1f, 2f),
            new Vector2(1.5f, -2f),
            new Vector2(3.5f, 1f)
        };

        private static readonly Vector2 Act2RevelationMarchStart = new Vector2(-8f, -1f);
        private static readonly Vector2 Act2RevelationMalenPosition = new Vector2(6f, 0f);
        private static readonly Vector2 Act2VisionSpawnPosition = new Vector2(-7f, 0f);
        private static readonly Vector2 Act2TessaPosition = new Vector2(5f, 1f);
        private static readonly Vector2 Act2HandkerchiefPosition = new Vector2(2.5f, -1.5f);
        private static readonly Vector2 Act2SigningMalenPosition = new Vector2(8f, -4f);

        /// <summary>Parámetros visuales de cada zona de incursión del Acto II.</summary>
        private sealed class Act2RaidTheme
        {
            public string ScenePath;
            public string Prefix;
            public string ZoneAssetPath;
            public Color GroundColor;
            public Color BlockColor;
            public Color CommonColor;
            public Color WeightyColor;
            public Vector2[] BlockSizes;
            public Vector2[] BlockPositions;
            public Color BackgroundColor;
        }

        // ------------------------------------------------------------------ Menú principal

        /// <summary>Crea o completa los assets y las cuatro escenas del Acto II y las añade al final de Build Settings.</summary>
        [MenuItem("DarkFantasyGD/Setup Act2")]
        public static void SetupAct2()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                Debug.Log("[DevSetup] Operación cancelada: hay escenas sin guardar.");
                return;
            }

            if (!System.IO.File.Exists(CampScenePath))
            {
                Debug.LogError("[DevSetup] Falta la escena Camp: ejecuta Setup Camp Scene antes de Setup Act2.");
                return;
            }

            int changes = 0;

            Act2Data data = EnsureDataAsset<Act2Data>(Act2DataAssetPath, ref changes);
            EnsureAct2Zone(Act2GrietaZoneAssetPath, data.MalenSceneName, (int)Act2Step.GrietaDecided, "El Chatarrero",
                new Color(0.78f, 0.52f, 0.3f), 0.95f, ref changes);
            EnsureAct2Zone(Act2MonasteryZoneAssetPath, data.RevelationSceneName, (int)Act2Step.MonasteryDecided,
                "Vigía del Sello", new Color(0.72f, 0.78f, 0.92f), 0.9f, ref changes);

            Act2RaidTheme grieta = new Act2RaidTheme
            {
                ScenePath = Act2GrietaScenePath,
                Prefix = Act2GrietaPrefix,
                ZoneAssetPath = Act2GrietaZoneAssetPath,
                GroundColor = new Color(0.2f, 0.12f, 0.08f),
                BlockColor = new Color(0.42f, 0.2f, 0.1f),
                CommonColor = new Color(0.6f, 0.5f, 0.3f),
                WeightyColor = new Color(0.55f, 0.3f, 0.22f),
                BlockSizes = new[] { new Vector2(3f, 1.2f), new Vector2(2.5f, 1f), new Vector2(2f, 1.4f) },
                BlockPositions = new[] { new Vector2(-2f, 4.3f), new Vector2(6f, -4.4f), new Vector2(-7.5f, -4.3f) },
                BackgroundColor = new Color(0.1f, 0.06f, 0.04f)
            };

            Act2RaidTheme monastery = new Act2RaidTheme
            {
                ScenePath = Act2MonasteryScenePath,
                Prefix = Act2MonasteryPrefix,
                ZoneAssetPath = Act2MonasteryZoneAssetPath,
                GroundColor = new Color(0.34f, 0.35f, 0.4f),
                BlockColor = new Color(0.62f, 0.64f, 0.72f),
                CommonColor = new Color(0.5f, 0.6f, 0.65f),
                WeightyColor = new Color(0.78f, 0.78f, 0.86f),
                BlockSizes = new[] { new Vector2(0.9f, 2.6f), new Vector2(0.9f, 2.6f), new Vector2(0.9f, 2.6f) },
                BlockPositions = new[] { new Vector2(-3f, 4.2f), new Vector2(1f, -4.4f), new Vector2(7f, 4.2f) },
                BackgroundColor = new Color(0.14f, 0.15f, 0.2f)
            };

            if (!SetupAct2RaidScene(grieta, ref changes)
                || !SetupAct2MalenScene(ref changes)
                || !SetupAct2RaidScene(monastery, ref changes)
                || !SetupAct2RevelationScene(ref changes)
                || !SetupAct2Camp(ref changes))
            {
                return;
            }

            // Al final de Build Settings, en este orden y sin mover índices existentes.
            if (EnsureSceneInBuild(Act2GrietaScenePath)) changes++;
            if (EnsureSceneInBuild(Act2MalenScenePath)) changes++;
            if (EnsureSceneInBuild(Act2MonasteryScenePath)) changes++;
            if (EnsureSceneInBuild(Act2RevelationScenePath)) changes++;

            AssetDatabase.SaveAssets();
            Debug.Log($"[DevSetup] Setup Act2: {changes} cambio(s) aplicados.");
        }

        // ------------------------------------------------------------------ Utilidades

        private static Act2RaidZoneData EnsureAct2Zone(
            string path, string nextScene, int stepIndex, string weightyName, Color lightColor, float lightIntensity,
            ref int changes)
        {
            Act2RaidZoneData zone = AssetDatabase.LoadAssetAtPath<Act2RaidZoneData>(path);
            if (zone != null)
            {
                return zone;
            }

            EnsureFolder(System.IO.Path.GetDirectoryName(path).Replace('\\', '/'));
            zone = ScriptableObject.CreateInstance<Act2RaidZoneData>();
            SerializedObject so = new SerializedObject(zone);
            so.FindProperty("nextSceneName").stringValue = nextScene;
            so.FindProperty("completesStep").enumValueIndex = stepIndex;
            so.FindProperty("weightyName").stringValue = weightyName;
            so.FindProperty("zoneLightColor").colorValue = lightColor;
            so.FindProperty("zoneLightIntensity").floatValue = lightIntensity;
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(zone, path);
            AssetDatabase.SaveAssets();
            changes++;
            return zone;
        }

        private static void EnsureAct2Color(UnityEngine.Object owner, string property, Color value, ref int changes)
        {
            SerializedObject so = new SerializedObject(owner);
            SerializedProperty prop = so.FindProperty(property);
            if (prop.colorValue == value)
            {
                return;
            }

            prop.colorValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
            changes++;
        }

        private static ClosingSubtitle EnsureAct2Subtitle(
            Scene scene, string name, bool centered, int fontSize, ref int changes)
        {
            ClosingSubtitle subtitle = FindComponentByName<ClosingSubtitle>(scene, name);
            if (subtitle == null)
            {
                subtitle = new GameObject(name).AddComponent<ClosingSubtitle>();
                changes++;
            }

            if (centered)
            {
                EnsureBool(subtitle, "centered", true, ref changes);
                EnsureInt(subtitle, "fontSize", fontSize, ref changes);
            }

            return subtitle;
        }

        private static ScreenFadePlaceholder EnsureAct2Fade(Scene scene, string name, ref int changes)
        {
            ScreenFadePlaceholder fade = FindComponentByName<ScreenFadePlaceholder>(scene, name);
            if (fade == null)
            {
                fade = new GameObject(name).AddComponent<ScreenFadePlaceholder>();
                changes++;
            }

            return fade;
        }

        /// <summary>Cámara con seguimiento al jugable de la escena, con los límites de la raíz indicada. No guarda.</summary>
        private static void EnsureAct2CameraFollow(Scene scene, string boundsName, Transform companion, ref int changes)
        {
            Camera camera = FindComponent<Camera>(scene);
            PlayerController player = FindComponent<PlayerController>(scene);
            if (camera == null || player == null)
            {
                Debug.LogError($"[DevSetup] '{scene.name}' no tiene cámara o jugable; no se puede añadir CameraFollow2D.");
                return;
            }

            CameraFollowData data = EnsureDataAsset<CameraFollowData>(CameraFollowAssetPath, ref changes);
            CameraFollow2D follow = camera.GetComponent<CameraFollow2D>();
            if (follow == null)
            {
                follow = camera.gameObject.AddComponent<CameraFollow2D>();
                changes++;
            }

            AssignReference(follow, "data", data, ref changes);
            AssignReference(follow, "primaryTarget", player.transform, ref changes);
            AssignReference(follow, "companionTarget", companion, ref changes);

            GameObject boundsRoot = FindRoot(scene, boundsName);
            AssignReference(follow, "boundsRoot", boundsRoot != null ? boundsRoot.transform : null, ref changes);
            EnsureBool(follow, "useFallbackBounds", boundsRoot == null, ref changes);
            if (boundsRoot == null)
            {
                EnsureRect(follow, "fallbackBounds", CampCameraBounds, ref changes);
            }
        }

        /// <summary>Actor con un hijo "Visual" (escala 2) que se puede encoger, como la persona quemada del Acto I.</summary>
        private static GameObject EnsureAct2VisualActor(
            Scene scene, string name, Vector2 position, Sprite characterSprite, Color color, Material lit, ref int changes)
        {
            GameObject go = FindRoot(scene, name);
            if (go == null)
            {
                go = CreateAct2VisualActor(name, position, characterSprite, color, lit);
                changes++;
            }

            return go;
        }

        private static GameObject CreateAct2VisualActor(
            string name, Vector2 position, Sprite characterSprite, Color color, Material lit)
        {
            GameObject go = new GameObject(name);
            go.transform.position = position;
            GameObject visualGo = new GameObject(ActorVisualName);
            visualGo.transform.SetParent(go.transform, false);
            visualGo.transform.localScale = new Vector3(2f, 2f, 1f);
            SpriteRenderer sr = visualGo.AddComponent<SpriteRenderer>();
            sr.sprite = characterSprite;
            sr.color = color;
            if (lit != null) sr.sharedMaterial = lit;
            return go;
        }

        /// <summary>
        /// Crea (solo si falta) los datos de la fauna mutada del Acto II copiando al común y marcándola como bestia
        /// (conscious = false): el parry la aturde pero no abre el Veredicto. Si ya existe se corrige la marca.
        /// </summary>
        private static TrainingAttackerData EnsureAct2BeastAttackerData(TrainingAttackerData source, ref int changes)
        {
            TrainingAttackerData beast = AssetDatabase.LoadAssetAtPath<TrainingAttackerData>(Act2BeastAttackerAssetPath);
            if (beast != null)
            {
                if (beast.Conscious)
                {
                    beast.SetConscious(false);
                    EditorUtility.SetDirty(beast);
                    AssetDatabase.SaveAssets();
                    changes++;
                }

                return beast;
            }

            EnsureFolder(CombatDataFolder);
            beast = ScriptableObject.CreateInstance<TrainingAttackerData>();
            EditorUtility.CopySerialized(source, beast);
            beast.SetConscious(false);
            AssetDatabase.CreateAsset(beast, Act2BeastAttackerAssetPath);
            AssetDatabase.SaveAssets();
            changes++;
            return beast;
        }

        // ------------------------------------------------------------------ Act2_Grieta / Act2_Monasterio

        private static bool SetupAct2RaidScene(Act2RaidTheme theme, ref int changes)
        {
            if (!OpenOrCreateStoryScene(theme.ScenePath, out Scene scene, out bool existed, ref changes))
            {
                return false;
            }

            int before = changes;
            string p = theme.Prefix;

            Sprite square = EnsurePlaceholderSprite(SquareSpritePath, false, 32, ref changes);
            Sprite circle = EnsurePlaceholderSprite(CircleSpritePath, true, 64, ref changes);
            Sprite characterSprite = EnsureCharacterSprite();
            if (square == null || circle == null || characterSprite == null)
            {
                Debug.LogError("[DevSetup] Faltan sprites placeholder; Setup Act2 detenido.");
                return false;
            }

            RunSession session = EnsureDataAsset<RunSession>(RunSessionAssetPath, ref changes);
            CampLoopData loopData = EnsureDataAsset<CampLoopData>(CampLoopAssetPath, ref changes);
            KipData kipData = EnsureDataAsset<KipData>(KipAssetPath, ref changes);
            Act1Data act1Data = EnsureDataAsset<Act1Data>(Act1DataAssetPath, ref changes);
            Act2Data act2Data = EnsureDataAsset<Act2Data>(Act2DataAssetPath, ref changes);
            Act2RaidZoneData zone = AssetDatabase.LoadAssetAtPath<Act2RaidZoneData>(theme.ZoneAssetPath);
            MoralityData moralityData = EnsureDataAsset<MoralityData>(MoralityDataFolder + "/DefaultMorality.asset", ref changes);
            TrainingAttackerData commonData = EnsureDefaultTrainingAttackerData();
            TrainingAttackerData weightyData = EnsureWeightyAttackerData(commonData, ref changes);
            TrainingAttackerData beastData = EnsureAct2BeastAttackerData(commonData, ref changes);
            HealthData commonHealth = EnsureHealthData(Act1CommonHealthAssetPath, 40f, 0.25f, 6f, 0.1f, ref changes);
            HealthData weightyHealth = EnsureHealthData(Act2WeightyHealthAssetPath, 70f, 0.25f, 6f, 0.1f, ref changes);
            Material unlit = LoadUnlitMaterial();
            Material lit = LoadSpriteMaterial();
            if (zone == null)
            {
                Debug.LogError($"[DevSetup] Falta el asset de zona '{theme.ZoneAssetPath}'.");
                return false;
            }

            // Escenario.
            if (!HasComponent<Camera>(scene))
            {
                CreateCampCamera();
                FindComponent<Camera>(scene).backgroundColor = theme.BackgroundColor;
                changes++;
            }

            EnsureGlobalLight(scene, p + "ZoneLight", zone.ZoneLightColor, zone.ZoneLightIntensity, ref changes);
            Light2D zoneLight = FindComponentByName<Light2D>(scene, p + "ZoneLight");
            EnsureGround(scene, p + "Ground", square, lit, theme.GroundColor, ref changes);

            if (FindRoot(scene, p + "Blocks") == null)
            {
                GameObject blocks = new GameObject(p + "Blocks");
                for (int i = 0; i < theme.BlockPositions.Length; i++)
                {
                    SpriteRenderer renderer = CreateSpriteChild(blocks.transform, "Block_" + (i + 1), square, theme.BlockColor,
                        theme.BlockPositions[i], new Vector3(theme.BlockSizes[i].x, theme.BlockSizes[i].y, 1f),
                        Mathf.RoundToInt(-theme.BlockPositions[i].y * 100f), lit);
                    renderer.gameObject.AddComponent<BoxCollider2D>().size = Vector2.one;
                }

                changes++;
            }

            EnsureStoryBounds(scene, p + "Bounds", ref changes);

            // March con moral (como en la incursión del Acto I) y Kip.
            PlayerController march = EnsureStoryMarch(scene, Act2RaidMarchStart, characterSprite, true, true, true, true, ref changes);
            PlayerMorality morality = march.GetComponent<PlayerMorality>();
            Health marchHealth = march.GetComponent<Health>();

            // Enemigos comunes (fauna mutada) y enemigo con peso, activo al guardar (el director lo oculta en Start).
            TrainingAttacker[] commons = new TrainingAttacker[Act2RaidCommonPositions.Length];
            for (int i = 0; i < commons.Length; i++)
            {
                commons[i] = EnsureAct1Enemy(scene, p + "CommonEnemy_" + (i + 1), Act2RaidCommonPositions[i], characterSprite,
                    theme.CommonColor, beastData, commonHealth, march.transform, new Color(0.85f, 0.15f, 0.15f), ref changes);
            }

            TrainingAttacker weighty = EnsureAct1Enemy(scene, p + "WeightyEnemy", Act2RaidWeightyPosition, characterSprite,
                theme.WeightyColor, weightyData, weightyHealth, march.transform, new Color(0.85f, 0.15f, 0.15f), ref changes);
            Transform weightyVisual = weighty.transform.Find(ActorVisualName);
            SpriteRenderer weightyRenderer = weightyVisual.GetComponent<SpriteRenderer>();
            EnsurePaleMarks(weighty.gameObject, weightyVisual, weightyRenderer, circle, unlit, act1Data, 1f, ref changes);
            EnsureBeggingVisual(weighty.gameObject, act1Data, weightyVisual, weighty, ref changes);
            EnsureActive(weighty.gameObject, true, ref changes);

            // Fundido, subtítulo para el nombre y muerte.
            ScreenFadePlaceholder fade = EnsureAct2Fade(scene, p + "Fade", ref changes);
            ClosingSubtitle nameSubtitle = EnsureAct2Subtitle(scene, p + "NameSubtitle", false, 26, ref changes);

            KipCompanion kip = FindComponent<KipCompanion>(scene);
            if (kip == null)
            {
                kip = CreateKip(circle, Act2RaidMarchStart + new Vector2(-1f, -1.5f));
                changes++;
            }

            AssignKipReferences(kip, kipData, march, ref changes);

            // Salida: tipo SceneExit con destino Camp (cierra la incursión a salvo); el override lo pone el director.
            SceneExit exit = FindComponentByName<SceneExit>(scene, p + "Exit");
            if (exit == null)
            {
                exit = CreateSceneExit(p + "Exit", Act2RaidExitPosition, square, unlit, new Color(0.62f, 0.64f, 0.7f, 0.6f));
                changes++;
            }

            AssignReference(exit, "loopData", loopData, ref changes);
            AssignReference(exit, "playerBody", march.GetComponent<Rigidbody2D>(), ref changes);
            AssignReference(exit, "session", session, ref changes);
            AssignReference(exit, "fade", fade, ref changes);
            EnsureEnum(exit, "destination", (int)SceneExit.Destination.Camp, ref changes);
            EnsureActive(exit.gameObject, false, ref changes);

            // Kip testigo: señala al enemigo con peso y la salida; amenazas = todos los enemigos. No pelea.
            UnityEngine.Object[] threats = new UnityEngine.Object[commons.Length + 1];
            for (int i = 0; i < commons.Length; i++) threats[i] = commons[i];
            threats[commons.Length] = weighty;
            EnsureObjectArrayExact(kip, "threatSources", threats, ref changes);
            EnsureObjectArrayExact(kip, "scavengeTargets", new UnityEngine.Object[0], ref changes);
            EnsureObjectArrayExact(kip, "pointTargets",
                new UnityEngine.Object[] { weighty.transform, exit.transform }, ref changes);

            // La cámara lenta ya es del Veredicto del jugador: se retira el objeto de la antigua cámara lenta.
            RemoveLegacySlowMotion(scene, ref changes);

            RaidDeathLoop deathLoop = FindComponent<RaidDeathLoop>(scene);
            if (deathLoop == null)
            {
                deathLoop = new GameObject(p + "DeathLoop").AddComponent<RaidDeathLoop>();
                changes++;
            }

            AssignReference(deathLoop, "session", session, ref changes);
            AssignReference(deathLoop, "loopData", loopData, ref changes);
            AssignReference(deathLoop, "marchHealth", marchHealth, ref changes);
            AssignReference(deathLoop, "kip", kip, ref changes);
            AssignReference(deathLoop, "fade", fade, ref changes);
            EnsureVector2(deathLoop, "dragDirection", Vector2.left, ref changes);

            // Director del acto.
            Act2RaidDirector director = FindComponent<Act2RaidDirector>(scene);
            if (director == null)
            {
                director = new GameObject(p + "Act2Director").AddComponent<Act2RaidDirector>();
                changes++;
            }

            AssignReference(director, "session", session, ref changes);
            AssignReference(director, "act2Data", act2Data, ref changes);
            AssignReference(director, "zone", zone, ref changes);
            AssignReference(director, "playerMorality", morality, ref changes);
            EnsureObjectArrayExact(director, "commonEnemies", ToObjectArray(commons), ref changes);
            AssignReference(director, "weightyEnemy", weighty, ref changes);
            AssignReference(director, "exit", exit, ref changes);
            AssignReference(director, "nameSubtitle", nameSubtitle, ref changes);
            AssignReference(director, "zoneLight", zoneLight, ref changes);

            // Aviso mínimo de rematar/perdonar, como en la incursión del Acto I.
            MercyHint hint = director.GetComponent<MercyHint>();
            if (hint == null)
            {
                hint = director.gameObject.AddComponent<MercyHint>();
                changes++;
            }

            AssignReference(hint, "data", act1Data, ref changes);
            AssignReference(hint, "attacker", weighty, ref changes);

            EnsureAct2CameraFollow(scene, p + "Bounds", kip.transform, ref changes);
            return SaveStoryScene(scene, theme.ScenePath, existed, before, changes);
        }

        private static UnityEngine.Object[] ToObjectArray(TrainingAttacker[] items)
        {
            UnityEngine.Object[] result = new UnityEngine.Object[items.Length];
            for (int i = 0; i < items.Length; i++)
            {
                result[i] = items[i];
            }

            return result;
        }

        // ------------------------------------------------------------------ Act2_Malen

        private static bool SetupAct2MalenScene(ref int changes)
        {
            if (!OpenOrCreateStoryScene(Act2MalenScenePath, out Scene scene, out bool existed, ref changes))
            {
                return false;
            }

            int before = changes;
            string p = Act2MalenPrefix;

            Sprite square = EnsurePlaceholderSprite(SquareSpritePath, false, 32, ref changes);
            Sprite circle = EnsurePlaceholderSprite(CircleSpritePath, true, 64, ref changes);
            Sprite characterSprite = EnsureCharacterSprite();
            if (square == null || circle == null || characterSprite == null)
            {
                Debug.LogError("[DevSetup] Faltan sprites placeholder; Setup Act2 detenido.");
                return false;
            }

            RunSession session = EnsureDataAsset<RunSession>(RunSessionAssetPath, ref changes);
            CampLoopData loopData = EnsureDataAsset<CampLoopData>(CampLoopAssetPath, ref changes);
            Act1Data act1Data = EnsureDataAsset<Act1Data>(Act1DataAssetPath, ref changes);
            Act2Data act2Data = EnsureDataAsset<Act2Data>(Act2DataAssetPath, ref changes);
            TrainingAttackerData beastData = EnsureAct2BeastAttackerData(EnsureDefaultTrainingAttackerData(), ref changes);
            HealthData commonHealth = EnsureHealthData(Act1CommonHealthAssetPath, 40f, 0.25f, 6f, 0.1f, ref changes);
            Material unlit = LoadUnlitMaterial();
            Material lit = LoadSpriteMaterial();

            if (!HasComponent<Camera>(scene))
            {
                CreateCampCamera();
                FindComponent<Camera>(scene).backgroundColor = new Color(0.06f, 0.08f, 0.14f);
                changes++;
            }

            EnsureGlobalLight(scene, p + "SceneLight", act2Data.MalenSceneLightColor, act2Data.MalenSceneLightIntensity, ref changes);
            Light2D sceneLight = FindComponentByName<Light2D>(scene, p + "SceneLight");
            EnsureGround(scene, p + "Ground", square, lit, new Color(0.1f, 0.12f, 0.17f), ref changes);
            EnsureStoryBounds(scene, p + "Bounds", ref changes);

            // Malen: mismo PlayerController y mismos datos que March, SIN PlayerMorality, sin Resplandor ni chatarra.
            PlayerController malen = EnsureStoryMarch(scene, Act2MalenStart, characterSprite, false, false, false, true, ref changes);
            if (malen.gameObject.name == PlayerObjectName)
            {
                malen.gameObject.name = p + "Player";
                changes++;
            }

            Health malenHealth = malen.GetComponent<Health>();
            SpriteRenderer malenVisual = malen.GetComponent<SpriteRenderer>();

            // El tinte frío se serializa en el sprite para que PlayerFeedbackTint lo tome como color base.
            if (malenVisual.color != act2Data.MalenTint)
            {
                malenVisual.color = act2Data.MalenTint;
                EditorUtility.SetDirty(malenVisual);
                changes++;
            }

            PaleMarks malenMarks = EnsurePaleMarks(malen.gameObject, malen.transform, malenVisual, circle, unlit, act1Data,
                act2Data.MalenMarksIntensity, ref changes);

            // Fauna que la ataca.
            TrainingAttacker[] enemies = new TrainingAttacker[Act2MalenEnemyPositions.Length];
            for (int i = 0; i < enemies.Length; i++)
            {
                enemies[i] = EnsureAct1Enemy(scene, p + "Enemy_" + (i + 1), Act2MalenEnemyPositions[i], characterSprite,
                    new Color(0.5f, 0.6f, 0.7f), beastData, commonHealth, malen.transform, new Color(0.85f, 0.15f, 0.15f),
                    ref changes);
            }

            // Palanca.
            GameObject leverGo = FindRoot(scene, p + "Lever");
            if (leverGo == null)
            {
                leverGo = new GameObject(p + "Lever");
                leverGo.transform.position = Act2LeverPosition;
                CreateSpriteChild(leverGo.transform, "Base", square, new Color(0.35f, 0.38f, 0.45f), Vector2.zero,
                    new Vector3(0.5f, 0.3f, 1f), -900, lit);
                CreateSpriteChild(leverGo.transform, "Handle", square, new Color(0.8f, 0.75f, 0.4f), new Vector2(0f, 0.35f),
                    new Vector3(0.12f, 0.7f, 1f), -899, lit);
                changes++;
            }

            // Compuerta (abierta arriba del paso) y su punto cerrado.
            GameObject gateGo = FindRoot(scene, p + "Gate");
            if (gateGo == null)
            {
                gateGo = new GameObject(p + "Gate");
                gateGo.transform.position = Act2GateOpenPosition;
                CreateSpriteChild(gateGo.transform, "Slab", square, new Color(0.3f, 0.32f, 0.4f), Vector2.zero,
                    new Vector3(0.6f, 4.2f, 1f), -800, lit);
                BoxCollider2D gateCollider = gateGo.AddComponent<BoxCollider2D>();
                gateCollider.size = new Vector2(0.6f, 4.2f);
                changes++;
            }

            Transform gateClosed = EnsureMarker(scene, p + "GateClosedPoint", Act2GateClosedPosition, ref changes);
            Transform woundedStop = EnsureMarker(scene, p + "WoundedStopPoint", Act2WoundedStopPosition, ref changes);

            // Herido al otro lado, con marcas pálidas altas.
            GameObject woundedGo = EnsureAct2VisualActor(scene, p + "Wounded", Act2WoundedPosition, characterSprite,
                new Color(0.7f, 0.62f, 0.6f), lit, ref changes);
            Transform woundedVisual = woundedGo.transform.Find(ActorVisualName);
            SpriteRenderer woundedRenderer = woundedVisual.GetComponent<SpriteRenderer>();
            PaleMarks woundedMarks = EnsurePaleMarks(woundedGo, woundedVisual, woundedRenderer, circle, unlit, act1Data, 1f,
                ref changes);
            BeggingVisual woundedKneel = EnsureBeggingVisual(woundedGo, act1Data, woundedVisual, null, ref changes);

            ClosingSubtitle subtitle = EnsureAct2Subtitle(scene, p + "Subtitle", false, 26, ref changes);
            ScreenFadePlaceholder fade = EnsureAct2Fade(scene, p + "Fade", ref changes);

            Act2MalenDirector director = FindComponent<Act2MalenDirector>(scene);
            if (director == null)
            {
                director = new GameObject(p + "Director").AddComponent<Act2MalenDirector>();
                changes++;
            }

            AssignReference(director, "session", session, ref changes);
            AssignReference(director, "data", act2Data, ref changes);
            AssignReference(director, "loopData", loopData, ref changes);
            AssignReference(director, "malen", malen, ref changes);
            AssignReference(director, "malenHealth", malenHealth, ref changes);
            EnsureObjectArrayExact(director, "enemies", ToObjectArray(enemies), ref changes);
            AssignReference(director, "lever", leverGo.transform, ref changes);
            AssignReference(director, "gate", gateGo.transform, ref changes);
            AssignReference(director, "gateClosedPoint", gateClosed, ref changes);
            AssignReference(director, "wounded", woundedGo.transform, ref changes);
            AssignReference(director, "woundedKneel", woundedKneel, ref changes);
            AssignReference(director, "woundedStopPoint", woundedStop, ref changes);
            AssignReference(director, "woundedMarks", woundedMarks, ref changes);
            AssignReference(director, "malenMarks", malenMarks, ref changes);
            AssignReference(director, "malenVisual", malenVisual, ref changes);
            AssignReference(director, "subtitle", subtitle, ref changes);
            AssignReference(director, "fade", fade, ref changes);
            AssignReference(director, "sceneLight", sceneLight, ref changes);

            EnsureAct2CameraFollow(scene, p + "Bounds", null, ref changes);
            return SaveStoryScene(scene, Act2MalenScenePath, existed, before, changes);
        }

        // ------------------------------------------------------------------ Act2_Revelation

        private static bool SetupAct2RevelationScene(ref int changes)
        {
            if (!OpenOrCreateStoryScene(Act2RevelationScenePath, out Scene scene, out bool existed, ref changes))
            {
                return false;
            }

            int before = changes;
            string p = Act2RevelationPrefix;

            Sprite square = EnsurePlaceholderSprite(SquareSpritePath, false, 32, ref changes);
            Sprite circle = EnsurePlaceholderSprite(CircleSpritePath, true, 64, ref changes);
            Sprite characterSprite = EnsureCharacterSprite();
            if (square == null || circle == null || characterSprite == null)
            {
                Debug.LogError("[DevSetup] Faltan sprites placeholder; Setup Act2 detenido.");
                return false;
            }

            RunSession session = EnsureDataAsset<RunSession>(RunSessionAssetPath, ref changes);
            CampLoopData loopData = EnsureDataAsset<CampLoopData>(CampLoopAssetPath, ref changes);
            Act1Data act1Data = EnsureDataAsset<Act1Data>(Act1DataAssetPath, ref changes);
            Act2Data act2Data = EnsureDataAsset<Act2Data>(Act2DataAssetPath, ref changes);
            Material unlit = LoadUnlitMaterial();
            Material lit = LoadSpriteMaterial();

            if (!HasComponent<Camera>(scene))
            {
                CreateCampCamera();
                FindComponent<Camera>(scene).backgroundColor = new Color(0.08f, 0.09f, 0.13f);
                changes++;
            }

            EnsureGlobalLight(scene, p + "SceneLight", act2Data.HallLightColor, act2Data.HallLightIntensity, ref changes);
            Light2D sceneLight = FindComponentByName<Light2D>(scene, p + "SceneLight");
            EnsureStoryBounds(scene, p + "Bounds", ref changes);

            // March sin PlayerMorality, sin Kip, sin piedad ni Resplandor: solo camina.
            PlayerController march = EnsureStoryMarch(scene, Act2RevelationMarchStart, characterSprite, false, false, false,
                false, ref changes);

            // Sala del monasterio (se desactiva al entrar en la visión).
            GameObject hall = FindRoot(scene, p + "Hall");
            if (hall == null)
            {
                hall = new GameObject(p + "Hall");
                CreateSpriteChild(hall.transform, "Floor", square, new Color(0.22f, 0.23f, 0.29f), Vector2.zero,
                    new Vector3(26f, 16f, 1f), -2000, lit);
                CreateSpriteChild(hall.transform, "Rug", square, new Color(0.3f, 0.2f, 0.24f), new Vector2(0f, 0f),
                    new Vector3(18f, 2.4f, 1f), -1990, lit);
                float[] pillarX = { -5f, 0f, 5f };
                for (int i = 0; i < pillarX.Length; i++)
                {
                    CreateSpriteChild(hall.transform, "Pillar_" + (i + 1), square, new Color(0.5f, 0.52f, 0.6f),
                        new Vector2(pillarX[i], 4.6f), new Vector3(0.9f, 2.6f, 1f), Mathf.RoundToInt(-4.6f * 100f), lit);
                    CreateSpriteChild(hall.transform, "Pillar_" + (i + 4), square, new Color(0.5f, 0.52f, 0.6f),
                        new Vector2(pillarX[i], -4.6f), new Vector3(0.9f, 2.6f, 1f), Mathf.RoundToInt(4.6f * 100f), lit);
                }

                GameObject malenHall = CreateMalenActor(p + "Malen", Act2RevelationMalenPosition, characterSprite, lit);
                malenHall.transform.SetParent(hall.transform, true);
                changes++;
            }

            Transform malen = hall.transform.Find(p + "Malen");
            EnsurePaleMarks(malen.gameObject, malen, malen.GetComponent<SpriteRenderer>(), circle, unlit, act1Data, 1f,
                ref changes);

            Transform zone = EnsureMarker(scene, p + "Zone", Act2RevelationMalenPosition, ref changes);

            // Visión nítida de Tessa: jardín dentro de la misma escena (raíz desactivada al guardar).
            GameObject vision = FindRoot(scene, p + "Vision");
            if (vision == null)
            {
                vision = new GameObject(p + "Vision");
                CreateSpriteChild(vision.transform, "Grass", square, new Color(0.62f, 0.75f, 0.5f), Vector2.zero,
                    new Vector3(26f, 16f, 1f), -2000, lit);
                CreateSpriteChild(vision.transform, "Path", square, new Color(0.86f, 0.8f, 0.66f), new Vector2(0f, -0.5f),
                    new Vector3(20f, 1.6f, 1f), -1990, lit);

                // Brotes y flores.
                Vector2[] flowers =
                {
                    new Vector2(-4f, 3f), new Vector2(-1.5f, 4f), new Vector2(1f, 3.4f), new Vector2(3.5f, 4.2f),
                    new Vector2(-5f, -3.2f), new Vector2(-2f, -4.2f), new Vector2(1.5f, -3.4f), new Vector2(4f, -4f)
                };
                for (int i = 0; i < flowers.Length; i++)
                {
                    CreateSpriteChild(vision.transform, "Flower_" + (i + 1), circle,
                        i % 2 == 0 ? new Color(0.95f, 0.85f, 0.4f) : new Color(0.9f, 0.55f, 0.6f), flowers[i],
                        new Vector3(0.35f, 0.35f, 1f), -1900, lit);
                }

                // Pañuelo con mancha pálida en el suelo.
                SpriteRenderer handkerchief = CreateSpriteChild(vision.transform, "Handkerchief", square,
                    new Color(0.96f, 0.93f, 0.86f), Act2HandkerchiefPosition, new Vector3(0.5f, 0.4f, 1f), -1800, lit);
                CreateSpriteChild(handkerchief.transform, "Stain", circle, new Color(0.9f, 0.94f, 1f), new Vector2(0.1f, 0f),
                    new Vector3(0.35f, 0.4f, 1f), -1799, unlit);

                // Mesa al fondo con papel y Malen sentada firmando (figura estática).
                CreateSpriteChild(vision.transform, "Table", square, new Color(0.55f, 0.4f, 0.28f),
                    Act2SigningMalenPosition + new Vector2(0f, -0.9f), new Vector3(2.4f, 0.9f, 1f), 200, lit);
                SpriteRenderer paper = CreateSpriteChild(vision.transform, "SigningPaper", square, new Color(0.97f, 0.97f, 0.94f),
                    Act2SigningMalenPosition + new Vector2(0.2f, -0.7f), new Vector3(0.5f, 0.35f, 1f), 210, lit);
                paper.name = "SigningPaper";
                GameObject seated = CreateAct2VisualActor("SeatedMalen", Act2SigningMalenPosition, characterSprite,
                    new Color(0.95f, 0.62f, 0.55f), lit);
                seated.transform.SetParent(vision.transform, true);
                seated.transform.Find(ActorVisualName).localScale = new Vector3(2f, 1.5f, 1f);

                // Tessa y su punto de aparición.
                GameObject tessaGo = CreateAct2VisualActor("Tessa", Act2TessaPosition, characterSprite,
                    new Color(0.98f, 0.92f, 0.85f), lit);
                tessaGo.transform.SetParent(vision.transform, true);

                GameObject spawn = new GameObject("VisionSpawn");
                spawn.transform.SetParent(vision.transform, true);
                spawn.transform.position = Act2VisionSpawnPosition;
                changes++;
            }

            Transform tessa = vision.transform.Find("Tessa");
            Transform tessaVisualTransform = tessa.Find(ActorVisualName);
            SpriteRenderer tessaVisual = tessaVisualTransform.GetComponent<SpriteRenderer>();
            PaleMarks tessaMarks = EnsurePaleMarks(tessa.gameObject, tessaVisualTransform, tessaVisual, circle, unlit, act1Data,
                act2Data.TessaMarksIntensity, ref changes);
            Transform visionSpawn = vision.transform.Find("VisionSpawn");
            Transform signingPaper = vision.transform.Find("SigningPaper");
            EnsureActive(vision, false, ref changes);

            ClosingSubtitle subtitle = EnsureAct2Subtitle(scene, p + "Subtitle", false, 26, ref changes);
            ClosingSubtitle endCard = EnsureAct2Subtitle(scene, p + "EndCard", true, 40, ref changes);
            ScreenFadePlaceholder fade = EnsureAct2Fade(scene, p + "Fade", ref changes);

            Act2RevelationDirector director = FindComponent<Act2RevelationDirector>(scene);
            if (director == null)
            {
                director = new GameObject(p + "Director").AddComponent<Act2RevelationDirector>();
                changes++;
            }

            AssignReference(director, "session", session, ref changes);
            AssignReference(director, "data", act2Data, ref changes);
            AssignReference(director, "loopData", loopData, ref changes);
            AssignReference(director, "march", march, ref changes);
            AssignReference(director, "zone", zone, ref changes);
            AssignReference(director, "malen", malen, ref changes);
            AssignReference(director, "subtitle", subtitle, ref changes);
            AssignReference(director, "endCard", endCard, ref changes);
            AssignReference(director, "fade", fade, ref changes);
            AssignReference(director, "sceneLight", sceneLight, ref changes);
            AssignReference(director, "hallRoot", hall, ref changes);
            AssignReference(director, "visionRoot", vision, ref changes);
            AssignReference(director, "visionSpawn", visionSpawn, ref changes);
            AssignReference(director, "tessa", tessa, ref changes);
            AssignReference(director, "tessaVisual", tessaVisual, ref changes);
            AssignReference(director, "tessaMarks", tessaMarks, ref changes);
            AssignReference(director, "signingPaper", signingPaper, ref changes);

            EnsureAct2CameraFollow(scene, p + "Bounds", null, ref changes);
            return SaveStoryScene(scene, Act2RevelationScenePath, existed, before, changes);
        }

        // ------------------------------------------------------------------ Camp

        private static bool SetupAct2Camp(ref int changes)
        {
            Scene scene = EditorSceneManager.OpenScene(CampScenePath, OpenSceneMode.Single);
            if (!scene.IsValid() || !scene.isLoaded)
            {
                Debug.LogError($"[DevSetup] No se pudo abrir la escena '{CampScenePath}'.");
                return false;
            }

            int before = changes;
            RunSession session = EnsureDataAsset<RunSession>(RunSessionAssetPath, ref changes);
            Act2Data act2Data = EnsureDataAsset<Act2Data>(Act2DataAssetPath, ref changes);

            // La misma salida que usa Act1CampRouter.
            SceneExit exit = FindComponent<SceneExit>(scene);
            if (exit == null)
            {
                Debug.LogError("[DevSetup] Camp sin salida: ejecuta Setup Camp Scene antes.");
                return false;
            }

            Act2CampRouter router = FindComponent<Act2CampRouter>(scene);
            if (router == null)
            {
                router = new GameObject(Act2CampRouterName).AddComponent<Act2CampRouter>();
                changes++;
            }

            AssignReference(router, "session", session, ref changes);
            AssignReference(router, "data", act2Data, ref changes);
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
