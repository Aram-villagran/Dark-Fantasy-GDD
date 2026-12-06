using System.Collections.Generic;
using System.IO;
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
using UnityEngine.SceneManagement;

namespace DarkFantasyGD.EditorTools
{
    /// <summary>
    /// Checks estáticos del Acto II: assets de datos, las cuatro escenas (Grieta, Malen, Monasterio, Revelation),
    /// el Act2CampRouter de Camp y Build Settings. La prueba de Play Mode vive en <see cref="Act2PlaymodeChecks"/>.
    /// Ejecutable con -executeMethod DarkFantasyGD.EditorTools.Act2Checks.RunAct2Checks (-quit).
    /// </summary>
    public static class Act2Checks
    {
        private static int _failures;

        [MenuItem("DarkFantasyGD/Checks/Act2")]
        public static void RunAct2Checks()
        {
            _failures = 0;

            CheckData();
            CheckRaidScene("Grieta", DevSetup.Act2GrietaScenePath, DevSetup.Act2GrietaPrefix);
            CheckRaidScene("Monasterio", DevSetup.Act2MonasteryScenePath, DevSetup.Act2MonasteryPrefix);
            CheckMalenScene();
            CheckRevelationScene();
            CheckCamp();
            CheckBuildSettings();

            Debug.Log($"[Act2Checks] Fallos: {_failures}");
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(_failures > 0 ? 1 : 0);
            }
        }

        /// <summary>Prueba en Play Mode (la lógica vive en <see cref="Act2PlaymodeChecks"/>).</summary>
        [MenuItem("DarkFantasyGD/Checks/Act2 (Play Mode)")]
        public static void RunAct2PlaymodeChecks()
        {
            Act2PlaymodeChecks.Begin();
        }

        // ------------------------------------------------------------------ Datos

