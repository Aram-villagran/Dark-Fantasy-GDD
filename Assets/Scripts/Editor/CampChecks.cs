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
using UnityEngine.SceneManagement;

namespace DarkFantasyGD.EditorTools
{
    /// <summary>
    /// Checks del campamento y del bucle incursión-campamento.
    /// Ejecutable con -executeMethod DarkFantasyGD.EditorTools.CampChecks.RunCampChecks (-quit)
    /// y CampChecks.RunCampPlaymodeChecks (Play Mode, sin -quit).
    /// </summary>
    public static class CampChecks
    {
        private static int _failures;

        [MenuItem("DarkFantasyGD/Checks/Camp")]
        public static void RunCampChecks()
        {
            _failures = 0;

            CheckMoodDefaults();
            CheckRunSession();
            CheckNightmareData();
            CheckMovementBonus();
            CheckCampScene();
            CheckRaidScene();

            Debug.Log($"[CampChecks] Fallos: {_failures}");
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(_failures > 0 ? 1 : 0);
            }
        }

        /// <summary>Prueba en Play Mode (la lógica vive en <see cref="CampPlaymodeChecks"/>).</summary>
        [MenuItem("DarkFantasyGD/Checks/Camp (Play Mode)")]
        public static void RunCampPlaymodeChecks()
        {
            CampPlaymodeChecks.Begin();
        }

        private static void CheckMoodDefaults()
        {
            CampfireMoodData data = ScriptableObject.CreateInstance<CampfireMoodData>();
            CampfireMood l1 = data.Get(MoralLevel.WhiteLight);
            CampfireMood l2 = data.Get(MoralLevel.RustedIron);
            CampfireMood l3 = data.Get(MoralLevel.WarmAsh);
            CampfireMood l4 = data.Get(MoralLevel.SereneEmber);
            CampfireMood l5 = data.Get(MoralLevel.DawnVigil);

            Check("hoguera: escala 5 > 3 > 1", l5.flameScale > l3.flameScale && l3.flameScale > l1.flameScale);
            Check("hoguera: intensidad 5 > 3 > 1", l5.lightIntensity > l3.lightIntensity && l3.lightIntensity > l1.lightIntensity);
            Check("hoguera: escala e intensidad crecen 1..5",
                l1.flameScale < l2.flameScale && l2.flameScale < l3.flameScale && l3.flameScale < l4.flameScale
                && l4.flameScale < l5.flameScale
                && l1.lightIntensity < l2.lightIntensity && l2.lightIntensity < l3.lightIntensity
                && l3.lightIntensity < l4.lightIntensity && l4.lightIntensity < l5.lightIntensity);
            Check("chispas pálidas solo en el nivel 1",
                l1.paleSparks && !l2.paleSparks && !l3.paleSparks && !l4.paleSparks && !l5.paleSparks);
            Check("nivel 1: chispas con intervalo y vida válidos", l1.paleSparkInterval > 0f && l1.paleSparkLifetime > 0f);
            Check("ningún nivel tiene luz ambiental blanca intensa",
                AmbientPower(l1) < 0.5f && AmbientPower(l2) < 0.5f && AmbientPower(l3) < 0.5f
                && AmbientPower(l4) < 0.5f && AmbientPower(l5) < 0.5f);
            Check("nivel 1 más oscuro y frío que el 5 (ambiente)", AmbientPower(l1) < AmbientPower(l5));
            Check("el nivel 5 es dorado (rojo > azul)", l5.flameColor.r > l5.flameColor.b && l5.lightColor.r > l5.lightColor.b);
            Check("transición con duración positiva", data.TransitionDuration > 0f);
            Object.DestroyImmediate(data);
        }

        private static float AmbientPower(CampfireMood mood)
        {
            return Mathf.Max(mood.ambientColor.r, Mathf.Max(mood.ambientColor.g, mood.ambientColor.b)) * mood.ambientIntensity;
        }

