using System.IO;
using System.Text.RegularExpressions;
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
    /// Checks estáticos del Acto I (Encargo 2): datos, escenas Act1_Raid, Act1_Flashback y Act1_Closing, reglas del
    /// proyecto sobre el código de Story y Build Settings.
    /// Ejecutable con -executeMethod DarkFantasyGD.EditorTools.Act1StoryChecks.RunAct1StoryChecks (-quit)
    /// y Act1StoryChecks.RunAct1StoryPlaymodeChecks (Play Mode, sin -quit).
    /// </summary>
    public static class Act1StoryChecks
    {
        private static int _failures;

        [MenuItem("DarkFantasyGD/Checks/Act1 Story")]
        public static void RunAct1StoryChecks()
        {
            _failures = 0;

            CheckData();
            CheckSourceRules();
            CheckRaidScene();
            CheckFlashbackScene();
            CheckClosingScene();
            CheckBuildSettings();

            Debug.Log($"[Act1StoryChecks] Fallos: {_failures}");
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(_failures > 0 ? 1 : 0);
            }
        }

        /// <summary>Prueba en Play Mode (la lógica vive en <see cref="Act1StoryPlaymodeChecks"/>).</summary>
        [MenuItem("DarkFantasyGD/Checks/Act1 Story (Play Mode)")]
        public static void RunAct1StoryPlaymodeChecks()
        {
            Act1StoryPlaymodeChecks.Begin();
        }

        // ------------------------------------------------------------------ Datos

        private static void CheckData()
        {
            Act1Data data = AssetDatabase.LoadAssetAtPath<Act1Data>(DevSetup.Act1DataAssetPath);
            Check("Act1Data existe", data != null);
            if (data == null)
            {
                return;
            }

            Check("la línea de Malen es exactamente la del GDD", data.MalenClosingLine == "¿Todavía te acuerdas de cómo tosía al final?");
            Check("el placeholder de fin de acto es «Fin del Acto I»", data.EndCardText == "Fin del Acto I");
            Check("el cierre y el resto de escenas coinciden con las de Build",
                data.RaidSceneName == "Act1_Raid" && data.FlashbackSceneName == "Act1_Flashback" && data.ClosingSceneName == "Act1_Closing");
            Check("ningún texto de datos usa la palabra «radiación»",
                !Regex.IsMatch((data.MalenClosingLine + data.EndCardText).ToLowerInvariant(), "radiaci"));
            Check("valor de depuración del cierre válido (nunca None)", data.DebugDefaultOutcome != Act1WeightyOutcome.None);
            Check("tiempos del encuentro con peso coherentes", data.WeightySpawnDelay >= 0f && data.KneelScaleY > 0f && data.KneelScaleY < 1f);
            Check("marcas pálidas visibles y más leves en el flashback",
                data.PaleMarkAlpha > 0f && data.MalenFlashbackMarksFactor >= 0f && data.MalenFlashbackMarksFactor < 1f);
            Check("Malen: velocidad, golpe y ciclo de parry válidos",
                data.MalenMoveSpeed > 0f && data.MalenAttackDamage > 0f && data.MalenAttackInterval > 0f
                && data.MalenFirstParryDelay >= 0f && data.MalenParryInterval > 0f
                && data.MalenDeflectAtWindowFraction > 0f && data.MalenDeflectAtWindowFraction <= 1f);
            Check("el tinte del flashback difiere del halo de March", data.FlashbackTintColor != data.HaloColor);
            Check("tiempos del cierre válidos",
                data.ClosingTriggerDistance > 0f && data.SubtitleDuration > 0f && data.EndCardDuration > 0f && data.MalenLeaveSpeed > 0f);

            HealthData common = AssetDatabase.LoadAssetAtPath<HealthData>(DevSetup.Act1CommonHealthAssetPath);
            HealthData weighty = AssetDatabase.LoadAssetAtPath<HealthData>(DevSetup.Act1WeightyHealthAssetPath);
            Check("vida de los enemigos del Acto I en Assets/Data/Story", common != null && weighty != null);

            TrainingAttackerData weightyData = AssetDatabase.LoadAssetAtPath<TrainingAttackerData>(DevSetup.WeightyTrainingAttackerAssetPath);
            Check("existe el TrainingAttackerData con peso", weightyData != null && weightyData.Weight == EnemyWeight.Weighty);
        }

        // ------------------------------------------------------------------ Reglas del proyecto en Story

        private static void CheckSourceRules()
        {
            string[] files = Directory.GetFiles("Assets/Scripts/Story", "*.cs");
            bool noFind = true;
            bool noRadiation = true;
            bool noBrother = true;
            bool noDebugLog = true;
            bool oneClassPerFile = true;
            foreach (string file in files)
            {
                string text = File.ReadAllText(file);
                // Los comentarios no cuentan: solo se mira el código y los textos.
                noFind &= !Regex.IsMatch(text, @"FindObjectOfType|FindObjectsOfType|FindFirstObjectByType|GameObject\.Find|Camera\.main|FindWithTag|CompareTag");
                noRadiation &= !Regex.IsMatch(Regex.Replace(text, @"//.*", string.Empty), "radiaci", RegexOptions.IgnoreCase);
                noBrother &= !Regex.IsMatch(Regex.Replace(text, @"//.*", string.Empty), "hermano", RegexOptions.IgnoreCase);
                noDebugLog &= !text.Contains("Debug.Log(");

                int types = Regex.Matches(text, @"^\s*(public|internal)\s+(sealed\s+|static\s+|abstract\s+)?(class|enum|struct|interface)\s", RegexOptions.Multiline).Count;
                oneClassPerFile &= types == 1;
            }

            Check("Story: sin Find/FindObjectOfType/Camera.main ni búsquedas por tag", noFind);
            Check("Story: ninguna palabra «radiación» en el código ni en los textos", noRadiation);
            Check("Story: la palabra «hermano» no aparece (PENDIENTE del GDD)", noBrother);
            Check("Story: sin Debug.Log de depuración", noDebugLog);
            Check("Story: un tipo público por archivo", oneClassPerFile);
        }

        // ------------------------------------------------------------------ Act1_Raid

        private static void CheckRaidScene()
        {
            Check("Act1_Raid.unity existe", File.Exists(DevSetup.Act1RaidScenePath));
            if (!File.Exists(DevSetup.Act1RaidScenePath))
            {
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(DevSetup.Act1RaidScenePath, OpenSceneMode.Single);
            PlayerController march = Find<PlayerController>(scene);
            Act1RaidDirector director = Find<Act1RaidDirector>(scene);
            GameObject commonGo = Root(scene, DevSetup.RaidCommonEnemyName);
            GameObject weightyGo = Root(scene, DevSetup.RaidWeightyEnemyName);
            GameObject exitGo = Root(scene, DevSetup.RaidFlashbackExitName);

            Check("Raid: cámara, March, director, enemigos y salida presentes",
                Find<Camera>(scene) != null && march != null && director != null && commonGo != null
                && weightyGo != null && exitGo != null);
            if (march == null || director == null || commonGo == null || weightyGo == null || exitGo == null)
            {
                return;
            }

            TrainingAttacker common = commonGo.GetComponent<TrainingAttacker>();
            TrainingAttacker weighty = weightyGo.GetComponent<TrainingAttacker>();
            SceneExit exit = exitGo.GetComponent<SceneExit>();

            Check("Raid: el enemigo común es Common y el otro Weighty",
                common != null && weighty != null && common.Weight == EnemyWeight.Common && weighty.Weight == EnemyWeight.Weighty);
            Check("Raid: el enemigo con peso y la salida empiezan inactivos", !weightyGo.activeSelf && !exitGo.activeSelf);
            Check("Raid: el enemigo común empieza activo", commonGo.activeSelf);
            Check("Raid: director con todas las referencias",
                Ref(director, "session") && Ref(director, "data") && Ref(director, "playerMorality")
                && Ref(director, "commonEnemy") && Ref(director, "weightyEnemy") && Ref(director, "flashbackExit"));
            Check("Raid: la salida es un SceneExit de destino Camp (EndRaidAlive) con sesión y fundido",
                exit != null && new SerializedObject(exit).FindProperty("destination").enumValueIndex == (int)SceneExit.Destination.Camp
                && Ref(exit, "loopData") && Ref(exit, "playerBody") && Ref(exit, "session") && Ref(exit, "fade"));

            PaleMarks marks = weightyGo.GetComponent<PaleMarks>();
            BeggingVisual begging = weightyGo.GetComponent<BeggingVisual>();
            Check("Raid: el enemigo con peso tiene marcas pálidas y visual de súplica",
                marks != null && marks.MarkCount > 0 && Ref(marks, "data") && Ref(marks, "anchor")
                && begging != null && Ref(begging, "data") && Ref(begging, "visual") && Ref(begging, "attacker"));
            Check("Raid: el enemigo común no tiene marcas pálidas", commonGo.GetComponent<PaleMarks>() == null);

            Check("Raid: March con moral (se aplica como siempre) y Resplandor",
                Ref(march, "morality") && Ref(march, "mercyData") && Ref(march, "radianceData") && march.GetComponent<PlayerMorality>() != null);
            Check("Raid: ScrapCollector y al menos tres ScrapPickup con sesión",
                march.GetComponent<ScrapCollector>() != null && CountPickups(scene) >= 3);

            WeightyMercySlowMotion slow = Find<WeightyMercySlowMotion>(scene);
            SerializedProperty targets = slow != null ? new SerializedObject(slow).FindProperty("targets") : null;
            Check("Raid: la cámara lenta existente apunta al enemigo con peso",
                slow != null && Ref(slow, "data") && targets != null && targets.arraySize == 1
                && targets.GetArrayElementAtIndex(0).objectReferenceValue == weighty);

            KipCompanion kip = Find<KipCompanion>(scene);
            SerializedProperty threats = kip != null ? new SerializedObject(kip).FindProperty("threatSources") : null;
            Check("Raid: Kip acompaña con las dos amenazas y chatarra",
                kip != null && Ref(kip, "data") && Ref(kip, "march") && threats != null && threats.arraySize == 2);

            // Kip señala: la chatarra, la salida y el enemigo con peso (en ese conjunto, sin nulos).
            SerializedProperty pointTargets = kip != null ? new SerializedObject(kip).FindProperty("pointTargets") : null;
            bool pointsOk = pointTargets != null && pointTargets.arraySize == CountPickups(scene) + 2;
            bool hasExit = false;
            bool hasWeighty = false;
            for (int i = 0; pointsOk && i < pointTargets.arraySize; i++)
            {
                Object element = pointTargets.GetArrayElementAtIndex(i).objectReferenceValue;
                pointsOk &= element != null;
                hasExit |= element == exitGo.transform;
                hasWeighty |= element == weightyGo.transform;
            }

            Check("Raid: Kip tiene pointTargets (toda la chatarra, la salida y el enemigo con peso)", pointsOk && hasExit && hasWeighty);

            MercyHint hint = director.GetComponent<MercyHint>();
            Check("Raid: MercyHint en el director con data y el enemigo con peso",
                hint != null && Ref(hint, "data") && new SerializedObject(hint).FindProperty("attacker").objectReferenceValue == weighty);

            RaidDeathLoop deathLoop = Find<RaidDeathLoop>(scene);
            Check("Raid: RaidDeathLoop con todas las referencias",
                deathLoop != null && Ref(deathLoop, "session") && Ref(deathLoop, "loopData") && Ref(deathLoop, "marchHealth")
                && Ref(deathLoop, "kip") && Ref(deathLoop, "fade"));

            Check("Raid: sin texto extra (ni RaidDirector con contador ni MercyPromptPlaceholder ni TestSceneRestarter)",
                Find<RaidDirector>(scene) == null && Find<MercyPromptPlaceholder>(scene) == null && Find<TestSceneRestarter>(scene) == null);
            Check("Raid: sin disparador de combate extra (un solo enemigo común y uno con peso)",
                CountComponents<TrainingAttacker>(scene) == 2);
        }

        // ------------------------------------------------------------------ Act1_Flashback

        private static void CheckFlashbackScene()
        {
            Check("Act1_Flashback.unity existe", File.Exists(DevSetup.Act1FlashbackScenePath));
            if (!File.Exists(DevSetup.Act1FlashbackScenePath))
            {
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(DevSetup.Act1FlashbackScenePath, OpenSceneMode.Single);
            PlayerController march = Find<PlayerController>(scene);
            FlashbackDirector director = Find<FlashbackDirector>(scene);
            MalenAlly malen = Find<MalenAlly>(scene);
            Light2D tint = Find<Light2D>(scene);

            Check("Flashback: cámara, March, Malen, director y luz global presentes",
                Find<Camera>(scene) != null && march != null && malen != null && director != null
                && tint != null && tint.lightType == Light2D.LightType.Global);
            if (march == null || malen == null || director == null)
            {
                return;
            }

            Check("Flashback: Kip no está", Find<KipCompanion>(scene) == null);
            Check("Flashback: sin PlayerMorality (la moral no cambia ni rematando ni perdonando)",
                Find<PlayerMorality>(scene) == null && !Ref(march, "morality"));
            Check("Flashback: March con mercyData (remata y perdona con los mismos controles) y mismo parry",
                Ref(march, "mercyData") && Ref(march, "parryData") && Ref(march, "attackData") && Ref(march, "movementData"));
            Check("Flashback: March sin ScrapCollector (no hay chatarra que perder)", march.GetComponent<ScrapCollector>() == null);

            TrainingAttacker[] enemies = scene.GetRootGameObjects().Length == 0
                ? new TrainingAttacker[0]
                : FindAll<TrainingAttacker>(scene);
            bool allCommon = enemies.Length >= 2 && enemies.Length <= 3;
            foreach (TrainingAttacker enemy in enemies)
            {
                allCommon &= enemy.Weight == EnemyWeight.Common && enemy.Health != null;
            }

            Check("Flashback: 2 o 3 enemigos comunes", allCommon);
            Check("Flashback: director con todas las referencias y la lista de enemigos",
                Ref(director, "session") && Ref(director, "data") && Ref(director, "loopData") && Ref(director, "marchHealth")
                && Ref(director, "fade") && Ref(director, "tintLight")
                && new SerializedObject(director).FindProperty("enemies").arraySize == enemies.Length);

            SerializedObject malenSo = new SerializedObject(malen);
            SerializedObject marchSo = new SerializedObject(march);
            Check("Flashback: Malen comparte el PlayerParryData de March y toma los colores de su PlayerFeedbackTint",
                malenSo.FindProperty("parryData").objectReferenceValue == marchSo.FindProperty("parryData").objectReferenceValue
                && malenSo.FindProperty("parryColors").objectReferenceValue == march.GetComponent<PlayerFeedbackTint>());
            Check("Flashback: Malen con enemigos, marcas pálidas y visual",
                Ref(malen, "data") && Ref(malen, "visual") && Ref(malen, "marks")
                && new SerializedObject(malen).FindProperty("enemies").arraySize == enemies.Length);
            Check("Flashback: Malen no es dañable ni jugable",
                malen.GetComponent<IDamageable>() == null && malen.GetComponent<PlayerController>() == null
                && malen.GetComponent<Collider2D>() == null);
        }

        // ------------------------------------------------------------------ Act1_Closing

        private static void CheckClosingScene()
        {
            Check("Act1_Closing.unity existe", File.Exists(DevSetup.Act1ClosingScenePath));
            if (!File.Exists(DevSetup.Act1ClosingScenePath))
            {
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(DevSetup.Act1ClosingScenePath, OpenSceneMode.Single);
            PlayerController march = Find<PlayerController>(scene);
            Act1ClosingDirector director = Find<Act1ClosingDirector>(scene);
            KipCompanion kip = Find<KipCompanion>(scene);

            Check("Closing: cámara, March, Kip y director presentes",
                Find<Camera>(scene) != null && march != null && kip != null && director != null);
            if (march == null || director == null)
            {
                return;
            }

            Check("Closing: director con todas las referencias",
                Ref(director, "session") && Ref(director, "data") && Ref(director, "loopData") && Ref(director, "march")
                && Ref(director, "zone") && Ref(director, "malen") && Ref(director, "malenRenderer")
                && Ref(director, "malenExitPoint") && Ref(director, "person") && Ref(director, "personVisual")
                && Ref(director, "personRenderer") && Ref(director, "personKneel") && Ref(director, "personExitPoint")
                && Ref(director, "subtitle") && Ref(director, "endCard") && Ref(director, "fade"));

            GameObject malen = Root(scene, DevSetup.ClosingMalenName);
            GameObject person = Root(scene, DevSetup.ClosingPersonName);
            Check("Closing: Malen y la persona tienen marcas pálidas; la persona puede arrodillarse",
                malen != null && person != null && malen.GetComponent<PaleMarks>() != null
                && person.GetComponent<PaleMarks>() != null && person.GetComponent<BeggingVisual>() != null);
            Check("Closing: Kip sin amenazas ni chatarra (no reacciona a nada)",
                kip != null && new SerializedObject(kip).FindProperty("threatSources").arraySize == 0
                && new SerializedObject(kip).FindProperty("scavengeTargets").arraySize == 0);
            Check("Closing: sin enemigos, sin PlayerMorality y sin piedad en March",
                CountComponents<TrainingAttacker>(scene) == 0 && Find<PlayerMorality>(scene) == null && !Ref(march, "mercyData"));

            ClosingSubtitle[] texts = FindAll<ClosingSubtitle>(scene);
            Check("Closing: dos textos placeholder (subtítulo y tarjeta de fin)", texts.Length == 2);

            Transform malenExit = Root(scene, DevSetup.ClosingMalenExitName)?.transform;
            Camera camera = Find<Camera>(scene);
            bool exitsOffFrame = false;
            if (camera != null && malenExit != null && Root(scene, DevSetup.ClosingPersonExitName) != null)
            {
                exitsOffFrame = IsOffFrame(camera, malenExit.position)
                    && IsOffFrame(camera, Root(scene, DevSetup.ClosingPersonExitName).transform.position);
            }

            Check("Closing: las salidas de Malen y de la persona están fuera de cuadro", exitsOffFrame);
        }

        // ------------------------------------------------------------------ Build Settings

        private static void CheckBuildSettings()
        {
            string[] expectedPrefix =
            {
                "Assets/Scenes/Boot/Boot.unity",
                "Assets/Scenes/SampleScene.unity",
                DevSetup.TestScenePath,
                DevSetup.CampScenePath,
                DevSetup.Act1OpeningScenePath
            };

            EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
            bool prefixIntact = scenes.Length >= expectedPrefix.Length + 3;
            for (int i = 0; prefixIntact && i < expectedPrefix.Length; i++)
            {
                prefixIntact &= scenes[i].path == expectedPrefix[i];
            }

            Check("Build Settings: los índices existentes no se movieron", prefixIntact);
            Check("Build Settings: Raid, Flashback y Closing al final, en ese orden",
                prefixIntact && scenes[expectedPrefix.Length].path == DevSetup.Act1RaidScenePath
                && scenes[expectedPrefix.Length + 1].path == DevSetup.Act1FlashbackScenePath
                && scenes[expectedPrefix.Length + 2].path == DevSetup.Act1ClosingScenePath);
            Check("Build Settings: las tres escenas nuevas están activadas",
                DevSetup.IsSceneInBuild(DevSetup.Act1RaidScenePath) && DevSetup.IsSceneInBuild(DevSetup.Act1FlashbackScenePath)
                && DevSetup.IsSceneInBuild(DevSetup.Act1ClosingScenePath));
        }

        // ------------------------------------------------------------------ Utilidades

        private static bool IsOffFrame(Camera camera, Vector3 world)
        {
            Vector3 view = camera.WorldToViewportPoint(world);
            return view.x < -0.05f || view.x > 1.05f || view.y < -0.05f || view.y > 1.05f;
        }

        private static int CountPickups(Scene scene)
        {
            int count = 0;
            foreach (ScrapPickup pickup in FindAll<ScrapPickup>(scene))
            {
                if (Ref(pickup, "session"))
                {
                    count++;
                }
            }

            return count;
        }

        private static int CountComponents<T>(Scene scene) where T : Component
        {
            return FindAll<T>(scene).Length;
        }

        private static T[] FindAll<T>(Scene scene) where T : Component
        {
            System.Collections.Generic.List<T> found = new System.Collections.Generic.List<T>();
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
            Debug.Log($"[Act1StoryChecks] {(passed ? "PASS" : "FAIL")} {name}");
        }
    }
}
