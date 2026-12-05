using System.Reflection;
using DarkFantasyGD.Combat;
using DarkFantasyGD.Core;
using DarkFantasyGD.Player;
using DarkFantasyGD.Raid;
using DarkFantasyGD.Story;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DarkFantasyGD.EditorTools
{
    /// <summary>
    /// Checks estáticos del Acto I (Encargo 1): estado de historia, datos, escena de apertura, Camp y Build Settings.
    /// Ejecutable con -executeMethod DarkFantasyGD.EditorTools.Act1Checks.RunAct1Checks (-quit)
    /// y Act1Checks.RunAct1PlaymodeChecks (Play Mode, sin -quit).
    /// </summary>
    public static class Act1Checks
    {
        private static int _failures;

        [MenuItem("DarkFantasyGD/Checks/Act1")]
        public static void RunAct1Checks()
        {
            _failures = 0;

            CheckStoryState();
            CheckSceneExitOverride();
            CheckAct1Data();
            CheckOpeningScene();
            CheckCampStory();
            CheckBuildSettings();

            Debug.Log($"[Act1Checks] Fallos: {_failures}");
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(_failures > 0 ? 1 : 0);
            }
        }

        /// <summary>Prueba en Play Mode (la lógica vive en <see cref="Act1PlaymodeChecks"/>).</summary>
        [MenuItem("DarkFantasyGD/Checks/Act1 (Play Mode)")]
        public static void RunAct1PlaymodeChecks()
        {
            Act1PlaymodeChecks.Begin();
        }

        // ------------------------------------------------------------------ Estado de historia

        private static void CheckStoryState()
        {
            RunSession session = ScriptableObject.CreateInstance<RunSession>();
            session.ResetForTest();

            int events = 0;
            Act1Step last = Act1Step.NotStarted;
            session.Act1Changed += step =>
            {
                events++;
                last = step;
            };

            Check("sesión: el Acto I empieza en NotStarted", session.Act1Step == Act1Step.NotStarted);
            Check("sesión: sin resultado con peso al inicio", session.FirstWeightyOutcome == Act1WeightyOutcome.None);
            Check("orden de los pasos del Acto I",
                Act1Step.NotStarted < Act1Step.OpeningDone && Act1Step.OpeningDone < Act1Step.VisionSeen
                && Act1Step.VisionSeen < Act1Step.WeightyDecided && Act1Step.WeightyDecided < Act1Step.FlashbackDone
                && Act1Step.FlashbackDone < Act1Step.Closed);

            Check("AdvanceAct1(OpeningDone) avanza", session.AdvanceAct1(Act1Step.OpeningDone) && session.Act1Step == Act1Step.OpeningDone);
            Check("Act1Changed se emite con el paso", events == 1 && last == Act1Step.OpeningDone);
            Check("AdvanceAct1 al mismo paso no hace nada", !session.AdvanceAct1(Act1Step.OpeningDone) && events == 1);
            Check("AdvanceAct1 puede saltar pasos", session.AdvanceAct1(Act1Step.WeightyDecided) && session.Act1Step == Act1Step.WeightyDecided);
            Check("AdvanceAct1 nunca retrocede",
                !session.AdvanceAct1(Act1Step.VisionSeen) && session.Act1Step == Act1Step.WeightyDecided && events == 2);

            Check("RecordFirstWeightyOutcome(None) se rechaza",
                !session.RecordFirstWeightyOutcome(Act1WeightyOutcome.None) && session.FirstWeightyOutcome == Act1WeightyOutcome.None);
            Check("RecordFirstWeightyOutcome guarda la primera vez",
                session.RecordFirstWeightyOutcome(Act1WeightyOutcome.Spared) && session.FirstWeightyOutcome == Act1WeightyOutcome.Spared);
            Check("RecordFirstWeightyOutcome ignora las siguientes",
                !session.RecordFirstWeightyOutcome(Act1WeightyOutcome.Executed) && session.FirstWeightyOutcome == Act1WeightyOutcome.Spared);

            Check("sin llegada de apertura pendiente al inicio", !session.PendingOpeningArrival);
            session.MarkPendingOpeningArrival();
            Check("MarkPendingOpeningArrival la deja pendiente", session.PendingOpeningArrival);
            Check("ConsumePendingOpeningArrival devuelve true una vez", session.ConsumePendingOpeningArrival());
            Check("ConsumePendingOpeningArrival devuelve false después", !session.ConsumePendingOpeningArrival());

            Check("RaidsBegun empieza en 0", session.RaidsBegun == 0);
            session.BeginRaid();
            Check("BeginRaid cuenta la incursión", session.RaidsBegun == 1);

            session.ResetForTest();
            Check("ResetForTest limpia el Acto I",
                session.Act1Step == Act1Step.NotStarted && session.FirstWeightyOutcome == Act1WeightyOutcome.None
                && session.RaidsBegun == 0 && !session.PendingOpeningArrival);

            Check("visión elegible en sesión nueva (Camp abierto directo)", FirstVision.IsEligible(session));
            session.AdvanceAct1(Act1Step.OpeningDone);
            Check("visión elegible tras la apertura", FirstVision.IsEligible(session));
            session.AdvanceAct1(Act1Step.VisionSeen);
            Check("visión no elegible una vez vista", !FirstVision.IsEligible(session));
            session.ResetForTest();
            session.BeginRaid();
            Check("visión no elegible tras la primera incursión", !FirstVision.IsEligible(session));
            Check("visión no elegible sin sesión", !FirstVision.IsEligible(null));

            Object.DestroyImmediate(session);
        }

        private static void CheckSceneExitOverride()
        {
            CampLoopData loop = AssetDatabase.LoadAssetAtPath<CampLoopData>(DevSetup.CampLoopAssetPath);
            GameObject go = new GameObject("TmpExit");
            go.AddComponent<BoxCollider2D>();
            SceneExit exit = go.AddComponent<SceneExit>();
            if (loop != null)
            {
                SerializedObject so = new SerializedObject(exit);
                so.FindProperty("loopData").objectReferenceValue = loop;
                so.FindProperty("destination").enumValueIndex = (int)SceneExit.Destination.Raid;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            Check("SceneExit: sin override apunta a la escena de CampLoopData",
                loop != null && exit.CurrentTargetSceneName == loop.RaidSceneName);
            exit.SetSceneOverride("Act1_Raid");
            Check("SceneExit: SetSceneOverride cambia el destino", exit.CurrentTargetSceneName == "Act1_Raid");
            exit.SetSceneOverride(null);
            Check("SceneExit: override vacío equivale a quitarlo", loop != null && exit.CurrentTargetSceneName == loop.RaidSceneName);
            exit.SetSceneOverride("Otra");
            exit.ClearSceneOverride();
            Check("SceneExit: ClearSceneOverride vuelve al destino por defecto",
                loop != null && exit.CurrentTargetSceneName == loop.RaidSceneName);
            Object.DestroyImmediate(go);
        }

        // ------------------------------------------------------------------ Datos

        private static void CheckAct1Data()
        {
            Act1Data data = AssetDatabase.LoadAssetAtPath<Act1Data>(DevSetup.Act1DataAssetPath);
            Check("Act1Data existe en Assets/Data/Story", data != null);
            if (data == null)
            {
                return;
            }

            Check("Act1Data: nombres de escena del acto",
                data.OpeningSceneName == "Act1_Opening" && data.RaidSceneName == "Act1_Raid"
                && data.FlashbackSceneName == "Act1_Flashback" && data.ClosingSceneName == "Act1_Closing");
            Check("Act1Data: línea de Malen exacta",
                data.MalenClosingLine == "¿Todavía te acuerdas de cómo tosía al final?");
            Check("Act1Data: Kip arrastrando es más lento", data.DragSpeedMultiplier > 0f && data.DragSpeedMultiplier < 1f);
            Check("Act1Data: velocidad y aceleración de Kip positivas", data.KipMoveSpeed > 0f && data.KipAcceleration > 0f);
            Check("Act1Data: duda con duraciones positivas",
                data.DoubtRetreatDuration > 0f && data.DoubtPauseDuration > 0f && data.DoubtReapproachDuration > 0f
                && data.DoubtRetreatSpeed > 0f && data.DoubtReapproachSpeed > 0f);
            Check("Act1Data: la duda empieza fuera del alcance de agarre", data.DoubtTriggerDistance > data.GrabRange);
            Check("Act1Data: el reacercamiento puede llegar al alcance de agarre",
                data.DoubtTriggerDistance - data.DoubtRetreatDuration * data.DoubtRetreatSpeed
                - data.DoubtReapproachDuration * data.DoubtReapproachSpeed <= data.GrabRange);
            Check("Act1Data: agarre y arrastre válidos",
                data.GrabHoldDuration > 0f && data.DragHoldDistance > 0f && data.MarchFollowSpeed > 0f && data.ShelterRadius > 0f);
            Check("Act1Data: visión de unos 4 s con fundidos que caben",
                Mathf.Abs(data.VisionDuration - 4f) < 0.01f && data.VisionFadeIn + data.VisionFadeOut <= data.VisionDuration);
            Check("Act1Data: espera de calma y quietud positivas", data.CalmDelay > 0f && data.StillTime > 0f);
            Check("Act1Data: visión borrosa (copias separadas, temblor y baja opacidad)",
                data.VisionBlurOffset > 0f && data.VisionShakeAmplitude > 0f && data.VisionFigureAlpha > 0f
                && data.VisionFigureAlpha <= 0.4f);
            Check("Act1Data: overlay cálido (rojo > azul) y no opaco",
                data.VisionOverlayColor.r > data.VisionOverlayColor.b && data.VisionOverlayAlpha > 0f && data.VisionOverlayAlpha < 1f);
            Check("Act1Data: mancha del pañuelo pálida (canales altos, sin contraste con el pañuelo)",
                data.VisionStainColor.r > 0.8f && data.VisionStainColor.g > 0.8f && data.VisionStainColor.b > 0.8f);
        }

        // ------------------------------------------------------------------ Escena de apertura

        private static void CheckOpeningScene()
        {
            Check("Act1_Opening.unity existe", System.IO.File.Exists(DevSetup.Act1OpeningScenePath));
            if (!System.IO.File.Exists(DevSetup.Act1OpeningScenePath))
            {
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(DevSetup.Act1OpeningScenePath, OpenSceneMode.Single);
            KipPlayerController kip = Find<KipPlayerController>(scene);
            OpeningMarchFigure march = Find<OpeningMarchFigure>(scene);
            Act1OpeningDirector director = Find<Act1OpeningDirector>(scene);
            ScreenFadePlaceholder fade = Find<ScreenFadePlaceholder>(scene);
            GameObject shelter = Root(scene, DevSetup.OpeningShelterName);

            Check("Opening: Kip jugable, March, director, fundido y refugio presentes",
                kip != null && march != null && director != null && fade != null && shelter != null);
            Check("Opening: cámara presente", Find<Camera>(scene) != null);

            if (director != null)
            {
                Check("Opening: director con todas las referencias",
                    Ref(director, "session") && Ref(director, "loopData") && Ref(director, "data") && Ref(director, "kip")
                    && Ref(director, "marchBody") && Ref(director, "shelterPoint") && Ref(director, "fade"));
            }

            if (march != null)
            {
                Check("Opening: March con datos, cuerpo, halo y luz",
                    Ref(march, "data") && Ref(march, "body") && Ref(march, "halo") && Ref(march, "glowLight"));
                Check("Opening: March no es jugable ni dañable",
                    march.GetComponent<PlayerController>() == null && march.GetComponent<PlayerInputReader>() == null
                    && march.GetComponentsInChildren<IDamageable>(true).Length == 0);
            }

            if (kip != null)
            {
                Check("Opening: Kip con datos, lector de entrada y visual",
                    Ref(kip, "data") && Ref(kip, "inputReader") && Ref(kip, "visual"));
                Check("Opening: Kip es un cuerpo dinámico con ScrapCollector",
                    kip.GetComponent<Rigidbody2D>() != null && kip.GetComponent<Rigidbody2D>().bodyType == RigidbodyType2D.Dynamic
                    && kip.GetComponent<ScrapCollector>() != null);

                bool hasDashApi = false;
                foreach (MemberInfo member in typeof(KipPlayerController).GetMembers(
                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
                {
                    string lower = member.Name.ToLowerInvariant();
                    hasDashApi |= lower.Contains("dash");
                }

                Check("Opening: Kip no tiene dash (ni código ni PlayerController)",
                    !hasDashApi && kip.GetComponent<PlayerController>() == null);
                int damageables = 0;
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    damageables += root.GetComponentsInChildren<IDamageable>(true).Length;
                }

                Check("Opening: sin combate ni enemigos",
                    kip.GetComponent<Health>() == null && Find<TrainingAttacker>(scene) == null
                    && Find<TrainingDummy>(scene) == null && damageables == 0);
            }

            int pickups = 0;
            bool pickupsOk = true;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (ScrapPickup pickup in root.GetComponentsInChildren<ScrapPickup>(true))
                {
                    pickups++;
                    pickupsOk &= Ref(pickup, "session");
                }
            }

            Check("Opening: 3 o más ScrapPickup con sesión", pickups >= 3 && pickupsOk);
            Check("Opening: ruinas y límites de la escena", Root(scene, DevSetup.OpeningRuinsName) != null && Root(scene, DevSetup.OpeningBoundsName) != null);
        }

        // ------------------------------------------------------------------ Camp

        private static void CheckCampStory()
        {
            Scene scene = EditorSceneManager.OpenScene(DevSetup.CampScenePath, OpenSceneMode.Single);
            FirstVision vision = Find<FirstVision>(scene);
            Act1CampRouter router = Find<Act1CampRouter>(scene);
            SceneExit exit = Find<SceneExit>(scene);

            Check("Camp: FirstVision y Act1CampRouter presentes", vision != null && router != null);
            if (vision != null)
            {
                Check("Camp: FirstVision con todas las referencias",
                    Ref(vision, "session") && Ref(vision, "data") && Ref(vision, "march") && Ref(vision, "visualRoot")
                    && Ref(vision, "overlay"));

                SerializedObject so = new SerializedObject(vision);
                int layers = so.FindProperty("layers").arraySize;
                int perLayer = so.FindProperty("sproutsPerLayer").intValue;
                Check("Camp: visión con varias copias desplazadas", layers >= 2);
                Check("Camp: brotes, figura, pañuelo y mancha por copia",
                    so.FindProperty("sproutRenderers").arraySize == layers * perLayer
                    && so.FindProperty("tessaRenderers").arraySize == layers * 2
                    && so.FindProperty("handkerchiefRenderers").arraySize == layers
                    && so.FindProperty("stainRenderers").arraySize == layers);

                GameObject view = so.FindProperty("visualRoot").objectReferenceValue as GameObject;
                Check("Camp: la vista de la visión empieza oculta", view != null && !view.activeSelf);

                SpriteRenderer overlay = so.FindProperty("overlay").objectReferenceValue as SpriteRenderer;
                Check("Camp: overlay a pantalla completa (escala grande, sprite placeholder)",
                    overlay != null && overlay.sprite != null && overlay.transform.localScale.x >= 30f);

                bool allLayersFilled = true;
                SerializedProperty layersProp = so.FindProperty("layers");
                for (int i = 0; i < layersProp.arraySize; i++)
                {
                    allLayersFilled &= layersProp.GetArrayElementAtIndex(i).objectReferenceValue != null;
                }

                Check("Camp: capas de la visión asignadas", allLayersFilled);
            }

            if (router != null)
            {
                Check("Camp: router con sesión, datos y salida",
                    Ref(router, "session") && Ref(router, "data") && Ref(router, "exit"));
                SerializedObject so = new SerializedObject(router);
                Check("Camp: el router apunta a la salida a la incursión", so.FindProperty("exit").objectReferenceValue == exit);
            }

            Check("Camp: la salida sigue con destino Raid",
                exit != null && new SerializedObject(exit).FindProperty("destination").enumValueIndex == (int)SceneExit.Destination.Raid);
        }

        private static void CheckBuildSettings()
        {
            Check("Act1_Opening en Build Settings", DevSetup.IsSceneInBuild(DevSetup.Act1OpeningScenePath));
            int camp = IndexInBuild(DevSetup.CampScenePath);
            int opening = IndexInBuild(DevSetup.Act1OpeningScenePath);
            Check("Act1_Opening va después de Camp (sin mover índices existentes)", camp >= 0 && opening > camp);
            Check("Camp y TestLighting siguen en Build Settings",
                DevSetup.IsSceneInBuild(DevSetup.CampScenePath) && DevSetup.IsSceneInBuild(DevSetup.TestScenePath));
        }

        // ------------------------------------------------------------------ Utilidades

        private static int IndexInBuild(string path)
        {
            EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
            for (int i = 0; i < scenes.Length; i++)
            {
                if (scenes[i].path == path)
                {
                    return i;
                }
            }

            return -1;
        }

        private static T Find<T>(Scene scene) where T : Component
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

        private static GameObject Root(Scene scene, string name)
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

        private static bool Ref(Object owner, string property)
        {
            SerializedProperty prop = new SerializedObject(owner).FindProperty(property);
            return prop != null && prop.objectReferenceValue != null;
        }

        private static void Check(string name, bool passed)
        {
            if (!passed) _failures++;
            Debug.Log($"[Act1Checks] {(passed ? "PASS" : "FAIL")} {name}");
        }
    }
}