        private static void CheckRunSession()
        {
            RunSession session = ScriptableObject.CreateInstance<RunSession>();
            session.ResetForTest();

            Check("sesión: sin moral guardada al inicio", !session.TryGetMorality(out int none) && none == 0);
            Check("sesión nueva: HasStarted falso", !session.HasStarted);
            session.StoreMorality(42);
            Check("sesión: store y restore de la moral", session.TryGetMorality(out int stored) && stored == 42);
            session.ResetForTest();
            Check("sesión: ResetForTest borra la moral", !session.TryGetMorality(out int _));

            int scrapEvents = 0;
            session.ScrapChanged += (raid, stash) => scrapEvents++;
            session.BeginRaid();
            Check("BeginRaid: incursión activa y botín a 0", session.RaidActive && session.RaidScrap == 0 && session.HasStarted);
            session.AddRaidScrap(7);
            session.AddRaidScrap(0);
            session.AddRaidScrap(-3);
            Check("AddRaidScrap suma solo cantidades positivas", session.RaidScrap == 7);
            int lost = session.EndRaidByDeath(0.5f);
            Check("EndRaidByDeath(0.5) con 7 pierde 4", lost == 4);
            Check("guarda 3 en el campamento", session.CampStash == 3 && session.RaidScrap == 0);
            Check("LastDeathLoss registra 4 y la incursión termina", session.LastDeathLoss == 4 && !session.RaidActive);

            session.BeginRaid();
            session.AddRaidScrap(5);
            int saved = session.EndRaidAlive();
            Check("EndRaidAlive guarda todo (5)", saved == 5 && session.CampStash == 8 && session.RaidScrap == 0);

            session.BeginRaid();
            session.AddRaidScrap(4);
            Check("fracción fuera de rango se recorta (2 -> 1)", session.EndRaidByDeath(2f) == 4 && session.CampStash == 8);
            Check("ScrapChanged se emite", scrapEvents >= 6);

            Check("sin rescate pendiente al inicio", !session.PendingRescue);
            session.MarkPendingRescue();
            Check("MarkPendingRescue deja el rescate pendiente", session.PendingRescue);
            Check("ConsumePendingRescue devuelve true una vez", session.ConsumePendingRescue());
            Check("ConsumePendingRescue devuelve false después", !session.ConsumePendingRescue());

            session.ResetForTest();
            Check("ResetForTest vacía el botín y el estado",
                session.CampStash == 0 && session.RaidScrap == 0 && session.LastDeathLoss == 0 && !session.HasStarted);
            Object.DestroyImmediate(session);
        }

        /// <summary>Datos del despertar asustado en CampLoopData (rangos razonables y encaje con el despertar).</summary>
        private static void CheckNightmareData()
        {
            CampLoopData loop = AssetDatabase.LoadAssetAtPath<CampLoopData>(DevSetup.CampLoopAssetPath);
            Check("CampLoopData cargado", loop != null);
            if (loop == null)
            {
                return;
            }

            Check("pesadilla: sobresalto entre 0.1 y 0.5 s", loop.NightmareStartleDuration >= 0.1f && loop.NightmareStartleDuration <= 0.5f);
            Check("pesadilla: incorporación y sacudida razonables",
                loop.NightmareStartleAmount > 0f && loop.NightmareStartleAmount <= 60f && loop.NightmareStartleShake >= 0f);
            Check("pesadilla: 2 o 3 pulsos de respiración", loop.NightmareBreathCount >= 2 && loop.NightmareBreathCount <= 3);
            Check("pesadilla: pulso entre 0.3 y 0.8 s", loop.NightmareBreathDuration >= 0.3f && loop.NightmareBreathDuration <= 0.8f);
            Check("pesadilla: escala del pulso visible pero discreta (2%-15%)",
                loop.NightmareBreathScale >= 0.02f && loop.NightmareBreathScale <= 0.15f);
            Check("pesadilla: pausa antes de levantarse entre 0.3 y 1.2 s",
                loop.NightmarePauseBeforeRise >= 0.3f && loop.NightmarePauseBeforeRise <= 1.2f);
            Check("pesadilla: la secuencia cabe en el despertar (<= WakeUpDuration + 1 s)",
                loop.NightmareSequenceDuration <= loop.WakeUpDuration + 1f);
        }

        /// <summary>March con +12% de velocidad (10-15%); Tessa sin bonus para no alterar el Acto III.</summary>
        private static void CheckMovementBonus()
        {
            PlayerMovementData march = AssetDatabase.LoadAssetAtPath<PlayerMovementData>(DevSetup.DefaultMovementAssetPath);
            Check("March: PlayerMovementData cargado", march != null);
            if (march != null)
            {
                Check($"March: speedBonus entre 0.10 y 0.15 ({march.SpeedBonus:F2})",
                    march.SpeedBonus >= 0.10f && march.SpeedBonus <= 0.15f);
                Check($"March: velocidad efectiva = moveSpeed x (1 + bonus) ({march.EffectiveMoveSpeed:F2})",
                    Mathf.Abs(march.EffectiveMoveSpeed - march.MoveSpeed * (1f + march.SpeedBonus)) < 0.0001f
                    && Mathf.Abs(march.EffectiveMoveSpeed - 5f * 1.12f) < 0.3f);
            }

            PlayerMovementData tessa = AssetDatabase.LoadAssetAtPath<PlayerMovementData>(DevSetup.TessaMovementAssetPath);
            Check("Tessa: TessaMovement.asset existe (reejecuta Setup Act3)", tessa != null);
            if (tessa != null)
            {
                Check("Tessa: sin bonus, velocidad efectiva igual a la base de siempre (5)",
                    Mathf.Approximately(tessa.SpeedBonus, 0f) && Mathf.Abs(tessa.EffectiveMoveSpeed - 5f) < 0.0001f);
            }
        }