        private static void CheckData()
        {
            Act2Data data = AssetDatabase.LoadAssetAtPath<Act2Data>(DevSetup.Act2DataAssetPath);
            Act2RaidZoneData grieta = AssetDatabase.LoadAssetAtPath<Act2RaidZoneData>(DevSetup.Act2GrietaZoneAssetPath);
            Act2RaidZoneData monastery = AssetDatabase.LoadAssetAtPath<Act2RaidZoneData>(DevSetup.Act2MonasteryZoneAssetPath);
            Check("los cuatro assets del Acto II existen (Act2Data, dos zonas, vida del enemigo con peso)",
                data != null && grieta != null && monastery != null
                && AssetDatabase.LoadAssetAtPath<HealthData>(DevSetup.Act2WeightyHealthAssetPath) != null);

            if (data != null)
            {
                Check("Act2Data: nombres de escena del Acto II",
                    data.GrietaSceneName == "Act2_Grieta" && data.MalenSceneName == "Act2_Malen"
                    && data.MonasterySceneName == "Act2_Monasterio" && data.RevelationSceneName == "Act2_Revelation");
                Check("Act2Data: línea de Malen no vacía, cuatro líneas de corrección no vacías y cartel «Fin del Acto II»",
                    !string.IsNullOrWhiteSpace(data.MalenLine) && data.CorrectionLines != null && data.CorrectionLines.Length == 4
                    && AllNonEmpty(data.CorrectionLines) && data.EndCardText == "Fin del Acto II");
                Check("Act2Data: tiempos y distancias válidos",
                    data.GateTriggerDistance > 0f && data.GateCloseDuration > 0f && data.RevelationTriggerDistance > 0f
                    && data.TessaReactDistance > data.VisionEndDistance && data.VisionEndDistance > 0f
                    && data.TessaHiddenMarksIntensity < data.TessaMarksIntensity);
                Check("Act2Data: depuración del Acto I activada por defecto", data.AssumeAct1ClosedOnDirectOpen);
            }

            if (grieta != null)
            {
                Check("zona de la Grieta: Act2_Malen, GrietaDecided, «El Chatarrero»",
                    grieta.NextSceneName == "Act2_Malen" && grieta.CompletesStep == Act2Step.GrietaDecided
                    && grieta.WeightyName == "El Chatarrero");
            }

            if (monastery != null)
            {
                Check("zona del Monasterio: Act2_Revelation, MonasteryDecided, «Vigía del Sello»",
                    monastery.NextSceneName == "Act2_Revelation" && monastery.CompletesStep == Act2Step.MonasteryDecided
                    && monastery.WeightyName == "Vigía del Sello");
            }

            PlayerMercyData mercy = AssetDatabase.LoadAssetAtPath<PlayerMercyData>(DevSetup.PlayerDataFolder + "/DefaultPlayerMercy.asset");
            Check("PlayerMercyData: Veredicto de 1.2 s con cámara lenta a escala 0.3",
                mercy != null && Mathf.Approximately(mercy.VerdictDuration, 1.2f)
                && Mathf.Approximately(mercy.VerdictTimeScale, 0.3f));

            TrainingAttackerData beast = AssetDatabase.LoadAssetAtPath<TrainingAttackerData>(DevSetup.Act2BeastAttackerAssetPath);
            TrainingAttackerData common = AssetDatabase.LoadAssetAtPath<TrainingAttackerData>(DevSetup.DefaultTrainingAttackerAssetPath);
            Check("fauna mutada: Act2BeastAttacker es bestia (no consciente) con los valores del común",
                beast != null && common != null && !beast.Conscious && common.Conscious
                && Mathf.Approximately(beast.Damage, common.Damage) && Mathf.Approximately(beast.StunOnParry, common.StunOnParry)
                && beast.Weight == EnemyWeight.Common);

            // Reglas de código de las escenas del Acto II (el resto de reglas de Story las cubre Act1StoryChecks).
            bool clean = true;
            foreach (string file in Directory.GetFiles("Assets/Scripts/Story", "Act2*.cs"))
            {
                string text = File.ReadAllText(file);
                clean &= !System.Text.RegularExpressions.Regex.IsMatch(text, @"FindObjectOfType|FindObjectsOfType|GameObject\.Find|Camera\.main|Debug\.Log\(");
                clean &= !System.Text.RegularExpressions.Regex.IsMatch(text, "radiaci|hermano", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            }

            Check("Story/Act2*: sin Find, Camera.main, Debug.Log, «radiación» ni «hermano»", clean);
        }

        private static bool AllNonEmpty(string[] lines)
        {
            foreach (string line in lines)
            {
                if (string.IsNullOrWhiteSpace(line))
                {
                    return false;
                }
            }

            return true;
        }

        // ------------------------------------------------------------------ Grieta y Monasterio

        private static void CheckRaidScene(string label, string path, string prefix)
        {
            Check($"{label}: la escena existe", File.Exists(path));
            if (!File.Exists(path))
            {
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            PlayerController march = Find<PlayerController>(scene);
            Act2RaidDirector director = Find<Act2RaidDirector>(scene);
            GameObject weightyGo = Root(scene, prefix + "WeightyEnemy");
            GameObject exitGo = Root(scene, prefix + "Exit");

            Check($"{label}: cámara, March, director, enemigo con peso y salida presentes",
                Find<Camera>(scene) != null && march != null && director != null && weightyGo != null && exitGo != null);
            if (march == null || director == null || weightyGo == null || exitGo == null)
            {
                return;
            }

            TrainingAttacker weighty = weightyGo.GetComponent<TrainingAttacker>();
            SceneExit exit = exitGo.GetComponent<SceneExit>();

            int commons = 0;
            bool commonsOk = true;
            bool commonsBeasts = true;
            foreach (TrainingAttacker attacker in FindAll<TrainingAttacker>(scene))
            {
                if (attacker == weighty)
                {
                    continue;
                }

                commons++;
                commonsOk &= attacker.Weight == EnemyWeight.Common && attacker.gameObject.activeSelf;
                commonsBeasts &= attacker.Data != null && !attacker.Data.Conscious;
            }

            Check($"{label}: tres enemigos comunes activos y uno con peso", commons == 3 && commonsOk
                && weighty != null && weighty.Weight == EnemyWeight.Weighty);
            Check($"{label}: los comunes son fauna mutada (bestias: el parry solo aturde) y el enemigo con peso es consciente",
                commonsBeasts && weighty != null && weighty.Data != null && weighty.Data.Conscious);
            Check($"{label}: el enemigo con peso está ACTIVO al guardar, con súplica y marcas pálidas",
                weightyGo.activeSelf && weightyGo.GetComponent<BeggingVisual>() != null
                && weightyGo.GetComponent<PaleMarks>() != null && weightyGo.GetComponent<PaleMarks>().MarkCount > 0);

            Check($"{label}: sin objeto de cámara lenta aparte (la hace el Veredicto de March)",
                !DevSetup.HasRootEndingWith(scene, "SlowMotion"));

            Check($"{label}: March con PlayerMorality, piedad y Resplandor",
                march.GetComponent<PlayerMorality>() != null && Ref(march, "morality") && Ref(march, "mercyData")
                && Ref(march, "radianceData"));

            KipCompanion kip = Find<KipCompanion>(scene);
            bool kipPoints = false;
            if (kip != null)
            {
                SerializedProperty points = new SerializedObject(kip).FindProperty("pointTargets");
                for (int i = 0; points != null && i < points.arraySize; i++)
                {
                    kipPoints |= points.GetArrayElementAtIndex(i).objectReferenceValue == weighty.transform;
                }
            }

            Check($"{label}: Kip señala al enemigo con peso (pointTargets)", kip != null && kipPoints);

            RaidDeathLoop deathLoop = Find<RaidDeathLoop>(scene);
            Check($"{label}: RaidDeathLoop cableado",
                deathLoop != null && Ref(deathLoop, "session") && Ref(deathLoop, "loopData")
                && Ref(deathLoop, "marchHealth") && Ref(deathLoop, "kip") && Ref(deathLoop, "fade"));

            Check($"{label}: la salida empieza inactiva, es SceneExit de destino Camp y está cableada",
                !exitGo.activeSelf && exit != null
                && new SerializedObject(exit).FindProperty("destination").enumValueIndex == (int)SceneExit.Destination.Camp
                && Ref(exit, "loopData") && Ref(exit, "playerBody") && Ref(exit, "session") && Ref(exit, "fade"));

            Check($"{label}: director con todos los campos obligatorios",
                Ref(director, "session") && Ref(director, "act2Data") && Ref(director, "zone") && Ref(director, "playerMorality")
                && Ref(director, "weightyEnemy") && Ref(director, "exit") && Ref(director, "nameSubtitle")
                && Ref(director, "zoneLight") && ArrayFull(director, "commonEnemies", 3));
        }

        // ------------------------------------------------------------------ Malen

        private static void CheckMalenScene()
        {
            Check("Malen: la escena existe", File.Exists(DevSetup.Act2MalenScenePath));

            // Referencias de datos de March en el Acto I, para comparar el estilo de pelea.
            Object movement = null, attack = null, parry = null;
            if (File.Exists(DevSetup.Act1RaidScenePath))
            {
                Scene raid = EditorSceneManager.OpenScene(DevSetup.Act1RaidScenePath, OpenSceneMode.Single);
                PlayerController raidMarch = Find<PlayerController>(raid);
                if (raidMarch != null)
                {
                    SerializedObject so = new SerializedObject(raidMarch);
                    movement = so.FindProperty("movementData").objectReferenceValue;
                    attack = so.FindProperty("attackData").objectReferenceValue;
                    parry = so.FindProperty("parryData").objectReferenceValue;
                }
            }

            if (!File.Exists(DevSetup.Act2MalenScenePath))
            {
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(DevSetup.Act2MalenScenePath, OpenSceneMode.Single);
            PlayerController malen = Find<PlayerController>(scene);
            Act2MalenDirector director = Find<Act2MalenDirector>(scene);
            Check("Malen: cámara, jugable y director presentes", Find<Camera>(scene) != null && malen != null && director != null);
            if (malen == null || director == null)
            {
                return;
            }

            SerializedObject malenSo = new SerializedObject(malen);
            Check("Malen: sin PlayerMorality (no mueve la moral) y sin Kip",
                malen.GetComponent<PlayerMorality>() == null && Find<PlayerMorality>(scene) == null
                && Find<KipCompanion>(scene) == null && !Ref(malen, "morality"));
            Check("Malen: mismos datos de movimiento, ataque y parry que March",
                movement != null && malenSo.FindProperty("movementData").objectReferenceValue == movement
                && malenSo.FindProperty("attackData").objectReferenceValue == attack
                && malenSo.FindProperty("parryData").objectReferenceValue == parry);
            Check("Malen: con piedad (puede rematar y perdonar)", Ref(malen, "mercyData"));

            int enemies = 0;
            bool faunaBeasts = true;
            foreach (TrainingAttacker attacker in FindAll<TrainingAttacker>(scene))
            {
                enemies += attacker.Weight == EnemyWeight.Common ? 1 : 0;
                faunaBeasts &= attacker.Data != null && !attacker.Data.Conscious;
            }

            Check("Malen: dos o tres enemigos comunes", enemies >= 2 && enemies <= 3);
            Check("Malen: la fauna que la ataca son bestias (el parry solo aturde)", faunaBeasts);

            Check("Malen: director con todos sus campos",
                Ref(director, "session") && Ref(director, "data") && Ref(director, "loopData") && Ref(director, "malen")
                && Ref(director, "malenHealth") && ArrayFull(director, "enemies", enemies) && Ref(director, "lever")
                && Ref(director, "gate") && Ref(director, "gateClosedPoint") && Ref(director, "wounded")
                && Ref(director, "woundedKneel") && Ref(director, "woundedStopPoint") && Ref(director, "woundedMarks")
                && Ref(director, "malenMarks") && Ref(director, "malenVisual") && Ref(director, "subtitle")
                && Ref(director, "fade") && Ref(director, "sceneLight"));

            Act2Data data = AssetDatabase.LoadAssetAtPath<Act2Data>(DevSetup.Act2DataAssetPath);
            SpriteRenderer visual = malen.GetComponent<SpriteRenderer>();
            Check("Malen: sprite con el tinte frío de Act2Data", data != null && visual != null && visual.color == data.MalenTint);
        }

        // ------------------------------------------------------------------ Revelation

        private static void CheckRevelationScene()
        {
            Check("Revelation: la escena existe", File.Exists(DevSetup.Act2RevelationScenePath));
            if (!File.Exists(DevSetup.Act2RevelationScenePath))
            {
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(DevSetup.Act2RevelationScenePath, OpenSceneMode.Single);
            PlayerController march = Find<PlayerController>(scene);
            Act2RevelationDirector director = Find<Act2RevelationDirector>(scene);
            Check("Revelation: cámara, March y director presentes", Find<Camera>(scene) != null && march != null && director != null);
            if (march == null || director == null)
            {
                return;
            }

            Check("Revelation: March sin PlayerMorality y sin Kip",
                march.GetComponent<PlayerMorality>() == null && Find<PlayerMorality>(scene) == null
                && Find<KipCompanion>(scene) == null);

            GameObject hall = Root(scene, DevSetup.Act2RevelationPrefix + "Hall");
            GameObject vision = Root(scene, DevSetup.Act2RevelationPrefix + "Vision");
            Check("Revelation: sala activa y visión INACTIVA al guardar",
                hall != null && hall.activeSelf && vision != null && !vision.activeSelf);

            Check("Revelation: director con todos sus campos",
                Ref(director, "session") && Ref(director, "data") && Ref(director, "loopData") && Ref(director, "march")
                && Ref(director, "zone") && Ref(director, "malen") && Ref(director, "subtitle") && Ref(director, "endCard")
                && Ref(director, "fade") && Ref(director, "sceneLight") && Ref(director, "hallRoot")
                && Ref(director, "visionRoot") && Ref(director, "visionSpawn") && Ref(director, "tessa")
                && Ref(director, "tessaVisual") && Ref(director, "tessaMarks") && Ref(director, "signingPaper"));
        }

        // ------------------------------------------------------------------ Camp

        private static void CheckCamp()
        {
            Check("Camp: la escena existe", File.Exists(DevSetup.CampScenePath));
            if (!File.Exists(DevSetup.CampScenePath))
            {
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(DevSetup.CampScenePath, OpenSceneMode.Single);
            Act2CampRouter router = Find<Act2CampRouter>(scene);
            Act1CampRouter router1 = Find<Act1CampRouter>(scene);
            Check("Camp: Act2CampRouter presente y cableado",
                router != null && Ref(router, "session") && Ref(router, "data") && Ref(router, "exit"));
            if (router == null || router1 == null)
            {
                Check("Camp: Act1CampRouter presente", router1 != null);
                return;
            }

            Check("Camp: Act2CampRouter usa la misma salida que Act1CampRouter",
                new SerializedObject(router).FindProperty("exit").objectReferenceValue
                == new SerializedObject(router1).FindProperty("exit").objectReferenceValue);
        }

        // ------------------------------------------------------------------ Build Settings

        private static void CheckBuildSettings()
        {
            string[] act2 =
            {
                DevSetup.Act2GrietaScenePath, DevSetup.Act2MalenScenePath,
                DevSetup.Act2MonasteryScenePath, DevSetup.Act2RevelationScenePath
            };

            List<string> paths = new List<string>();
            foreach (EditorBuildSettingsScene s in EditorBuildSettings.scenes)
            {
                paths.Add(s.path);
            }

            int closing = paths.IndexOf(DevSetup.Act1ClosingScenePath);
            bool ordered = closing >= 0;
            for (int i = 0; ordered && i < act2.Length; i++)
            {
                ordered &= paths.IndexOf(act2[i]) == closing + 1 + i;
            }

            Check("Build Settings: las cuatro escenas del Acto II van después de las del Acto I, en orden", ordered);
            bool enabled = true;
            foreach (string path in act2)
            {
                enabled &= DevSetup.IsSceneInBuild(path);
            }

            Check("Build Settings: las escenas del Acto II están incluidas", enabled);
        }

        // ------------------------------------------------------------------ Utilidades

        private static bool ArrayFull(Object owner, string property, int expected)
        {
            SerializedProperty array = new SerializedObject(owner).FindProperty(property);
            if (array == null || array.arraySize != expected)
            {
                return false;
            }

            for (int i = 0; i < array.arraySize; i++)
            {
                if (array.GetArrayElementAtIndex(i).objectReferenceValue == null)
                {
                    return false;
                }
            }

            return true;
        }

        private static T[] FindAll<T>(Scene scene) where T : Component
        {
            List<T> found = new List<T>();
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                found.AddRange(root.GetComponentsInChildren<T>(true));
            }

            return found.ToArray();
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
            Debug.Log($"[Act2Checks] {(passed ? "PASS" : "FAIL")} {name}");
        }
    }
}
