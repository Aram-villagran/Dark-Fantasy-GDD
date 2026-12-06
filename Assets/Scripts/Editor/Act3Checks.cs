using System.Collections.Generic;
using System.IO;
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
    /// Checks estáticos del Acto III: assets de datos, reglas puras (bandas, reacciones, finales), las cuatro escenas
    /// (último fuego, Tessa, Bóveda, epílogo), el Act3CampRouter de Camp y Build Settings. La prueba de Play Mode vive
    /// en <see cref="Act3PlaymodeChecks"/>.
    /// Ejecutable con -executeMethod DarkFantasyGD.EditorTools.Act3Checks.RunAct3Checks (-quit).
    /// </summary>
    public static class Act3Checks
    {
        private static int _failures;

        [MenuItem("DarkFantasyGD/Checks/Act3")]
        public static void RunAct3Checks()
        {
            _failures = 0;

            Act3Data data = AssetDatabase.LoadAssetAtPath<Act3Data>(DevSetup.Act3DataAssetPath);
            CheckData(data);
            CheckRules(data);
            CheckLastFireScene(data);
            CheckTessaScene(data);
            CheckVaultScene(data);
            CheckEpilogueScene(data);
            CheckCamp();
            CheckBuildSettings(data);

            Debug.Log($"[Act3Checks] Fallos: {_failures}");
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(_failures > 0 ? 1 : 0);
            }
        }

        /// <summary>Prueba en Play Mode (la lógica vive en <see cref="Act3PlaymodeChecks"/>).</summary>
        [MenuItem("DarkFantasyGD/Checks/Act3 (Play Mode)")]
        public static void RunAct3PlaymodeChecks()
        {
            Act3PlaymodeChecks.Begin();
        }

        // ------------------------------------------------------------------ Datos

        private static void CheckData(Act3Data data)
        {
            HealthData malenHealth = AssetDatabase.LoadAssetAtPath<HealthData>(DevSetup.Act3MalenHealthAssetPath);
            HealthData weightyHealth = AssetDatabase.LoadAssetAtPath<HealthData>(DevSetup.Act3VaultWeightyHealthAssetPath);
            TrainingAttackerData malenAttacker = AssetDatabase.LoadAssetAtPath<TrainingAttackerData>(DevSetup.Act3MalenAttackerAssetPath);
            TrainingAttackerData weightyAttacker = AssetDatabase.LoadAssetAtPath<TrainingAttackerData>(DevSetup.Act3VaultWeightyAttackerAssetPath);

            Check("los cinco assets del Acto III existen (Act3Data, dos vidas, dos atacantes)",
                data != null && malenHealth != null && weightyHealth != null && malenAttacker != null && weightyAttacker != null);
            if (data == null || malenHealth == null || weightyHealth == null || malenAttacker == null || weightyAttacker == null)
            {
                return;
            }

            Check("vida de Malen mayor que la del enemigo con peso de la Bóveda",
                malenHealth.MaxHealth > weightyHealth.MaxHealth && weightyHealth.MaxHealth > 0f);
            Check("Malen y el enemigo de la Bóveda son enemigos con peso",
                malenAttacker.Weight == EnemyWeight.Weighty && weightyAttacker.Weight == EnemyWeight.Weighty);
            Check("Malen es más rápido que el enemigo con peso y ambos hacen daño",
                malenAttacker.MoveSpeed >= weightyAttacker.MoveSpeed && malenAttacker.Damage > 0f && weightyAttacker.Damage > 0f);

            Check("Act3Data: nombres de escena del Acto III",
                data.LastFireSceneName == "Act3_LastFire" && data.TessaSceneName == "Act3_Tessa"
                && data.VaultSceneName == "Act3_Boveda" && data.EpilogueSceneName == "Act3_Epilogue");
            Check("Act3Data: los nombres de escena coinciden con los archivos",
                File.Exists(SceneFile(data.LastFireSceneName)) && File.Exists(SceneFile(data.TessaSceneName))
                && File.Exists(SceneFile(data.VaultSceneName)) && File.Exists(SceneFile(data.EpilogueSceneName)));
            Check("Act3Data: depuración del Acto II cerrado activada por defecto", data.AssumeAct2ClosedOnDirectOpen);

            Check("Act3Data: tablas de reacción de 5 niveles",
                data.ToldReactionByLevel != null && data.ToldReactionByLevel.Length == 5
                && data.DiscoveredReactionByLevel != null && data.DiscoveredReactionByLevel.Length == 5);

            bool reactionsValid = true;
            for (int level = 1; level <= 5; level++)
            {
                reactionsValid &= data.ReactionFor(KipTruthChoice.Told, level) != KipFinalReaction.None;
                reactionsValid &= data.ReactionFor(KipTruthChoice.Silent, level) != KipFinalReaction.None;
            }

            Check("ReactionFor cubre los niveles 1..5 para Told y Silent con una reacción válida", reactionsValid);
            Check("ReactionFor con decisión None devuelve None",
                data.ReactionFor(KipTruthChoice.None, 3) == KipFinalReaction.None);
            Check("ReactionFor acota niveles fuera de rango (0 como 1, 9 como 5)",
                data.ReactionFor(KipTruthChoice.Told, 0) == data.ReactionFor(KipTruthChoice.Told, 1)
                && data.ReactionFor(KipTruthChoice.Told, 9) == data.ReactionFor(KipTruthChoice.Told, 5)
                && data.ReactionFor(KipTruthChoice.Silent, -3) == data.ReactionFor(KipTruthChoice.Silent, 1));
            Check("tabla de reacciones: despiadado (1) se venga y compasivo (5) se queda, contando o callando",
                data.ReactionFor(KipTruthChoice.Told, 1) == KipFinalReaction.Avenges
                && data.ReactionFor(KipTruthChoice.Told, 5) == KipFinalReaction.Stays
                && data.ReactionFor(KipTruthChoice.Silent, 1) == KipFinalReaction.Avenges
                && data.ReactionFor(KipTruthChoice.Silent, 5) == KipFinalReaction.Stays);
            Check("tabla de reacciones: las tres reacciones son alcanzables",
                TableHas(data, KipFinalReaction.Stays) && TableHas(data, KipFinalReaction.Leaves)
                && TableHas(data, KipFinalReaction.Avenges));

            bool endingsComplete = true;
            foreach (Act3MoralBand band in new[] { Act3MoralBand.Compassionate, Act3MoralBand.Center, Act3MoralBand.Ruthless })
            {
                foreach (Act3MalenOutcome outcome in new[] { Act3MalenOutcome.Executed, Act3MalenOutcome.Spared })
                {
                    endingsComplete &= data.TryGetEnding(band, outcome, out Act3Ending ending)
                                       && ending.band == band && ending.outcome == outcome
                                       && !string.IsNullOrEmpty(ending.endCardText);
                }
            }

            Check("TryGetEnding devuelve un final para cada banda x desenlace", endingsComplete);
            Check("TryGetEnding con desenlace None devuelve false",
                !data.TryGetEnding(Act3MoralBand.Center, Act3MalenOutcome.None, out _));

            bool everyLevel = true;
            for (int level = 1; level <= 5; level++)
            {
                everyLevel &= data.TryGetEnding(Act3Rules.BandFor(level), Act3MalenOutcome.Executed, out _)
                              && data.TryGetEnding(Act3Rules.BandFor(level), Act3MalenOutcome.Spared, out _);
            }

            Check("hay final para cada nivel 1..5 y cada desenlace", everyLevel);

            Check("Act3Data: escena de Tessa con líneas, marcas y velocidades por día",
                data.TessaBeatLines != null && data.TessaBeatLines.Length == 3 && AllNonEmpty(data.TessaBeatLines)
                && data.TessaMarksByBeat != null && data.TessaMarksByBeat.Length >= 3
                && data.TessaSpeedByBeat != null && data.TessaSpeedByBeat.Length >= 3
                && Ascending(data.TessaMarksByBeat) && IsRange01(data.TessaMarksByBeat)
                && Descending(data.TessaSpeedByBeat) && AllPositive(data.TessaSpeedByBeat));
            Check("Act3Data: nombres de los dos enemigos con peso y de Malen",
                data.WeightyNames != null && data.WeightyNames.Length == 2 && AllNonEmpty(data.WeightyNames)
                && !string.IsNullOrWhiteSpace(data.MalenName) && !string.IsNullOrWhiteSpace(data.DiscoveryLine));
            Check("Act3Data: líneas de Kip y de contárselo no vacías",
                AllNonEmpty(data.TellLines) && !string.IsNullOrWhiteSpace(data.KipStaysLine)
                && !string.IsNullOrWhiteSpace(data.KipLeavesLine) && !string.IsNullOrWhiteSpace(data.KipAvengesLine)
                && !string.IsNullOrWhiteSpace(data.TellPrompt));
            Check("Act3Data: radios y tiempos válidos (callar más amplio que contar, trampa no letal)",
                data.TellRadius > 0f && data.SilentCommitRadius > data.TellRadius && data.LineDuration > 0f
                && data.KipTrapDamage > 0 && data.KipWalkSpeed > 0f && data.TessaBeatRadius > 0f
                && data.FireReachRadius > 0f && data.EpilogueHoldSeconds > 0f && data.EndCardDuration > 0f
                && data.ToEpilogueDelay >= 0f && data.DecisionLineDuration > 0f);
            Check("Act3Data: duelo con Malen válido (fracción final, combo, embestida, guardia, aviso lento)",
                data.MalenFinalPhaseFraction > 0f && data.MalenFinalPhaseFraction < 1f && data.MalenComboLength >= 1
                && data.MalenDashSpeed > 0f && data.MalenDashDuration > 0f && data.MalenGuardChance >= 0f
                && data.MalenGuardChance <= 1f && data.MalenFinalTelegraphMultiplier >= 1f);
            Check("Act3Data: luces del fuego decrecientes (cálido > austero > apagado)",
                data.FireLightWarmIntensity > data.FireLightAustereIntensity
                && data.FireLightAustereIntensity > data.FireLightDeadIntensity);

            MoralityData morality = AssetDatabase.LoadAssetAtPath<MoralityData>(DevSetup.MoralityDataFolder + "/DefaultMorality.asset");
            Check("MoralityData: pesos +8 al perdonar y -15 al rematar (los deltas que usan los checks de Play Mode)",
                morality != null && morality.WeightySpareDelta == 8 && morality.WeightyExecuteDelta == -15);

            bool clean = true;
            foreach (string file in Directory.GetFiles("Assets/Scripts/Story", "Act3*.cs"))
            {
                string text = File.ReadAllText(file);
                clean &= !System.Text.RegularExpressions.Regex.IsMatch(text,
                    @"FindObjectOfType|FindObjectsOfType|GameObject\.Find|Camera\.main|Debug\.Log\(");
            }

            Check("Story/Act3*: sin Find, Camera.main ni Debug.Log", clean);
        }

        private static bool TableHas(Act3Data data, KipFinalReaction reaction)
        {
            for (int level = 1; level <= 5; level++)
            {
                if (data.ReactionFor(KipTruthChoice.Told, level) == reaction
                    || data.ReactionFor(KipTruthChoice.Silent, level) == reaction)
                {
                    return true;
                }
            }

            return false;
        }

        private static string SceneFile(string sceneName)
        {
            return "Assets/Scenes/Levels/" + sceneName + ".unity";
        }

        private static bool AllNonEmpty(string[] lines)
        {
            if (lines == null || lines.Length == 0)
            {
                return false;
            }

            foreach (string line in lines)
            {
                if (string.IsNullOrWhiteSpace(line))
                {
                    return false;
                }
            }

            return true;
        }

        private static bool Ascending(float[] values)
        {
            for (int i = 1; i < values.Length; i++)
            {
                if (values[i] < values[i - 1])
                {
                    return false;
                }
            }

            return true;
        }

        private static bool Descending(float[] values)
        {
            for (int i = 1; i < values.Length; i++)
            {
                if (values[i] > values[i - 1])
                {
                    return false;
                }
            }

            return true;
        }

        private static bool IsRange01(float[] values)
        {
            foreach (float value in values)
            {
                if (value < 0f || value > 1f)
                {
                    return false;
                }
            }

            return true;
        }

        private static bool AllPositive(float[] values)
        {
            foreach (float value in values)
            {
                if (value <= 0f)
                {
                    return false;
                }
            }

            return true;
        }

        // ------------------------------------------------------------------ Reglas puras

        private static void CheckRules(Act3Data data)
        {
            Check("Act3Rules.BandFor: 5 y 4 compasivo, 3 y 2 centro, 1 despiadado",
                Act3Rules.BandFor(5) == Act3MoralBand.Compassionate && Act3Rules.BandFor(4) == Act3MoralBand.Compassionate
                && Act3Rules.BandFor(3) == Act3MoralBand.Center && Act3Rules.BandFor(2) == Act3MoralBand.Center
                && Act3Rules.BandFor(1) == Act3MoralBand.Ruthless);
            Check("Act3Rules.BandFor acota los extremos (0 despiadado, 9 compasivo)",
                Act3Rules.BandFor(0) == Act3MoralBand.Ruthless && Act3Rules.BandFor(9) == Act3MoralBand.Compassionate);
            Check("Act3Rules.BandFor(MoralLevel) coincide con el entero",
                Act3Rules.BandFor((MoralLevel)5) == Act3MoralBand.Compassionate
                && Act3Rules.BandFor((MoralLevel)3) == Act3MoralBand.Center
                && Act3Rules.BandFor((MoralLevel)1) == Act3MoralBand.Ruthless);

            if (data == null)
            {
                return;
            }

            // Finales por defecto: se comparan con la tabla de datos tal como está guardada.
            bool ok = data.TryGetEnding(Act3MoralBand.Compassionate, Act3MalenOutcome.Spared, out Act3Ending a)
                      && a.fire == Act3FireState.Warm && a.sprouts && !a.whiteAsh && a.malenInEpilogue;
            Check("final compasivo + perdonar: fuego cálido, brotes, sin ceniza, Malen presente", ok);

            ok = data.TryGetEnding(Act3MoralBand.Compassionate, Act3MalenOutcome.Executed, out Act3Ending b)
                 && b.fire == Act3FireState.Warm && !b.sprouts && !b.whiteAsh && !b.malenInEpilogue
                 && !string.IsNullOrEmpty(b.malenLine);
            Check("final compasivo + rematar: fuego cálido, sin Malen, con su última línea", ok);

            ok = data.TryGetEnding(Act3MoralBand.Center, Act3MalenOutcome.Executed, out Act3Ending c)
                 && c.fire == Act3FireState.Austere && !c.sprouts && !c.whiteAsh && !c.malenInEpilogue;
            Check("final centro + rematar: fuego austero, sin brotes ni ceniza ni Malen", ok);

            ok = data.TryGetEnding(Act3MoralBand.Center, Act3MalenOutcome.Spared, out Act3Ending d)
                 && d.fire == Act3FireState.Austere && d.malenInEpilogue;
            Check("final centro + perdonar: fuego austero, Malen presente", ok);

            ok = data.TryGetEnding(Act3MoralBand.Ruthless, Act3MalenOutcome.Executed, out Act3Ending e)
                 && e.fire == Act3FireState.Dead && !e.sprouts && e.whiteAsh && !e.malenInEpilogue;
            Check("final despiadado + rematar: fuego apagado, ceniza blanca, sin Malen", ok);

            ok = data.TryGetEnding(Act3MoralBand.Ruthless, Act3MalenOutcome.Spared, out Act3Ending f)
                 && f.fire == Act3FireState.Dead && f.whiteAsh && f.malenInEpilogue && !string.IsNullOrEmpty(f.malenLine);
            Check("final despiadado + perdonar: fuego apagado, ceniza, Malen presente con su línea", ok);
        }

        // ------------------------------------------------------------------ Último fuego

        private static void CheckLastFireScene(Act3Data data)
        {
            string path = DevSetup.Act3LastFireScenePath;
            Check("LastFire: la escena existe", File.Exists(path));
            if (!File.Exists(path))
            {
                return;
            }

            string p = DevSetup.Act3LastFirePrefix;
            Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            PlayerController march = Find<PlayerController>(scene);
            Act3LastFireDirector director = Find<Act3LastFireDirector>(scene);
            Act3KipActor kip = Find<Act3KipActor>(scene);
            GameObject exitGo = Root(scene, p + "CraterExit");
            Check("LastFire: cámara, March, director, Kip, hoguera y salida presentes",
                Find<Camera>(scene) != null && march != null && director != null && kip != null
                && Find<Campfire>(scene) != null && exitGo != null);
            if (march == null || director == null || kip == null || exitGo == null)
            {
                return;
            }

            Check("LastFire: March con PlayerMorality y vida",
                march.GetComponent<PlayerMorality>() != null && march.GetComponent<Health>() != null);
            NullRefs("LastFire: director con todas las referencias", director);
            NullRefs("LastFire: Kip actor con todas las referencias", kip);

            KipCompanion companion = kip.GetComponent<KipCompanion>();
            Check("LastFire: el KipCompanion está desactivado (Kip se queda donde lo coloca el director)",
                companion != null && !companion.enabled);

            SceneExit exit = exitGo.GetComponent<SceneExit>();
            BoxCollider2D trigger = exitGo.GetComponent<BoxCollider2D>();
            Check("LastFire: la salida es un SceneExit de destino Camp con trigger pequeño",
                exit != null && trigger != null && trigger.isTrigger && trigger.size.x <= 1f && trigger.size.y <= 1f
                && new SerializedObject(exit).FindProperty("destination").enumValueIndex == (int)SceneExit.Destination.Camp
                && Ref(exit, "loopData") && Ref(exit, "playerBody") && Ref(exit, "fade"));

            if (data != null)
            {
                float marchToExit = Vector2.Distance(march.transform.position, exitGo.transform.position);
                Check("LastFire: March empieza fuera del radio de «callar» (no se decide solo al entrar)",
                    marchToExit > data.SilentCommitRadius);
                Check("LastFire: el radio de «callar» ocurre antes de tocar el trigger de la salida",
                    data.SilentCommitRadius > trigger.size.x * 0.5f + 0.5f);
            }

            Transform side = Root(scene, p + "KipSide") != null ? Root(scene, p + "KipSide").transform : null;
            Transform across = Root(scene, p + "KipAcross") != null ? Root(scene, p + "KipAcross").transform : null;
            Transform apart = Root(scene, p + "KipApart") != null ? Root(scene, p + "KipApart").transform : null;
            Transform leave = Root(scene, p + "KipLeave") != null ? Root(scene, p + "KipLeave").transform : null;
            Check("LastFire: marcadores de Kip (lado, enfrente, lejos, salida)",
                side != null && across != null && apart != null && leave != null);
            if (side != null && across != null && apart != null)
            {
                Vector2 fire = Vector2.zero;
                Check("LastFire: Kip está más cerca del fuego al lado que enfrente y más lejos aún aparte",
                    Vector2.Distance(side.position, fire) <= Vector2.Distance(apart.position, fire)
                    && Vector2.Distance(across.position, fire) <= Vector2.Distance(apart.position, fire));
            }
        }

        // ------------------------------------------------------------------ Tessa

        private static void CheckTessaScene(Act3Data data)
        {
            string path = DevSetup.Act3TessaScenePath;
            Check("Tessa: la escena existe", File.Exists(path));
            if (!File.Exists(path))
            {
                return;
            }

            string p = DevSetup.Act3TessaPrefix;
            Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            PlayerController tessa = Find<PlayerController>(scene);
            Act3TessaDirector director = Find<Act3TessaDirector>(scene);
            Check("Tessa: cámara, jugable y director presentes", Find<Camera>(scene) != null && tessa != null && director != null);
            if (tessa == null || director == null)
            {
                return;
            }

            Check("Tessa: sin moral, sin Kip y con marcas pálidas",
                tessa.GetComponent<PlayerMorality>() == null && Find<PlayerMorality>(scene) == null
                && Find<KipCompanion>(scene) == null && tessa.GetComponent<PaleMarks>() != null);
            NullRefs("Tessa: director con todas las referencias", director);

            SerializedProperty beats = new SerializedObject(director).FindProperty("beatPoints");
            bool beatNames = beats != null && beats.arraySize == 3;
            for (int i = 0; beatNames && i < 3; i++)
            {
                Object point = beats.GetArrayElementAtIndex(i).objectReferenceValue;
                beatNames &= point != null && point.name == p + "Beat_" + (i + 1);
            }

            Check("Tessa: tres puntos Tessa_Beat_1..3 en orden", beatNames);
            if (data != null && beats != null)
            {
                Check("Tessa: los puntos coinciden con las líneas, marcas y velocidades de Act3Data",
                    beats.arraySize == data.TessaBeatLines.Length && beats.arraySize <= data.TessaMarksByBeat.Length
                    && beats.arraySize <= data.TessaSpeedByBeat.Length);
            }

            Light2D light = Find<Light2D>(scene);
            Check("Tessa: luz global de la escena", light != null && light.lightType == Light2D.LightType.Global);
        }

        // ------------------------------------------------------------------ Bóveda

        private static void CheckVaultScene(Act3Data data)
        {
            string path = DevSetup.Act3VaultScenePath;
            Check("Bóveda: la escena existe", File.Exists(path));
            if (!File.Exists(path))
            {
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            PlayerController march = Find<PlayerController>(scene);
            Act3VaultDirector director = Find<Act3VaultDirector>(scene);
            Act3MalenBoss boss = Find<Act3MalenBoss>(scene);
            Check("Bóveda: cámara, March, director y jefe presentes",
                Find<Camera>(scene) != null && march != null && director != null && boss != null);
            if (march == null || director == null || boss == null)
            {
                return;
            }

            Check("Bóveda: March con PlayerMorality, piedad y Resplandor",
                march.GetComponent<PlayerMorality>() != null && Ref(march, "morality") && Ref(march, "mercyData")
                && Ref(march, "radianceData"));
            NullRefs("Bóveda: director con todas las referencias", director, "nameSubtitle", "lineSubtitle", "zoneLight", "kip",
                "kipLeaveMarker");
            NullRefs("Bóveda: jefe con todas las referencias", boss);

            SerializedObject directorSo = new SerializedObject(director);
            Check("Bóveda: opcionales cableados (nombres, líneas, luz, Kip y marcador de salida)",
                Ref(director, "nameSubtitle") && Ref(director, "lineSubtitle") && Ref(director, "zoneLight")
                && Ref(director, "kip") && Ref(director, "kipLeaveMarker"));

            SerializedProperty commonsProp = directorSo.FindProperty("commonEnemies");
            SerializedProperty weightiesProp = directorSo.FindProperty("weightyEnemies");
            TrainingAttacker malen = directorSo.FindProperty("malen").objectReferenceValue as TrainingAttacker;
            Check("Bóveda: cuatro comunes y dos enemigos con peso",
                commonsProp != null && commonsProp.arraySize == 4 && weightiesProp != null && weightiesProp.arraySize == 2);

            bool kinds = commonsProp != null && weightiesProp != null;
            for (int i = 0; kinds && i < commonsProp.arraySize; i++)
            {
                TrainingAttacker enemy = commonsProp.GetArrayElementAtIndex(i).objectReferenceValue as TrainingAttacker;
                kinds &= enemy != null && enemy.Weight == EnemyWeight.Common && enemy.gameObject.activeSelf;
            }

            for (int i = 0; kinds && i < weightiesProp.arraySize; i++)
            {
                TrainingAttacker enemy = weightiesProp.GetArrayElementAtIndex(i).objectReferenceValue as TrainingAttacker;
                kinds &= enemy != null && enemy.Weight == EnemyWeight.Weighty && enemy.GetComponent<PaleMarks>() != null
                         && enemy.GetComponent<BeggingVisual>() != null;
            }

            Check("Bóveda: comunes activos al guardar; con peso con marcas pálidas y súplica", kinds);

            Check("Bóveda: Malen es un enemigo con peso, inactivo al guardar, con Act3MalenBoss y su propia vida",
                malen != null && malen.Weight == EnemyWeight.Weighty && !malen.gameObject.activeSelf
                && malen.GetComponent<Act3MalenBoss>() == boss && malen.Health != null && malen.Health.Data != null);

            if (malen != null && weightiesProp != null && weightiesProp.arraySize > 0)
            {
                TrainingAttacker weighty = weightiesProp.GetArrayElementAtIndex(0).objectReferenceValue as TrainingAttacker;
                Check("Bóveda: Malen tiene más vida que los enemigos con peso",
                    weighty != null && weighty.Health != null && weighty.Health.Data != null
                    && malen.Health.Data.MaxHealth > weighty.Health.Data.MaxHealth);
            }

            GameObject gate = directorSo.FindProperty("arenaGate").objectReferenceValue as GameObject;
            Check("Bóveda: la puerta de la arena está activa al guardar y es sólida",
                gate != null && gate.activeSelf && gate.GetComponent<BoxCollider2D>() != null
                && !gate.GetComponent<BoxCollider2D>().isTrigger);

            WeightyMercySlowMotion slow = Find<WeightyMercySlowMotion>(scene);
            SerializedProperty targets = slow != null ? new SerializedObject(slow).FindProperty("targets") : null;
            bool hasMalen = false;
            for (int i = 0; targets != null && i < targets.arraySize; i++)
            {
                hasMalen |= targets.GetArrayElementAtIndex(i).objectReferenceValue == malen;
            }

            Check("Bóveda: la cámara lenta cubre a los dos enemigos con peso y a Malen",
                slow != null && Ref(slow, "data") && targets != null && targets.arraySize == 3 && hasMalen);

            RaidDeathLoop deathLoop = Find<RaidDeathLoop>(scene);
            Check("Bóveda: RaidDeathLoop cableado",
                deathLoop != null && Ref(deathLoop, "session") && Ref(deathLoop, "loopData")
                && Ref(deathLoop, "marchHealth") && Ref(deathLoop, "kip") && Ref(deathLoop, "fade"));

            int hints = 0;
            foreach (MercyHint hint in FindAll<MercyHint>(scene))
            {
                hints += Ref(hint, "data") && Ref(hint, "attacker") ? 1 : 0;
            }

            Check("Bóveda: tres avisos de piedad cableados (dos pesos y Malen)", hints == 3);

            Act3KipActor kip = Find<Act3KipActor>(scene);
            KipCompanion companion = kip != null ? kip.GetComponent<KipCompanion>() : null;
            Check("Bóveda: Kip sigue a March durante la incursión", companion != null && companion.enabled);

            if (data != null)
            {
                Check("Bóveda: hay un nombre de Act3Data por cada enemigo con peso",
                    data.WeightyNames.Length == weightiesProp.arraySize);
            }
        }

        // ------------------------------------------------------------------ Epílogo

        private static void CheckEpilogueScene(Act3Data data)
        {
            string path = DevSetup.Act3EpilogueScenePath;
            Check("Epílogo: la escena existe", File.Exists(path));
            if (!File.Exists(path))
            {
                return;
            }

            string p = DevSetup.Act3EpiloguePrefix;
            Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            PlayerController march = Find<PlayerController>(scene);
            Act3EpilogueDirector director = Find<Act3EpilogueDirector>(scene);
            Check("Epílogo: cámara, March y director presentes", Find<Camera>(scene) != null && march != null && director != null);
            if (march == null || director == null)
            {
                return;
            }

            NullRefs("Epílogo: director con todas las referencias", director);

            GameObject fire = Root(scene, p + "Fire");
            Check("Epílogo: fuego con tres variantes y luz",
                fire != null && fire.transform.Find("FireWarm") != null && fire.transform.Find("FireAustere") != null
                && fire.transform.Find("FireDead") != null && fire.transform.Find("FireLight") != null
                && fire.transform.Find("FireLight").GetComponent<Light2D>() != null);

            string[] hidden = { "Sprouts", "WhiteAsh", "ScatteredFire", "BrokenPiece", "MalenWounded" };
            bool allHidden = true;
            foreach (string name in hidden)
            {
                GameObject go = Root(scene, p + name);
                allHidden &= go != null && !go.activeSelf;
            }

            Check("Epílogo: brotes, ceniza, fuego esparcido, pieza rota y Malen empiezan INACTIVOS", allHidden);

            Act3KipActor kip = Find<Act3KipActor>(scene);
            KipCompanion companion = kip != null ? kip.GetComponent<KipCompanion>() : null;
            Check("Epílogo: Kip con el KipCompanion desactivado", companion != null && !companion.enabled);

            Check("Epílogo: March empieza a distancia del fuego",
                data != null && Vector2.Distance(march.transform.position, fire.transform.position) > data.FireReachRadius);

            Transform side = Root(scene, p + "KipSide") != null ? Root(scene, p + "KipSide").transform : null;
            Transform across = Root(scene, p + "KipAcross") != null ? Root(scene, p + "KipAcross").transform : null;
            Check("Epílogo: marcadores de Kip al lado y enfrente del fuego", side != null && across != null);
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
            Act3CampRouter router = Find<Act3CampRouter>(scene);
            Check("Camp: Camp_Act3Router presente y cableado",
                router != null && router.gameObject.name == DevSetup.Act3CampRouterName
                && Ref(router, "session") && Ref(router, "data") && Ref(router, "exit"));
            if (router == null)
            {
                return;
            }

            NullRefs("Camp: Act3CampRouter con todas las referencias", router);
            Act1CampRouter router1 = Find<Act1CampRouter>(scene);
            Act2CampRouter router2 = Find<Act2CampRouter>(scene);
            Object exit3 = new SerializedObject(router).FindProperty("exit").objectReferenceValue;
            Check("Camp: los tres routers usan la misma salida",
                router1 != null && router2 != null && exit3 != null
                && new SerializedObject(router1).FindProperty("exit").objectReferenceValue == exit3
                && new SerializedObject(router2).FindProperty("exit").objectReferenceValue == exit3);

            object[] attributes = typeof(Act3CampRouter).GetCustomAttributes(typeof(DefaultExecutionOrder), false);
            Check("Camp: Act3CampRouter corre después que los demás (DefaultExecutionOrder positivo)",
                attributes.Length == 1 && ((DefaultExecutionOrder)attributes[0]).order > 0);
        }

        // ------------------------------------------------------------------ Build Settings

        private static void CheckBuildSettings(Act3Data data)
        {
            string[] act3 =
            {
                DevSetup.Act3LastFireScenePath, DevSetup.Act3TessaScenePath,
                DevSetup.Act3VaultScenePath, DevSetup.Act3EpilogueScenePath
            };

            List<string> paths = new List<string>();
            List<bool> enabledFlags = new List<bool>();
            foreach (EditorBuildSettingsScene s in EditorBuildSettings.scenes)
            {
                paths.Add(s.path);
                enabledFlags.Add(s.enabled);
            }

            bool present = true;
            bool enabled = true;
            foreach (string path in act3)
            {
                int index = paths.IndexOf(path);
                present &= index >= 0;
                enabled &= index >= 0 && enabledFlags[index];
            }

            Check("Build Settings: las cuatro escenas del Acto III están presentes", present);
            Check("Build Settings: las cuatro escenas del Acto III están habilitadas", enabled);

            int camp = paths.IndexOf(DevSetup.CampScenePath);
            bool afterCamp = camp >= 0;
            foreach (string path in act3)
            {
                afterCamp &= paths.IndexOf(path) > camp;
            }

            Check("Build Settings: Camp va antes de las escenas del Acto III", afterCamp);

            int revelation = paths.IndexOf(DevSetup.Act2RevelationScenePath);
            bool afterAct2 = revelation >= 0;
            for (int i = 0; afterAct2 && i < act3.Length; i++)
            {
                afterAct2 &= paths.IndexOf(act3[i]) > revelation;
            }

            Check("Build Settings: las escenas del Acto III van después de las del Acto II", afterAct2);

            bool ordered = paths.IndexOf(act3[0]) >= 0;
            for (int i = 1; ordered && i < act3.Length; i++)
            {
                ordered &= paths.IndexOf(act3[i]) == paths.IndexOf(act3[i - 1]) + 1;
            }

            Check("Build Settings: LastFire, Tessa, Bóveda y epílogo van seguidas y en ese orden", ordered);

            if (data != null)
            {
                Check("Build Settings: Application.CanStreamedLevelBeLoaded ve las cuatro escenas por nombre",
                    paths.Contains(SceneFile(data.LastFireSceneName)) && paths.Contains(SceneFile(data.TessaSceneName))
                    && paths.Contains(SceneFile(data.VaultSceneName)) && paths.Contains(SceneFile(data.EpilogueSceneName)));
            }
        }

        // ------------------------------------------------------------------ Utilidades

        /// <summary>
        /// Recorre todas las propiedades serializadas de un componente y falla si alguna referencia a objeto es nula
        /// (incluye elementos de arrays). Los nombres de "optional" se ignoran.
        /// </summary>
        private static void NullRefs(string label, Object owner, params string[] optional)
        {
            List<string> nulls = new List<string>();
            SerializedProperty it = new SerializedObject(owner).GetIterator();
            while (it.NextVisible(true))
            {
                if (it.propertyType != SerializedPropertyType.ObjectReference || it.name == "m_Script"
                    || it.objectReferenceValue != null)
                {
                    continue;
                }

                if (System.Array.IndexOf(optional, it.name) >= 0)
                {
                    continue;
                }

                nulls.Add(it.propertyPath);
            }

            if (nulls.Count > 0)
            {
                Debug.Log($"[Act3Checks] referencias nulas en {label}: {string.Join(", ", nulls)}");
            }

            Check(label, nulls.Count == 0);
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
            Debug.Log($"[Act3Checks] {(passed ? "PASS" : "FAIL")} {name}");
        }
    }
}
