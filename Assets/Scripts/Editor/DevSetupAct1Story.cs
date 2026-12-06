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
    /// Parte de DevSetup para el Acto I (Encargo 2): las escenas Act1_Raid (incursión con enemigo común y enemigo
    /// con peso), Act1_Flashback (March y Malen peleando juntos) y Act1_Closing (cierre con Malen y la persona
    /// quemada). Idempotente: la segunda ejecución da "0 cambio(s)". Todos los visuales son placeholder.
    /// </summary>
    public static partial class DevSetup
    {
        public const string Act1RaidScenePath = LevelsFolder + "/Act1_Raid.unity";
        public const string Act1FlashbackScenePath = LevelsFolder + "/Act1_Flashback.unity";
        public const string Act1ClosingScenePath = LevelsFolder + "/Act1_Closing.unity";
        public const string Act1CommonHealthAssetPath = StoryDataFolder + "/Act1CommonEnemyHealth.asset";
        public const string Act1WeightyHealthAssetPath = StoryDataFolder + "/Act1WeightyEnemyHealth.asset";

        public const string ActorVisualName = "Visual";
        public const string PlayerObjectName = "Player_Placeholder";

        // Incursión.
        public const string RaidGroundName = "Raid_Ground";
        public const string RaidAmbientName = "Raid_AmbientLight";
        public const string RaidWarmLightName = "Raid_WarmLight";
        public const string RaidRuinsName = "Raid_Ruins";
        public const string RaidBoundsName = "Raid_Bounds";
        public const string RaidCommonEnemyName = "Raid_CommonEnemy";
        public const string RaidWeightyEnemyName = "Raid_WeightyEnemy";
        public const string RaidFlashbackExitName = "Raid_FlashbackExit";
        public const string RaidSlowMotionName = "Raid_SlowMotion";
        public const string RaidStoryDirectorName = "Raid_Act1Director";
        public const string Act1RaidScrapPrefix = "Raid_Act1Scrap_";

        // Flashback.
        public const string FlashbackTintLightName = "Flashback_TintLight";
        public const string FlashbackGroundName = "Flashback_Ground";
        public const string FlashbackBoundsName = "Flashback_Bounds";
        public const string FlashbackEnemyPrefix = "Flashback_Enemy_";
        public const string FlashbackMalenName = "Flashback_Malen";
        public const string FlashbackDirectorName = "Flashback_Director";
        public const string FlashbackFadeName = "Flashback_Fade";

        // Cierre.
        public const string ClosingAmbientName = "Closing_AmbientLight";
        public const string ClosingGroundName = "Closing_Ground";
        public const string ClosingBoundsName = "Closing_Bounds";
        public const string ClosingMalenName = "Closing_Malen";
        public const string ClosingPersonName = "Closing_Person";
        public const string ClosingPersonExitName = "Closing_PersonExit";
        public const string ClosingMalenExitName = "Closing_MalenExit";
        public const string ClosingSubtitleName = "Closing_Subtitle";
        public const string ClosingEndCardName = "Closing_EndCard";
        public const string ClosingDirectorName = "Closing_Director";
        public const string ClosingFadeName = "Closing_Fade";

        // Posiciones (PROPUESTA de maquetación; el diseño de niveles final no existe aún).
        public static readonly Vector2 RaidMarchStart = new Vector2(-6f, -1f);
        public static readonly Vector2 RaidCommonPosition = new Vector2(2f, 1.5f);
        public static readonly Vector2 RaidWeightyPosition = new Vector2(5.5f, -2f);
        public static readonly Vector2 RaidExitPosition = new Vector2(9.3f, 0f);
        public static readonly Vector2 FlashbackMarchStart = new Vector2(-2f, 0f);
        public static readonly Vector2 FlashbackMalenStart = new Vector2(-3.5f, 1.5f);
        public static readonly Vector2 ClosingMarchStart = new Vector2(-8f, -1f);
        public static readonly Vector2 ClosingPersonPosition = new Vector2(4f, -0.5f);
        public static readonly Vector2 ClosingMalenPosition = new Vector2(2.6f, 0.2f);
        public static readonly Vector2 ClosingMalenExit = new Vector2(15f, -1f);
        public static readonly Vector2 ClosingPersonExit = new Vector2(4f, 12f);

        private static readonly Vector2[] RaidStoryScrapPositions =
        {
            new Vector2(-3.5f, 3f),
            new Vector2(0.5f, -4f),
            new Vector2(7f, 3f)
        };

        private static readonly Vector2[] FlashbackEnemyPositions =
        {
            new Vector2(4f, 2.5f),
            new Vector2(5.5f, -2f),
            new Vector2(9f, 0f)
        };

        // Marcas pálidas: posición local (en unidades del sprite, que mide 1) y tamaño.
        private static readonly (Vector2 pos, float size)[] PaleMarkSpots =
        {
            (new Vector2(-0.18f, 0.12f), 0.16f),
            (new Vector2(0.2f, -0.02f), 0.12f),
            (new Vector2(0.02f, 0.32f), 0.1f),
            (new Vector2(-0.12f, -0.28f), 0.14f),
            (new Vector2(0.25f, 0.22f), 0.08f)
        };

        // ------------------------------------------------------------------ Menú principal

        /// <summary>Crea o completa Act1_Raid, Act1_Flashback y Act1_Closing y las añade al final de Build Settings.</summary>
        [MenuItem("DarkFantasyGD/Setup Act1 Story")]
        public static void SetupAct1Story()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                Debug.Log("[DevSetup] Operación cancelada: hay escenas sin guardar.");
                return;
            }

            int changes = 0;

            // Dependencias: Camp, la apertura (y con ella Act1Data) deben existir.
            if (!System.IO.File.Exists(Act1OpeningScenePath))
            {
                SetupAct1Opening();
                changes++;
            }

            if (!SetupRaidScene(ref changes) || !SetupFlashbackScene(ref changes) || !SetupClosingScene(ref changes))
            {
                return;
            }

            // Al final de Build Settings y sin mover índices existentes.
            if (EnsureSceneInBuild(Act1RaidScenePath)) changes++;
            if (EnsureSceneInBuild(Act1FlashbackScenePath)) changes++;
            if (EnsureSceneInBuild(Act1ClosingScenePath)) changes++;

            Debug.Log($"[DevSetup] Setup Act1 Story: {changes} cambio(s) aplicados.");
        }

        // ------------------------------------------------------------------ Utilidades comunes

        private static bool OpenOrCreateStoryScene(string path, out Scene scene, out bool existed, ref int changes)
        {
            existed = System.IO.File.Exists(path);
            EnsureFolder(LevelsFolder);

            scene = existed
                ? EditorSceneManager.OpenScene(path, OpenSceneMode.Single)
                : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            if (!scene.IsValid() || !scene.isLoaded)
            {
                Debug.LogError($"[DevSetup] No se pudo abrir/crear la escena '{path}'.");
                return false;
            }

            if (!existed)
            {
                changes++;
            }

            return true;
        }

        private static bool SaveStoryScene(Scene scene, string path, bool existed, int changesBefore, int changesNow)
        {
            if (!existed)
            {
                if (!EditorSceneManager.SaveScene(scene, path))
                {
                    Debug.LogError($"[DevSetup] No se pudo guardar '{path}'.");
                    return false;
                }
            }
            else if (changesNow > changesBefore)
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

        private static void EnsureActive(GameObject go, bool active, ref int changes)
        {
            if (go.activeSelf == active)
            {
                return;
            }

            go.SetActive(active);
            changes++;
        }

        private static void EnsureFloat(UnityEngine.Object owner, string property, float value, ref int changes)
        {
            SerializedObject so = new SerializedObject(owner);
            SerializedProperty prop = so.FindProperty(property);
            if (Mathf.Approximately(prop.floatValue, value))
            {
                return;
            }

            prop.floatValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
            changes++;
        }

        private static GameObject EnsureGround(Scene scene, string name, Sprite square, Material lit, Color color, ref int changes)
        {
            GameObject ground = FindRoot(scene, name);
            if (ground == null)
            {
                ground = new GameObject(name);
                SpriteRenderer renderer = ground.AddComponent<SpriteRenderer>();
                renderer.sprite = square;
                renderer.color = color;
                renderer.sortingOrder = -2000;
                if (lit != null) renderer.sharedMaterial = lit;
                ground.transform.localScale = new Vector3(26f, 16f, 1f);
                changes++;
            }

            return ground;
        }

        private static void EnsureStoryBounds(Scene scene, string name, ref int changes)
        {
            if (FindRoot(scene, name) != null)
            {
                return;
            }

            GameObject root = new GameObject(name);
            AddBoundsWall(root, new Vector2(-10.5f, 0f), new Vector2(2f, 16f));
            AddBoundsWall(root, new Vector2(10.5f, 0f), new Vector2(2f, 16f));
            AddBoundsWall(root, new Vector2(0f, 6.9f), new Vector2(24f, 2f));
            AddBoundsWall(root, new Vector2(0f, -6.9f), new Vector2(24f, 2f));
            changes++;
        }

        private static void EnsureGlobalLight(Scene scene, string name, Color color, float intensity, ref int changes)
        {
            Light2D light = FindComponentByName<Light2D>(scene, name);
            if (light != null)
            {
                return;
            }

            GameObject go = new GameObject(name);
            light = go.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Global;
            light.color = color;
            light.intensity = intensity;
            changes++;
        }

        private static Transform EnsureMarker(Scene scene, string name, Vector2 position, ref int changes)
        {
            GameObject go = FindRoot(scene, name);
            if (go == null)
            {
                go = new GameObject(name);
                go.transform.position = position;
                changes++;
            }

            return go.transform;
        }

        /// <summary>March jugable con los mismos datos que en el resto de escenas. La moral y el Resplandor son opcionales.</summary>
        private static PlayerController EnsureStoryMarch(
            Scene scene, Vector2 position, Sprite characterSprite, bool withMorality, bool withScrap, bool withRadiance,
            bool withMercy, ref int changes)
        {
            RunSession session = EnsureDataAsset<RunSession>(RunSessionAssetPath, ref changes);
            MoralityData moralityData = EnsureDataAsset<MoralityData>(MoralityDataFolder + "/DefaultMorality.asset", ref changes);
            MoralStyleData styleData = EnsureDataAsset<MoralStyleData>(MoralityDataFolder + "/DefaultMoralStyle.asset", ref changes);
            PlayerMercyData mercyData = EnsureDataAsset<PlayerMercyData>(PlayerDataFolder + "/DefaultPlayerMercy.asset", ref changes);
            PlayerRadianceData radianceData = EnsureDataAsset<PlayerRadianceData>(PlayerDataFolder + "/DefaultPlayerRadiance.asset", ref changes);
            HealthData playerHealthData = EnsureHealthData(DefaultPlayerHealthAssetPath, 50f, 0.6f, 8f, 0.12f, ref changes);

            PlayerController march = FindComponent<PlayerController>(scene);
            if (march == null)
            {
                GameObject go = CreateCharacter(characterSprite);
                go.transform.position = position;
                march = go.GetComponent<PlayerController>();
                changes++;
            }

            Health health = EnsureHealthComponent(march.gameObject, playerHealthData, ref changes);
            // Sin barra de vida en el mundo para March: su vida la pinta el HUD uGUI ("Setup HUD").
            AssignReference(march, "health", health, ref changes);

            PlayerMorality morality = march.GetComponent<PlayerMorality>();
            if (withMorality)
            {
                if (morality == null)
                {
                    morality = march.gameObject.AddComponent<PlayerMorality>();
                    changes++;
                }

                AssignReference(morality, "moralityData", moralityData, ref changes);
                AssignReference(morality, "styleData", styleData, ref changes);
                AssignReference(morality, "session", session, ref changes);
                AssignReference(march, "morality", morality, ref changes);
            }
            else
            {
                // Sin PlayerMorality: remate y perdón ocurren pero no mueven la moral.
                if (morality != null)
                {
                    UnityEngine.Object.DestroyImmediate(morality);
                    changes++;
                }

                AssignReference(march, "morality", null, ref changes);
            }

            AssignReference(march, "mercyData", withMercy ? mercyData : null, ref changes);
            AssignReference(march, "radianceData", withRadiance ? radianceData : null, ref changes);

            ScrapCollector collector = march.GetComponent<ScrapCollector>();
            if (withScrap && collector == null)
            {
                march.gameObject.AddComponent<ScrapCollector>();
                changes++;
            }
            else if (!withScrap && collector != null)
            {
                UnityEngine.Object.DestroyImmediate(collector);
                changes++;
            }

            return march;
        }

        // ------------------------------------------------------------------ Enemigos y marcas

        /// <summary>Crea un enemigo del Acto I: como Training_Attacker, pero con el sprite en un hijo "Visual".</summary>
        private static GameObject CreateAct1Enemy(string name, Vector2 position, Sprite characterSprite, Color color)
        {
            Material lit = LoadSpriteMaterial();

            GameObject go = new GameObject(name);
            go.transform.position = position;
            go.transform.localScale = new Vector3(2f, 2f, 1f);

            Rigidbody2D body = go.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Dynamic;
            body.gravityScale = 0f;
            body.constraints = RigidbodyConstraints2D.FreezeRotation;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;

            CapsuleCollider2D feet = go.AddComponent<CapsuleCollider2D>();
            ConfigureFeetCollider(feet, characterSprite);

            BoxCollider2D hurtbox = go.AddComponent<BoxCollider2D>();
            hurtbox.isTrigger = true;
            hurtbox.size = (Vector2)characterSprite.bounds.size * 0.8f;
            hurtbox.offset = Vector2.zero;

            CreateTelegraphLine(go.transform, "TelegraphOutline", lit);
            CreateTelegraphLine(go.transform, "TelegraphProgress", lit);

            GameObject visual = new GameObject(ActorVisualName);
            visual.transform.SetParent(go.transform, false);
            SpriteRenderer renderer = visual.AddComponent<SpriteRenderer>();
            renderer.sprite = characterSprite;
            renderer.color = color;
            if (lit != null) renderer.sharedMaterial = lit;

            go.AddComponent<TrainingAttacker>();
            return go;
        }

        private static TrainingAttacker EnsureAct1Enemy(
            Scene scene, string name, Vector2 position, Sprite characterSprite, Color color, TrainingAttackerData attackerData,
            HealthData healthData, Transform target, Color barColor, ref int changes)
        {
            GameObject go = FindRoot(scene, name);
            if (go == null)
            {
                go = CreateAct1Enemy(name, position, characterSprite, color);
                changes++;
            }

            TrainingAttacker attacker = go.GetComponent<TrainingAttacker>();
            SpriteRenderer visualRenderer = go.transform.Find(ActorVisualName).GetComponent<SpriteRenderer>();
            Health health = EnsureHealthComponent(go, healthData, ref changes);

            HealthBarPlaceholder bar = go.GetComponent<HealthBarPlaceholder>();
            if (bar == null)
            {
                bar = go.AddComponent<HealthBarPlaceholder>();
                SerializedObject created = new SerializedObject(bar);
                created.FindProperty("fillColor").colorValue = barColor;
                created.ApplyModifiedPropertiesWithoutUndo();
                changes++;
            }

            AssignReference(bar, "health", health, ref changes);
            AssignReference(bar, "characterRenderer", visualRenderer, ref changes);

            AssignReference(attacker, "data", attackerData, ref changes);
            AssignReference(attacker, "spriteRenderer", visualRenderer, ref changes);
            AssignReference(attacker, "body", go.GetComponent<Rigidbody2D>(), ref changes);
            AssignReference(attacker, "telegraphOutline", go.transform.Find("TelegraphOutline").GetComponent<LineRenderer>(), ref changes);
            AssignReference(attacker, "telegraphProgress", go.transform.Find("TelegraphProgress").GetComponent<LineRenderer>(), ref changes);
            AssignReference(attacker, "target", target, ref changes);
            AssignReference(attacker, "health", health, ref changes);
            return attacker;
        }

        /// <summary>Marcas pálidas como hijos del visual y componente PaleMarks en la raíz del actor.</summary>
        private static PaleMarks EnsurePaleMarks(
            GameObject actorRoot, Transform visualTransform, SpriteRenderer anchor, Sprite circle, Material unlit,
            Act1Data act1Data, float intensity, ref int changes)
        {
            Transform marksRoot = visualTransform.Find("Marks");
            if (marksRoot == null)
            {
                GameObject root = new GameObject("Marks");
                root.transform.SetParent(visualTransform, false);
                marksRoot = root.transform;
                for (int i = 0; i < PaleMarkSpots.Length; i++)
                {
                    CreateSpriteChild(marksRoot, "Mark_" + i, circle, Color.white, PaleMarkSpots[i].pos,
                        new Vector3(PaleMarkSpots[i].size, PaleMarkSpots[i].size, 1f), 1, unlit);
                }

                changes++;
            }

            SpriteRenderer[] renderers = new SpriteRenderer[PaleMarkSpots.Length];
            for (int i = 0; i < renderers.Length; i++)
            {
                renderers[i] = marksRoot.Find("Mark_" + i).GetComponent<SpriteRenderer>();
            }

            PaleMarks marks = actorRoot.GetComponent<PaleMarks>();
            if (marks == null)
            {
                marks = actorRoot.AddComponent<PaleMarks>();
                changes++;
            }

            AssignReference(marks, "data", act1Data, ref changes);
            AssignReference(marks, "anchor", anchor, ref changes);
            EnsureObjectArrayExact(marks, "marks", renderers, ref changes);
            EnsureFloat(marks, "intensity", intensity, ref changes);
            return marks;
        }

        private static BeggingVisual EnsureBeggingVisual(
            GameObject actorRoot, Act1Data act1Data, Transform visualTransform, TrainingAttacker attacker, ref int changes)
        {
            BeggingVisual begging = actorRoot.GetComponent<BeggingVisual>();
            if (begging == null)
            {
                begging = actorRoot.AddComponent<BeggingVisual>();
                changes++;
            }

            AssignReference(begging, "data", act1Data, ref changes);
            AssignReference(begging, "visual", visualTransform, ref changes);
            AssignReference(begging, "attacker", attacker, ref changes);
            return begging;
        }

        // ------------------------------------------------------------------ Escena Act1_Raid

        private static bool SetupRaidScene(ref int changes)
        {
            if (!OpenOrCreateStoryScene(Act1RaidScenePath, out Scene scene, out bool existed, ref changes))
            {
                return false;
            }

            int before = changes;

            // Los assets se cargan tras abrir la escena (el modo Single descarga assets no usados).
            Sprite square = EnsurePlaceholderSprite(SquareSpritePath, false, 32, ref changes);
            Sprite circle = EnsurePlaceholderSprite(CircleSpritePath, true, 64, ref changes);
            Sprite characterSprite = EnsureCharacterSprite();
            if (square == null || circle == null || characterSprite == null)
            {
                Debug.LogError("[DevSetup] Faltan sprites placeholder; Setup Act1 Story detenido.");
                return false;
            }

            RunSession session = EnsureDataAsset<RunSession>(RunSessionAssetPath, ref changes);
            CampLoopData loopData = EnsureDataAsset<CampLoopData>(CampLoopAssetPath, ref changes);
            KipData kipData = EnsureDataAsset<KipData>(KipAssetPath, ref changes);
            Act1Data act1Data = EnsureDataAsset<Act1Data>(Act1DataAssetPath, ref changes);
            MoralityData moralityData = EnsureDataAsset<MoralityData>(MoralityDataFolder + "/DefaultMorality.asset", ref changes);
            TrainingAttackerData commonData = EnsureDefaultTrainingAttackerData();
            TrainingAttackerData weightyData = EnsureWeightyAttackerData(commonData, ref changes);
            HealthData commonHealth = EnsureHealthData(Act1CommonHealthAssetPath, 40f, 0.25f, 6f, 0.1f, ref changes);
            HealthData weightyHealth = EnsureHealthData(Act1WeightyHealthAssetPath, 50f, 0.25f, 6f, 0.1f, ref changes);
            Material unlit = LoadUnlitMaterial();
            Material lit = LoadSpriteMaterial();

            // Escenario.
            if (!HasComponent<Camera>(scene))
            {
                CreateCampCamera();
                changes++;
            }

            EnsureGlobalLight(scene, RaidAmbientName, new Color(0.25f, 0.32f, 0.55f), 1f, ref changes);

            if (FindRoot(scene, RaidWarmLightName) == null)
            {
                GameObject warm = new GameObject(RaidWarmLightName);
                warm.transform.position = new Vector3(-1.8f, 1.2f, 0f);
                Light2D light = warm.AddComponent<Light2D>();
                light.lightType = Light2D.LightType.Point;
                light.color = new Color(1f, 0.61f, 0.26f);
                light.intensity = 1.2f;
                light.pointLightOuterRadius = 3f;
                light.pointLightInnerRadius = 0.5f;
                changes++;
            }

            EnsureGround(scene, RaidGroundName, square, lit, new Color(0.09f, 0.1f, 0.13f), ref changes);
            if (FindRoot(scene, RaidRuinsName) == null)
            {
                GameObject ruins = new GameObject(RaidRuinsName);
                (Vector2 pos, Vector2 size, float shade)[] blocks =
                {
                    (new Vector2(-2f, 4.3f), new Vector2(3f, 1.2f), 0.2f),
                    (new Vector2(6f, -4.4f), new Vector2(2.5f, 1f), 0.18f),
                    (new Vector2(-7.5f, -4.3f), new Vector2(2f, 1f), 0.22f)
                };

                for (int i = 0; i < blocks.Length; i++)
                {
                    SpriteRenderer renderer = CreateSpriteChild(ruins.transform, "Ruin_" + (i + 1), square,
                        new Color(blocks[i].shade, blocks[i].shade * 0.95f, blocks[i].shade * 1.05f), blocks[i].pos,
                        new Vector3(blocks[i].size.x, blocks[i].size.y, 1f), Mathf.RoundToInt(-blocks[i].pos.y * 100f), lit);
                    renderer.gameObject.AddComponent<BoxCollider2D>().size = Vector2.one;
                }

                changes++;
            }

            EnsureStoryBounds(scene, RaidBoundsName, ref changes);

            // March (con moral: aquí se aplica como siempre), Kip y chatarra.
            PlayerController march = EnsureStoryMarch(scene, RaidMarchStart, characterSprite, true, true, true, true, ref changes);
            PlayerMorality morality = march.GetComponent<PlayerMorality>();
            Health marchHealth = march.GetComponent<Health>();

            System.Collections.Generic.List<UnityEngine.Object> pickups = new System.Collections.Generic.List<UnityEngine.Object>();
            for (int i = 0; i < RaidStoryScrapPositions.Length; i++)
            {
                string scrapName = Act1RaidScrapPrefix + (i + 1);
                GameObject go = FindRoot(scene, scrapName);
                if (go == null)
                {
                    go = CreateScrapPickup(scrapName, RaidStoryScrapPositions[i], circle);
                    changes++;
                }

                ScrapPickup pickup = go.GetComponent<ScrapPickup>();
                AssignReference(pickup, "session", session, ref changes);
                pickups.Add(pickup);
            }

            // Enemigos: primero uno común; el enemigo con peso empieza inactivo (lo activa Act1RaidDirector).
            TrainingAttacker common = EnsureAct1Enemy(scene, RaidCommonEnemyName, RaidCommonPosition, characterSprite,
                new Color(0.75f, 0.45f, 0.85f), commonData, commonHealth, march.transform, new Color(0.85f, 0.15f, 0.15f), ref changes);

            TrainingAttacker weighty = EnsureAct1Enemy(scene, RaidWeightyEnemyName, RaidWeightyPosition, characterSprite,
                new Color(0.55f, 0.4f, 0.36f), weightyData, weightyHealth, march.transform, new Color(0.85f, 0.15f, 0.15f), ref changes);
            Transform weightyVisual = weighty.transform.Find(ActorVisualName);
            SpriteRenderer weightyRenderer = weightyVisual.GetComponent<SpriteRenderer>();
            EnsurePaleMarks(weighty.gameObject, weightyVisual, weightyRenderer, circle, unlit, act1Data, 1f, ref changes);
            EnsureBeggingVisual(weighty.gameObject, act1Data, weightyVisual, weighty, ref changes);
            EnsureActive(weighty.gameObject, false, ref changes);

            // Kip acompaña (igual que en TestLighting).
            KipCompanion kip = FindComponent<KipCompanion>(scene);
            if (kip == null)
            {
                kip = CreateKip(circle, RaidMarchStart + new Vector2(-1f, -1.5f));
                changes++;
            }

            AssignKipReferences(kip, kipData, march, ref changes);
            EnsureObjectArrayExact(kip, "threatSources", new UnityEngine.Object[] { common, weighty }, ref changes);
            EnsureObjectArrayExact(kip, "scavengeTargets", pickups.ToArray(), ref changes);

            // Cámara lenta de 1 s del enemigo con peso (existente).
            WeightyMercySlowMotion slowMotion = FindComponent<WeightyMercySlowMotion>(scene);
            if (slowMotion == null)
            {
                slowMotion = new GameObject(RaidSlowMotionName).AddComponent<WeightyMercySlowMotion>();
                changes++;
            }

            AssignReference(slowMotion, "data", moralityData, ref changes);
            EnsureObjectArray(slowMotion, "targets", weighty, ref changes);

            // Fundido, muerte (rescate a Camp) y salida neutra al flashback.
            ScreenFadePlaceholder fade = FindComponentByName<ScreenFadePlaceholder>(scene, RaidFadeName);
            if (fade == null)
            {
                fade = new GameObject(RaidFadeName).AddComponent<ScreenFadePlaceholder>();
                changes++;
            }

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

            // Disparador neutro (sin texto): salida tipo SceneExit con override a Act1_Flashback. El destino Camp
            // hace que al cruzarla la chatarra pase al alijo (EndRaidAlive) como en una salida normal.
            SceneExit exit = FindComponentByName<SceneExit>(scene, RaidFlashbackExitName);
            if (exit == null)
            {
                exit = CreateSceneExit(RaidFlashbackExitName, RaidExitPosition, square, unlit, new Color(0.62f, 0.64f, 0.7f, 0.6f));
                changes++;
            }

            AssignReference(exit, "loopData", loopData, ref changes);
            AssignReference(exit, "playerBody", march.GetComponent<Rigidbody2D>(), ref changes);
            AssignReference(exit, "session", session, ref changes);
            AssignReference(exit, "fade", fade, ref changes);
            EnsureEnum(exit, "destination", (int)SceneExit.Destination.Camp, ref changes);
            EnsureActive(exit.gameObject, false, ref changes);

            // Director de la historia (BeginRaid, aparición del enemigo con peso y registro de la decisión).
            Act1RaidDirector director = FindComponent<Act1RaidDirector>(scene);
            if (director == null)
            {
                director = new GameObject(RaidStoryDirectorName).AddComponent<Act1RaidDirector>();
                changes++;
            }

            AssignReference(director, "session", session, ref changes);
            AssignReference(director, "data", act1Data, ref changes);
            AssignReference(director, "playerMorality", morality, ref changes);
            AssignReference(director, "commonEnemy", common, ref changes);
            AssignReference(director, "weightyEnemy", weighty, ref changes);
            AssignReference(director, "flashbackExit", exit, ref changes);

            EnsureCameraFollow(scene, Act1RaidScenePath, ref changes);
            EnsureRaidPolish(scene, ref changes);
            return SaveStoryScene(scene, Act1RaidScenePath, existed, before, changes);
        }

        // ------------------------------------------------------------------ Escena Act1_Flashback

        private static bool SetupFlashbackScene(ref int changes)
        {
            if (!OpenOrCreateStoryScene(Act1FlashbackScenePath, out Scene scene, out bool existed, ref changes))
            {
                return false;
            }

            int before = changes;

            Sprite square = EnsurePlaceholderSprite(SquareSpritePath, false, 32, ref changes);
            Sprite circle = EnsurePlaceholderSprite(CircleSpritePath, true, 64, ref changes);
            Sprite characterSprite = EnsureCharacterSprite();
            if (square == null || circle == null || characterSprite == null)
            {
                Debug.LogError("[DevSetup] Faltan sprites placeholder; Setup Act1 Story detenido.");
                return false;
            }

            RunSession session = EnsureDataAsset<RunSession>(RunSessionAssetPath, ref changes);
            CampLoopData loopData = EnsureDataAsset<CampLoopData>(CampLoopAssetPath, ref changes);
            Act1Data act1Data = EnsureDataAsset<Act1Data>(Act1DataAssetPath, ref changes);
            TrainingAttackerData commonData = EnsureDefaultTrainingAttackerData();
            HealthData commonHealth = EnsureHealthData(Act1CommonHealthAssetPath, 40f, 0.25f, 6f, 0.1f, ref changes);
            PlayerParryData parryData = EnsureDefaultParryData();
            Material unlit = LoadUnlitMaterial();
            Material lit = LoadSpriteMaterial();

            // Escenario nítido con tinte distinto al presente (luz global cálida; el color real lo aplica el director).
            if (!HasComponent<Camera>(scene))
            {
                CreateCampCamera();
                FindComponent<Camera>(scene).backgroundColor = new Color(0.22f, 0.17f, 0.12f);
                changes++;
            }

            EnsureGlobalLight(scene, FlashbackTintLightName, act1Data.FlashbackTintColor, act1Data.FlashbackTintIntensity, ref changes);
            Light2D tintLight = FindComponentByName<Light2D>(scene, FlashbackTintLightName);
            EnsureGround(scene, FlashbackGroundName, square, lit, new Color(0.38f, 0.32f, 0.26f), ref changes);
            EnsureStoryBounds(scene, FlashbackBoundsName, ref changes);

            // March: mismo PlayerController y mismo parry; SIN PlayerMorality (la moral no cambia en el flashback),
            // sin Resplandor ni chatarra. Kip no está.
            PlayerController march = EnsureStoryMarch(scene, FlashbackMarchStart, characterSprite, false, false, false, true, ref changes);
            Health marchHealth = march.GetComponent<Health>();
            PlayerFeedbackTint marchTint = march.GetComponent<PlayerFeedbackTint>();

            // Enemigos comunes.
            System.Collections.Generic.List<UnityEngine.Object> enemies = new System.Collections.Generic.List<UnityEngine.Object>();
            for (int i = 0; i < FlashbackEnemyPositions.Length; i++)
            {
                TrainingAttacker enemy = EnsureAct1Enemy(scene, FlashbackEnemyPrefix + (i + 1), FlashbackEnemyPositions[i],
                    characterSprite, new Color(0.75f, 0.45f, 0.85f), commonData, commonHealth, march.transform,
                    new Color(0.85f, 0.15f, 0.15f), ref changes);
                enemies.Add(enemy);
            }

            // Malen: aliada placeholder con marcas pálidas más leves (PROPUESTA; la intensidad la aplica MalenAlly).
            GameObject malenGo = FindRoot(scene, FlashbackMalenName);
            if (malenGo == null)
            {
                malenGo = CreateMalenActor(FlashbackMalenName, FlashbackMalenStart, characterSprite, lit);
                changes++;
            }

            SpriteRenderer malenRenderer = malenGo.GetComponent<SpriteRenderer>();
            PaleMarks malenMarks = EnsurePaleMarks(malenGo, malenGo.transform, malenRenderer, circle, unlit, act1Data,
                act1Data.MalenFlashbackMarksFactor, ref changes);

            MalenAlly malen = malenGo.GetComponent<MalenAlly>();
            if (malen == null)
            {
                malen = malenGo.AddComponent<MalenAlly>();
                changes++;
            }

            AssignReference(malen, "data", act1Data, ref changes);
            AssignReference(malen, "parryData", parryData, ref changes);
            AssignReference(malen, "parryColors", marchTint, ref changes);
            AssignReference(malen, "visual", malenRenderer, ref changes);
            AssignReference(malen, "marks", malenMarks, ref changes);
            EnsureObjectArrayExact(malen, "enemies", enemies.ToArray(), ref changes);

            // Fundido y director.
            ScreenFadePlaceholder fade = FindComponentByName<ScreenFadePlaceholder>(scene, FlashbackFadeName);
            if (fade == null)
            {
                fade = new GameObject(FlashbackFadeName).AddComponent<ScreenFadePlaceholder>();
                changes++;
            }

            FlashbackDirector director = FindComponent<FlashbackDirector>(scene);
            if (director == null)
            {
                director = new GameObject(FlashbackDirectorName).AddComponent<FlashbackDirector>();
                changes++;
            }

            AssignReference(director, "session", session, ref changes);
            AssignReference(director, "data", act1Data, ref changes);
            AssignReference(director, "loopData", loopData, ref changes);
            AssignReference(director, "marchHealth", marchHealth, ref changes);
            AssignReference(director, "fade", fade, ref changes);
            AssignReference(director, "tintLight", tintLight, ref changes);
            EnsureObjectArrayExact(director, "enemies", enemies.ToArray(), ref changes);

            EnsureCameraFollow(scene, Act1FlashbackScenePath, ref changes);
            return SaveStoryScene(scene, Act1FlashbackScenePath, existed, before, changes);
        }

        /// <summary>Malen como figura placeholder: el sprite de personaje con un tinte propio y escala 2 (sin colisión).</summary>
        private static GameObject CreateMalenActor(string name, Vector2 position, Sprite characterSprite, Material lit)
        {
            GameObject go = new GameObject(name);
            go.transform.position = position;
            go.transform.localScale = new Vector3(2f, 2f, 1f);

            SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = characterSprite;
            renderer.color = new Color(0.95f, 0.62f, 0.55f);
            if (lit != null) renderer.sharedMaterial = lit;
            return go;
        }

        // ------------------------------------------------------------------ Escena Act1_Closing

        private static bool SetupClosingScene(ref int changes)
        {
            if (!OpenOrCreateStoryScene(Act1ClosingScenePath, out Scene scene, out bool existed, ref changes))
            {
                return false;
            }

            int before = changes;

            Sprite square = EnsurePlaceholderSprite(SquareSpritePath, false, 32, ref changes);
            Sprite circle = EnsurePlaceholderSprite(CircleSpritePath, true, 64, ref changes);
            Sprite characterSprite = EnsureCharacterSprite();
            if (square == null || circle == null || characterSprite == null)
            {
                Debug.LogError("[DevSetup] Faltan sprites placeholder; Setup Act1 Story detenido.");
                return false;
            }

            RunSession session = EnsureDataAsset<RunSession>(RunSessionAssetPath, ref changes);
            CampLoopData loopData = EnsureDataAsset<CampLoopData>(CampLoopAssetPath, ref changes);
            KipData kipData = EnsureDataAsset<KipData>(KipAssetPath, ref changes);
            Act1Data act1Data = EnsureDataAsset<Act1Data>(Act1DataAssetPath, ref changes);
            Material unlit = LoadUnlitMaterial();
            Material lit = LoadSpriteMaterial();

            if (!HasComponent<Camera>(scene))
            {
                CreateCampCamera();
                changes++;
            }

            EnsureGlobalLight(scene, ClosingAmbientName, new Color(0.3f, 0.34f, 0.55f), 1f, ref changes);
            EnsureGround(scene, ClosingGroundName, square, lit, new Color(0.1f, 0.1f, 0.12f), ref changes);
            EnsureStoryBounds(scene, ClosingBoundsName, ref changes);

            // March jugable (sin enemigos, sin piedad ni Resplandor) y Kip siguiéndolo.
            PlayerController march = EnsureStoryMarch(scene, ClosingMarchStart, characterSprite, false, false, false, false, ref changes);

            KipCompanion kip = FindComponent<KipCompanion>(scene);
            if (kip == null)
            {
                kip = CreateKip(circle, ClosingMarchStart + new Vector2(-1f, -1.5f));
                changes++;
            }

            AssignKipReferences(kip, kipData, march, ref changes);
            EnsureObjectArrayExact(kip, "threatSources", new UnityEngine.Object[0], ref changes);
            EnsureObjectArrayExact(kip, "scavengeTargets", new UnityEngine.Object[0], ref changes);

            // Malen, con marcas pálidas.
            GameObject malenGo = FindRoot(scene, ClosingMalenName);
            if (malenGo == null)
            {
                malenGo = CreateMalenActor(ClosingMalenName, ClosingMalenPosition, characterSprite, lit);
                changes++;
            }

            SpriteRenderer malenRenderer = malenGo.GetComponent<SpriteRenderer>();
            EnsurePaleMarks(malenGo, malenGo.transform, malenRenderer, circle, unlit, act1Data, 1f, ref changes);

            // Persona quemada por el Resplandor, arrodillada (visual hijo para poder encogerlo).
            GameObject personGo = FindRoot(scene, ClosingPersonName);
            if (personGo == null)
            {
                personGo = new GameObject(ClosingPersonName);
                personGo.transform.position = ClosingPersonPosition;
                GameObject visualGo = new GameObject(ActorVisualName);
                visualGo.transform.SetParent(personGo.transform, false);
                visualGo.transform.localScale = new Vector3(2f, 2f, 1f);
                SpriteRenderer sr = visualGo.AddComponent<SpriteRenderer>();
                sr.sprite = characterSprite;
                sr.color = new Color(0.55f, 0.42f, 0.38f);
                if (lit != null) sr.sharedMaterial = lit;
                changes++;
            }

            Transform personVisual = personGo.transform.Find(ActorVisualName);
            SpriteRenderer personRenderer = personVisual.GetComponent<SpriteRenderer>();
            EnsurePaleMarks(personGo, personVisual, personRenderer, circle, unlit, act1Data, 1f, ref changes);
            BeggingVisual personKneel = EnsureBeggingVisual(personGo, act1Data, personVisual, null, ref changes);

            Transform malenExit = EnsureMarker(scene, ClosingMalenExitName, ClosingMalenExit, ref changes);
            Transform personExit = EnsureMarker(scene, ClosingPersonExitName, ClosingPersonExit, ref changes);

            // Textos placeholder y fundido.
            ClosingSubtitle subtitle = FindComponentByName<ClosingSubtitle>(scene, ClosingSubtitleName);
            if (subtitle == null)
            {
                subtitle = new GameObject(ClosingSubtitleName).AddComponent<ClosingSubtitle>();
                changes++;
            }

            ClosingSubtitle endCard = FindComponentByName<ClosingSubtitle>(scene, ClosingEndCardName);
            if (endCard == null)
            {
                endCard = new GameObject(ClosingEndCardName).AddComponent<ClosingSubtitle>();
                changes++;
            }

            EnsureBool(endCard, "centered", true, ref changes);
            EnsureInt(endCard, "fontSize", 40, ref changes);

            ScreenFadePlaceholder fade = FindComponentByName<ScreenFadePlaceholder>(scene, ClosingFadeName);
            if (fade == null)
            {
                fade = new GameObject(ClosingFadeName).AddComponent<ScreenFadePlaceholder>();
                changes++;
            }

            Act1ClosingDirector director = FindComponent<Act1ClosingDirector>(scene);
            if (director == null)
            {
                director = new GameObject(ClosingDirectorName).AddComponent<Act1ClosingDirector>();
                changes++;
            }

            AssignReference(director, "session", session, ref changes);
            AssignReference(director, "data", act1Data, ref changes);
            AssignReference(director, "loopData", loopData, ref changes);
            AssignReference(director, "march", march, ref changes);
            AssignReference(director, "zone", personGo.transform, ref changes);
            AssignReference(director, "malen", malenGo.transform, ref changes);
            AssignReference(director, "malenRenderer", malenRenderer, ref changes);
            AssignReference(director, "malenExitPoint", malenExit, ref changes);
            AssignReference(director, "person", personGo.transform, ref changes);
            AssignReference(director, "personVisual", personVisual, ref changes);
            AssignReference(director, "personRenderer", personRenderer, ref changes);
            AssignReference(director, "personKneel", personKneel, ref changes);
            AssignReference(director, "personExitPoint", personExit, ref changes);
            AssignReference(director, "subtitle", subtitle, ref changes);
            AssignReference(director, "endCard", endCard, ref changes);
            AssignReference(director, "fade", fade, ref changes);

            EnsureCameraFollow(scene, Act1ClosingScenePath, ref changes);
            return SaveStoryScene(scene, Act1ClosingScenePath, existed, before, changes);
        }
    }
}