        private static void CheckCampScene()
        {
            Check("Camp.unity existe", System.IO.File.Exists(DevSetup.CampScenePath));
            Check("Camp en Build Settings", DevSetup.IsSceneInBuild(DevSetup.CampScenePath));
            if (!System.IO.File.Exists(DevSetup.CampScenePath))
            {
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(DevSetup.CampScenePath, OpenSceneMode.Single);
            Campfire fire = Find<Campfire>(scene);
            PlayerController march = Find<PlayerController>(scene);
            KipCompanion kip = Find<KipCompanion>(scene);
            CampArrival arrival = Find<CampArrival>(scene);
            CheckKipStone("Camp: ", kip);
            SceneExit exit = Find<SceneExit>(scene);

            Check("Camp: hoguera, March, Kip, llegada y salida presentes",
                fire != null && march != null && kip != null && arrival != null && exit != null);
            Check("Camp: refugio con restPoint y kipRestPoint",
                Root(scene, DevSetup.CampRefugeName) != null
                && Root(scene, DevSetup.CampRefugeName).transform.Find(DevSetup.CampRestPointName) != null
                && Root(scene, DevSetup.CampRefugeName).transform.Find(DevSetup.CampKipRestPointName) != null);

            if (fire != null)
            {
                Check("Campfire con todas las referencias",
                    Ref(fire, "moodData") && Ref(fire, "playerMorality") && Ref(fire, "flame") && Ref(fire, "embers")
                    && Ref(fire, "fireLight") && Ref(fire, "ambientLight") && Ref(fire, "sparkTemplate"));
            }

            if (arrival != null)
            {
                Check("CampArrival con todas las referencias",
                    Ref(arrival, "session") && Ref(arrival, "loopData") && Ref(arrival, "march") && Ref(arrival, "kip")
                    && Ref(arrival, "restPoint") && Ref(arrival, "kipRestPoint") && Ref(arrival, "spawnPoint")
                    && Ref(arrival, "fade"));
            }

            if (exit != null)
            {
                Check("salida a la incursión con referencias y destino Raid",
                    Ref(exit, "loopData") && Ref(exit, "playerBody") && Ref(exit, "session") && Ref(exit, "fade")
                    && new SerializedObject(exit).FindProperty("destination").enumValueIndex == (int)SceneExit.Destination.Raid);
            }

            if (kip != null)
            {
                Check("Kip con data, march y visual", Ref(kip, "data") && Ref(kip, "march") && Ref(kip, "visual"));
                Rigidbody2D body = kip.GetComponent<Rigidbody2D>();
                Check("Kip: Rigidbody2D kinematic", body != null && body.bodyType == RigidbodyType2D.Kinematic);
                Check("Kip no es dañable ni ataca",
                    kip.GetComponentsInChildren<IDamageable>(true).Length == 0
                    && kip.GetComponentsInChildren<IMercyTarget>(true).Length == 0
                    && kip.GetComponent<TrainingAttacker>() == null
                    && kip.GetComponent<PlayerController>() == null
                    && kip.GetComponent<Health>() == null);
                bool noSolid = true;
                foreach (Collider2D collider in kip.GetComponentsInChildren<Collider2D>(true))
                {
                    noSolid &= collider.isTrigger;
                }

                Check("Kip sin collider sólido", noSolid);
            }

            if (march != null)
            {
                PlayerMorality morality = march.GetComponent<PlayerMorality>();
                Check("March en Camp: Health, PlayerMorality con sesión y ScrapCollector",
                    march.GetComponent<Health>() != null && morality != null && Ref(morality, "session")
                    && Ref(morality, "moralityData") && march.GetComponent<ScrapCollector>() != null);
            }

            Check("Camp sin enemigos", Find<TrainingAttacker>(scene) == null);
            Check("Camp sin panel de depuración de moral (la moral se ve en el HUD)", Find<MoralityDebugPanel>(scene) == null);
        }

        private static void CheckRaidScene()
        {
            Scene scene = EditorSceneManager.OpenScene(DevSetup.TestScenePath, OpenSceneMode.Single);
            PlayerController march = Find<PlayerController>(scene);
            PlayerMorality morality = Find<PlayerMorality>(scene);
            KipCompanion kip = Find<KipCompanion>(scene);
            RaidDirector director = Find<RaidDirector>(scene);
            RaidDeathLoop deathLoop = Find<RaidDeathLoop>(scene);
            TestSceneRestarter restarter = Find<TestSceneRestarter>(scene);
            ScreenFadePlaceholder fade = Find<ScreenFadePlaceholder>(scene);
            TrainingAttacker attacker = Find<TrainingAttacker>(scene);
            GameObject returnExit = Root(scene, DevSetup.RaidCampReturnName);
            CheckKipStone("TestLighting: ", kip);

            Check("TestLighting: Kip, director, bucle de muerte y fundido presentes",
                kip != null && director != null && deathLoop != null && fade != null);
            Check("TestLighting: PlayerMorality con sesión", morality != null && Ref(morality, "session"));
            Check("TestLighting: March con ScrapCollector", march != null && march.GetComponent<ScrapCollector>() != null);
            Check("RaidDirector con referencias", director != null && Ref(director, "session") && Ref(director, "playerMorality"));
            Check("RaidDeathLoop con referencias",
                deathLoop != null && Ref(deathLoop, "session") && Ref(deathLoop, "loopData") && Ref(deathLoop, "marchHealth")
                && Ref(deathLoop, "kip") && Ref(deathLoop, "fade")
                && new SerializedObject(deathLoop).FindProperty("dragDirection").vector2Value.x < 0f);
            Check("TestSceneRestarter.reloadOnPlayerDeath = false",
                restarter != null && !new SerializedObject(restarter).FindProperty("reloadOnPlayerDeath").boolValue);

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

            Check("TestLighting: 3 o más ScrapPickup con sesión", pickups >= 3 && pickupsOk);

            if (kip != null)
            {
                SerializedObject so = new SerializedObject(kip);
                SerializedProperty threats = so.FindProperty("threatSources");
                SerializedProperty targets = so.FindProperty("scavengeTargets");
                Check("Kip: threatSources = Training_Attacker",
                    threats.arraySize == 1 && threats.GetArrayElementAtIndex(0).objectReferenceValue == attacker);
                Check("Kip: scavengeTargets = todas las pickups", targets.arraySize == pickups && pickups > 0);
            }

            SceneExit exit = returnExit != null ? returnExit.GetComponent<SceneExit>() : null;
            Check("Raid_CampReturn: SceneExit hacia Camp con sesión",
                exit != null && Ref(exit, "loopData") && Ref(exit, "playerBody") && Ref(exit, "session")
                && new SerializedObject(exit).FindProperty("destination").enumValueIndex == (int)SceneExit.Destination.Camp);
        }

        // ------------------------------------------------------------------ Utilidades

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

        /// <summary>Kip testigo del Veredicto: piedra hija con sprite cableada en KipCompanion y KipData con valores válidos.</summary>
        private static void CheckKipStone(string prefix, KipCompanion kip)
        {
            if (kip == null)
            {
                return;
            }

            Transform stone = kip.transform.Find(DevSetup.KipStoneName);
            SerializedObject so = new SerializedObject(kip);
            Check(prefix + "Kip con piedra placeholder (hijo Stone con sprite, cableado en KipCompanion)",
                stone != null && stone.GetComponent<SpriteRenderer>() != null
                && stone.GetComponent<SpriteRenderer>().sprite != null
                && so.FindProperty("stone") != null && so.FindProperty("stone").objectReferenceValue == stone);

            KipData data = so.FindProperty("data").objectReferenceValue as KipData;
            Check(prefix + "KipData con valores válidos del testigo del Veredicto", data != null && data.IsStoneConfigValid());
        }

        private static bool Ref(Object owner, string property)
        {
            SerializedProperty prop = new SerializedObject(owner).FindProperty(property);
            return prop != null && prop.objectReferenceValue != null;
        }

        private static void Check(string name, bool passed)
        {
            if (!passed) _failures++;
            Debug.Log($"[CampChecks] {(passed ? "PASS" : "FAIL")} {name}");
        }
    }
}
