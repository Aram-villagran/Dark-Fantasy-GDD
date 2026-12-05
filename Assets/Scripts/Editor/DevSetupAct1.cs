using System.Collections.Generic;
using DarkFantasyGD.Camp;
using DarkFantasyGD.Core;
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
    /// Parte de DevSetup para el Acto I (Encargo 1): escena de apertura jugando como Kip y, en Camp, la visión
    /// de Tessa y el enrutado de la salida. Idempotente: la segunda ejecución da "0 cambio(s)".
    /// </summary>
    public static partial class DevSetup
    {
        public const string Act1OpeningScenePath = LevelsFolder + "/Act1_Opening.unity";
        public const string StoryDataFolder = "Assets/Data/Story";
        public const string Act1DataAssetPath = StoryDataFolder + "/DefaultAct1.asset";

        public const string OpeningGroundName = "Opening_Ground";
        public const string OpeningAmbientName = "Opening_AmbientLight";
        public const string OpeningRuinsName = "Opening_Ruins";
        public const string OpeningRubbleName = "Opening_Rubble";
        public const string OpeningBoundsName = "Opening_Bounds";
        public const string OpeningKipName = "Opening_Kip";
        public const string OpeningMarchName = "Opening_March";
        public const string OpeningShelterName = "Opening_Shelter";
        public const string OpeningDirectorName = "Opening_Director";
        public const string OpeningFadeName = "Opening_Fade";
        public const string OpeningScrapPrefix = "Opening_Scrap_";

        public const string CampVisionName = "Camp_FirstVision";
        public const string CampVisionViewName = "Camp_VisionView";
        public const string CampRouterName = "Camp_Act1Router";

        private const int VisionLayerCount = 3;
        private const int VisionSproutsPerLayer = 4;
        private const int VisionSortingBase = 30000;

        private static readonly Vector2[] OpeningScrapPositions =
        {
            new Vector2(-4.5f, -2f),
            new Vector2(1.5f, -3.2f),
            new Vector2(2f, 1.5f)
        };

        // Decorado de ruinas: posición, tamaño, color y si bloquea el paso.
        private static readonly (Vector2 pos, Vector2 size, float shade, bool solid)[] OpeningRuinBlocks =
        {
            (new Vector2(-6f, 4f), new Vector2(3.2f, 1.2f), 0.22f, true),
            (new Vector2(-2.5f, 4.7f), new Vector2(2f, 1f), 0.18f, true),
            (new Vector2(3.5f, 4.3f), new Vector2(2.8f, 1.4f), 0.24f, true),
            (new Vector2(8f, 2.8f), new Vector2(1.6f, 2.4f), 0.2f, true),
            (new Vector2(-6.5f, -3.8f), new Vector2(2.4f, 1.2f), 0.2f, true),
            (new Vector2(1f, -5f), new Vector2(3f, 1f), 0.17f, true),
            (new Vector2(5f, -4f), new Vector2(1.2f, 0.8f), 0.23f, false),
            (new Vector2(-1f, -1f), new Vector2(0.9f, 0.5f), 0.19f, false)
        };

        // ------------------------------------------------------------------ Menú principal

        /// <summary>Crea o completa Act1_Opening, y añade al Camp la visión de Tessa y el enrutado de salida.</summary>
        [MenuItem("DarkFantasyGD/Setup Act1 Opening")]
        public static void SetupAct1Opening()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                Debug.Log("[DevSetup] Operación cancelada: hay escenas sin guardar.");
                return;
            }

            int changes = 0;

            // El Camp debe existir antes de añadirle las piezas del Acto I.
            if (!System.IO.File.Exists(CampScenePath))
            {
                SetupCampScene();
                changes++;
            }

            if (!SetupOpeningScene(ref changes))
            {
                return;
            }

            if (!SetupCampStory(ref changes))
            {
                return;
            }

            if (EnsureSceneInBuild(Act1OpeningScenePath))
            {
                changes++;
            }

            Debug.Log($"[DevSetup] Setup Act1 Opening: {changes} cambio(s) aplicados.");
        }

        // ------------------------------------------------------------------ Escena Act1_Opening

        private static bool SetupOpeningScene(ref int changes)
        {
            bool exists = System.IO.File.Exists(Act1OpeningScenePath);
            EnsureFolder(LevelsFolder);

            Scene scene = exists
                ? EditorSceneManager.OpenScene(Act1OpeningScenePath, OpenSceneMode.Single)
                : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            if (!scene.IsValid() || !scene.isLoaded)
            {
                Debug.LogError($"[DevSetup] No se pudo abrir/crear la escena '{Act1OpeningScenePath}'.");
                return false;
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
                Debug.LogError("[DevSetup] Faltan sprites placeholder; Setup Act1 Opening detenido.");
                return false;
            }

            RunSession session = EnsureDataAsset<RunSession>(RunSessionAssetPath, ref changes);
            CampLoopData loopData = EnsureDataAsset<CampLoopData>(CampLoopAssetPath, ref changes);
            Act1Data act1Data = EnsureDataAsset<Act1Data>(Act1DataAssetPath, ref changes);
            Material unlit = LoadUnlitMaterial();
            Material lit = LoadSpriteMaterial();

            if (!HasComponent<Camera>(scene))
            {
                CreateCampCamera();
                changes++;
            }

            Light2D ambient = FindComponentByName<Light2D>(scene, OpeningAmbientName);
            if (ambient == null)
            {
                GameObject go = new GameObject(OpeningAmbientName);
                ambient = go.AddComponent<Light2D>();
                ambient.lightType = Light2D.LightType.Global;
                ambient.color = new Color(0.4f, 0.43f, 0.6f);
                ambient.intensity = 0.8f;
                changes++;
            }

            if (FindRoot(scene, OpeningGroundName) == null)
            {
                GameObject ground = new GameObject(OpeningGroundName);
                SpriteRenderer renderer = ground.AddComponent<SpriteRenderer>();
                renderer.sprite = square;
                renderer.color = new Color(0.1f, 0.1f, 0.12f);
                renderer.sortingOrder = -2000;
                if (lit != null) renderer.sharedMaterial = lit;
                ground.transform.localScale = new Vector3(26f, 16f, 1f);
                changes++;
            }

            if (FindRoot(scene, OpeningRuinsName) == null)
            {
                CreateOpeningRuins(square, lit);
                changes++;
            }

            if (FindRoot(scene, OpeningBoundsName) == null)
            {
                CreateOpeningBounds();
                changes++;
            }

            // Chatarra (se recoge al tocarla).
            for (int i = 0; i < OpeningScrapPositions.Length; i++)
            {
                string name = OpeningScrapPrefix + (i + 1);
                GameObject go = FindRoot(scene, name);
                if (go == null)
                {
                    go = CreateScrapPickup(name, OpeningScrapPositions[i], circle);
                    changes++;
                }

                AssignReference(go.GetComponent<ScrapPickup>(), "session", session, ref changes);
            }

            // Refugio (marcador en el borde izquierdo de la escena).
            GameObject shelter = FindRoot(scene, OpeningShelterName);
            if (shelter == null)
            {
                shelter = CreateOpeningShelter(square, unlit);
                changes++;
            }

            // March, medio muerto bajo los escombros.
            OpeningMarchFigure marchFigure = FindComponent<OpeningMarchFigure>(scene);
            if (marchFigure == null)
            {
                marchFigure = CreateOpeningMarch(characterSprite, circle, square, unlit, lit);
                changes++;
            }

            AssignReference(marchFigure, "data", act1Data, ref changes);
            AssignReference(marchFigure, "body", marchFigure.transform.Find("Body").GetComponent<SpriteRenderer>(), ref changes);
            AssignReference(marchFigure, "halo", marchFigure.transform.Find("Halo").GetComponent<SpriteRenderer>(), ref changes);
            AssignReference(marchFigure, "glowLight", marchFigure.transform.Find("GlowLight").GetComponent<Light2D>(), ref changes);

            // Kip jugable.
            KipPlayerController kip = FindComponent<KipPlayerController>(scene);
            if (kip == null)
            {
                kip = CreateOpeningKip(circle, lit);
                changes++;
            }

            AssignReference(kip, "data", act1Data, ref changes);
            AssignReference(kip, "inputReader", kip.GetComponent<PlayerInputReader>(), ref changes);
            AssignReference(kip, "visual", kip.GetComponent<SpriteRenderer>(), ref changes);

            // Fundido y director.
            ScreenFadePlaceholder fade = FindComponentByName<ScreenFadePlaceholder>(scene, OpeningFadeName);
            if (fade == null)
            {
                fade = new GameObject(OpeningFadeName).AddComponent<ScreenFadePlaceholder>();
                changes++;
            }

            Act1OpeningDirector director = FindComponent<Act1OpeningDirector>(scene);
            if (director == null)
            {
                director = new GameObject(OpeningDirectorName).AddComponent<Act1OpeningDirector>();
                changes++;
            }

            AssignReference(director, "session", session, ref changes);
            AssignReference(director, "loopData", loopData, ref changes);
            AssignReference(director, "data", act1Data, ref changes);
            AssignReference(director, "kip", kip, ref changes);
            AssignReference(director, "marchBody", marchFigure.transform, ref changes);
            AssignReference(director, "shelterPoint", shelter.transform, ref changes);
            AssignReference(director, "fade", fade, ref changes);

            EnsureCameraFollow(scene, Act1OpeningScenePath, ref changes);

            if (!exists)
            {
                if (!EditorSceneManager.SaveScene(scene, Act1OpeningScenePath))
                {
                    Debug.LogError($"[DevSetup] No se pudo guardar '{Act1OpeningScenePath}'.");
                    return false;
                }
            }
            else if (changes > 0)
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

        private static void CreateOpeningRuins(Sprite square, Material lit)
        {
            GameObject root = new GameObject(OpeningRuinsName);
            for (int i = 0; i < OpeningRuinBlocks.Length; i++)
            {
                var block = OpeningRuinBlocks[i];
                float shade = block.shade;
                SpriteRenderer renderer = CreateSpriteChild(
                    root.transform, "Ruin_" + (i + 1), square, new Color(shade, shade * 0.95f, shade * 1.05f),
                    block.pos, new Vector3(block.size.x, block.size.y, 1f), Mathf.RoundToInt(-block.pos.y * 100f), lit);
                if (block.solid)
                {
                    BoxCollider2D collider = renderer.gameObject.AddComponent<BoxCollider2D>();
                    collider.size = Vector2.one;
                }
            }
        }

        private static void CreateOpeningBounds()
        {
            GameObject root = new GameObject(OpeningBoundsName);
            AddBoundsWall(root, new Vector2(-10.5f, 0f), new Vector2(2f, 16f));
            AddBoundsWall(root, new Vector2(10.5f, 0f), new Vector2(2f, 16f));
            AddBoundsWall(root, new Vector2(0f, 6.9f), new Vector2(24f, 2f));
            AddBoundsWall(root, new Vector2(0f, -6.9f), new Vector2(24f, 2f));
        }

        private static void AddBoundsWall(GameObject root, Vector2 center, Vector2 size)
        {
            BoxCollider2D collider = root.AddComponent<BoxCollider2D>();
            collider.offset = center;
            collider.size = size;
        }

        private static GameObject CreateOpeningShelter(Sprite square, Material unlit)
        {
            GameObject root = new GameObject(OpeningShelterName);
            root.transform.position = new Vector3(-8f, 0f, 0f);

            CreateSpriteChild(root.transform, "Marker", square, new Color(0.8f, 0.65f, 0.4f, 0.55f),
                Vector2.zero, new Vector3(0.5f, 5f, 1f), -900, unlit);

            GameObject lightGo = new GameObject("ShelterLight");
            lightGo.transform.SetParent(root.transform, false);
            lightGo.transform.localPosition = new Vector3(0.6f, 0f, 0f);
            Light2D light = lightGo.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Point;
            light.color = new Color(1f, 0.7f, 0.4f);
            light.intensity = 0.9f;
            light.pointLightInnerRadius = 0.3f;
            light.pointLightOuterRadius = 3.5f;
            return root;
        }

        private static OpeningMarchFigure CreateOpeningMarch(
            Sprite characterSprite, Sprite circle, Sprite square, Material unlit, Material lit)
        {
            GameObject root = new GameObject(OpeningMarchName);
            Vector3 position = new Vector3(6f, -1.5f, 0f);
            root.transform.position = position;

            // Figura oscura tendida (visual girado 90 grados, como el March tendido de Camp).
            SpriteRenderer body = CreateSpriteChild(root.transform, "Body", characterSprite,
                new Color(0.12f, 0.12f, 0.16f), Vector2.zero, new Vector3(2f, 2f, 1f), 0, lit);
            body.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);

            CreateSpriteChild(root.transform, "Halo", circle, new Color(0.82f, 0.9f, 1f, 0.3f),
                Vector2.zero, new Vector3(3.2f, 3.2f, 1f), -1, unlit);

            GameObject lightGo = new GameObject("GlowLight");
            lightGo.transform.SetParent(root.transform, false);
            Light2D light = lightGo.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Point;
            light.color = new Color(0.82f, 0.9f, 1f);
            light.intensity = 0.8f;
            light.pointLightInnerRadius = 0.2f;
            light.pointLightOuterRadius = 2.8f;

            // Escombros encima del punto donde yace (no siguen a March al arrastrarlo).
            GameObject rubble = new GameObject(OpeningRubbleName);
            int order = Mathf.RoundToInt(-position.y * 100f) + 20;
            CreateSpriteChild(rubble.transform, "Rubble_1", square, new Color(0.17f, 0.16f, 0.18f),
                position + new Vector3(-0.35f, -0.1f, 0f), new Vector3(1.1f, 0.5f, 1f), order, lit)
                .transform.localRotation = Quaternion.Euler(0f, 0f, 12f);
            CreateSpriteChild(rubble.transform, "Rubble_2", square, new Color(0.21f, 0.2f, 0.22f),
                position + new Vector3(0.45f, 0.05f, 0f), new Vector3(0.8f, 0.45f, 1f), order + 1, lit)
                .transform.localRotation = Quaternion.Euler(0f, 0f, -18f);
            CreateSpriteChild(rubble.transform, "Rubble_3", square, new Color(0.15f, 0.15f, 0.17f),
                position + new Vector3(0.05f, -0.3f, 0f), new Vector3(0.6f, 0.35f, 1f), order + 2, lit);

            return root.AddComponent<OpeningMarchFigure>();
        }

        private static KipPlayerController CreateOpeningKip(Sprite circle, Material lit)
        {
            GameObject go = new GameObject(OpeningKipName);
            go.transform.position = new Vector3(-3.5f, 1.5f, 0f);
            go.transform.localScale = new Vector3(0.9f, 0.9f, 1f);

            SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = circle;
            renderer.color = new Color(0.8f, 0.65f, 0.4f);
            if (lit != null) renderer.sharedMaterial = lit;

            Rigidbody2D body = go.AddComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.constraints = RigidbodyConstraints2D.FreezeRotation;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            // Collider en los pies (el cuerpo visual no colisiona).
            CircleCollider2D feet = go.AddComponent<CircleCollider2D>();
            feet.radius = 0.28f;
            feet.offset = new Vector2(0f, -0.15f);

            go.AddComponent<ScrapCollector>();
            go.AddComponent<PlayerInputReader>();
            return go.AddComponent<KipPlayerController>();
        }

        // ------------------------------------------------------------------ Camp: visión y enrutado

        private static bool SetupCampStory(ref int changes)
        {
            Scene scene = EditorSceneManager.OpenScene(CampScenePath, OpenSceneMode.Single);
            if (!scene.IsValid() || !scene.isLoaded)
            {
                Debug.LogError($"[DevSetup] No se pudo abrir la escena '{CampScenePath}'.");
                return false;
            }

            int before = changes;
            Sprite square = EnsurePlaceholderSprite(SquareSpritePath, false, 32, ref changes);
            Sprite circle = EnsurePlaceholderSprite(CircleSpritePath, true, 64, ref changes);
            RunSession session = EnsureDataAsset<RunSession>(RunSessionAssetPath, ref changes);
            Act1Data act1Data = EnsureDataAsset<Act1Data>(Act1DataAssetPath, ref changes);
            Material unlit = LoadUnlitMaterial();

            PlayerController march = FindComponent<PlayerController>(scene);
            SceneExit exit = FindComponent<SceneExit>(scene);
            if (march == null || exit == null || square == null || circle == null)
            {
                Debug.LogError("[DevSetup] Camp incompleto (March o salida): ejecuta Setup Camp Scene.");
                return false;
            }

            // Visuales de la visión (raíz inactiva).
            GameObject view = FindRoot(scene, CampVisionViewName);
            if (view == null)
            {
                view = CreateVisionView(square, circle, unlit);
                changes++;
            }

            List<UnityEngine.Object> layers = new List<UnityEngine.Object>();
            List<UnityEngine.Object> tessa = new List<UnityEngine.Object>();
            List<UnityEngine.Object> sprouts = new List<UnityEngine.Object>();
            List<UnityEngine.Object> handkerchiefs = new List<UnityEngine.Object>();
            List<UnityEngine.Object> stains = new List<UnityEngine.Object>();
            for (int i = 0; i < VisionLayerCount; i++)
            {
                Transform layer = view.transform.Find("Layer_" + i);
                layers.Add(layer);
                tessa.Add(layer.Find("Head").GetComponent<SpriteRenderer>());
                tessa.Add(layer.Find("Body").GetComponent<SpriteRenderer>());
                for (int j = 0; j < VisionSproutsPerLayer; j++)
                {
                    sprouts.Add(layer.Find("Sprout_" + j).GetComponent<SpriteRenderer>());
                }

                Transform handkerchief = layer.Find("Handkerchief");
                handkerchiefs.Add(handkerchief.GetComponent<SpriteRenderer>());
                stains.Add(handkerchief.Find("Stain").GetComponent<SpriteRenderer>());
            }

            FirstVision vision = FindComponent<FirstVision>(scene);
            if (vision == null)
            {
                vision = new GameObject(CampVisionName).AddComponent<FirstVision>();
                changes++;
            }

            AssignReference(vision, "session", session, ref changes);
            AssignReference(vision, "data", act1Data, ref changes);
            AssignReference(vision, "march", march, ref changes);
            AssignReference(vision, "visualRoot", view, ref changes);
            AssignReference(vision, "overlay", view.transform.Find("Overlay").GetComponent<SpriteRenderer>(), ref changes);
            EnsureObjectArrayExact(vision, "layers", layers.ToArray(), ref changes);
            EnsureObjectArrayExact(vision, "tessaRenderers", tessa.ToArray(), ref changes);
            EnsureObjectArrayExact(vision, "sproutRenderers", sprouts.ToArray(), ref changes);
            EnsureObjectArrayExact(vision, "handkerchiefRenderers", handkerchiefs.ToArray(), ref changes);
            EnsureObjectArrayExact(vision, "stainRenderers", stains.ToArray(), ref changes);
            EnsureInt(vision, "sproutsPerLayer", VisionSproutsPerLayer, ref changes);

            // Enrutado de la salida del Camp.
            Act1CampRouter router = FindComponent<Act1CampRouter>(scene);
            if (router == null)
            {
                router = new GameObject(CampRouterName).AddComponent<Act1CampRouter>();
                changes++;
            }

            AssignReference(router, "session", session, ref changes);
            AssignReference(router, "data", act1Data, ref changes);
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

        /// <summary>
        /// Crea la vista de la visión: overlay a pantalla completa y varias capas (copias desplazadas) de Tessa,
        /// brotes y pañuelo con mancha. Los colores reales los pone FirstVision desde Act1Data.
        /// </summary>
        private static GameObject CreateVisionView(Sprite square, Sprite circle, Material unlit)
        {
            GameObject root = new GameObject(CampVisionViewName);
            root.transform.position = Vector3.zero;

            CreateSpriteChild(root.transform, "Overlay", square, new Color(1f, 1f, 1f, 0f), Vector2.zero,
                new Vector3(60f, 40f, 1f), VisionSortingBase, unlit);

            Vector2[] sproutPositions =
            {
                new Vector2(-2.7f, -1.3f), new Vector2(-1.95f, -1.6f), new Vector2(-1.1f, -1.6f), new Vector2(-0.4f, -1.3f)
            };

            for (int i = 0; i < VisionLayerCount; i++)
            {
                GameObject layer = new GameObject("Layer_" + i);
                layer.transform.SetParent(root.transform, false);

                // Tessa: cabeza y cuerpo.
                CreateSpriteChild(layer.transform, "Head", circle, new Color(1f, 1f, 1f, 0f), new Vector2(-1.5f, 1.2f),
                    new Vector3(1f, 1f, 1f), VisionSortingBase + 10, unlit);
                CreateSpriteChild(layer.transform, "Body", square, new Color(1f, 1f, 1f, 0f), new Vector2(-1.5f, 0.1f),
                    new Vector3(1.1f, 1.8f, 1f), VisionSortingBase + 10, unlit);

                // Brotes.
                for (int j = 0; j < VisionSproutsPerLayer; j++)
                {
                    CreateSpriteChild(layer.transform, "Sprout_" + j, circle, new Color(1f, 1f, 1f, 0f),
                        sproutPositions[j], new Vector3(0.25f, 0.45f, 1f), VisionSortingBase + 11, unlit);
                }

                // Pañuelo con una mancha pálida (sin resaltar: mismo tratamiento que el resto).
                SpriteRenderer handkerchief = CreateSpriteChild(layer.transform, "Handkerchief", square,
                    new Color(1f, 1f, 1f, 0f), new Vector2(1.8f, -0.6f), new Vector3(0.9f, 0.9f, 1f),
                    VisionSortingBase + 12, unlit);
                handkerchief.transform.localRotation = Quaternion.Euler(0f, 0f, 15f);
                CreateSpriteChild(handkerchief.transform, "Stain", circle, new Color(1f, 1f, 1f, 0f),
                    new Vector2(0.18f, 0.12f), new Vector3(0.35f, 0.35f, 1f), VisionSortingBase + 13, unlit);
            }

            root.SetActive(false);
            return root;
        }

        private static void EnsureInt(UnityEngine.Object owner, string property, int value, ref int changes)
        {
            SerializedObject so = new SerializedObject(owner);
            SerializedProperty prop = so.FindProperty(property);
            if (prop.intValue == value)
            {
                return;
            }

            prop.intValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
            changes++;
        }
    }
}
