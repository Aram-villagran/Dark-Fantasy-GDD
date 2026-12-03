using System.Collections.Generic;
using DarkFantasyGD.Combat;
using DarkFantasyGD.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DarkFantasyGD.EditorTools
{
    /// <summary>
    /// Verificaciones de editor del ataque base. Ejecutable con -executeMethod.
    /// </summary>
    public static class CombatChecks
    {
        private static int _failures;

        [MenuItem("DarkFantasyGD/Checks/Attack")]
        public static void RunAttackChecks()
        {
            _failures = 0;

            Scene scene = EditorSceneManager.OpenScene(DevSetup.TestScenePath, OpenSceneMode.Single);
            PlayerController player = null;
            TrainingDummy dummy = null;

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (player == null) player = root.GetComponentInChildren<PlayerController>(true);
                if (dummy == null) dummy = root.GetComponentInChildren<TrainingDummy>(true);
            }

            PlayerAttackData data = player != null ? player.AttackData : null;
            Check("attackData asignado", data != null);
            Check("dummy con Collider2D", dummy != null && dummy.GetComponent<Collider2D>() != null);

            Check("GetCenter derecha",
                Approximately(PlayerAttackHitbox.GetCenter(new Vector2(1f, 2f), Vector2.right, 0.6f), new Vector2(1.6f, 2f)));
            Check("GetCenter izquierda",
                Approximately(PlayerAttackHitbox.GetCenter(new Vector2(1f, 2f), Vector2.left, 0.6f), new Vector2(0.4f, 2f)));
            Vector2 diagonal = new Vector2(1f, 1f).normalized;
            Check("GetCenter diagonal",
                Approximately(PlayerAttackHitbox.GetCenter(Vector2.zero, new Vector2(1f, 1f), 0.6f), diagonal * 0.6f));

            if (player != null && dummy != null && data != null)
            {
                Vector2 origin = new Vector2(dummy.transform.position.x - 1.7f, dummy.transform.position.y);
                player.transform.position = origin;
                Physics2D.SyncTransforms();

                List<IDamageable> results = new List<IDamageable>();

                int facingDummy = PlayerAttackHitbox.Query(origin, Vector2.right, data, player.transform, results);
                Check("hitbox encuentra al dummy mirando hacia él", facingDummy == 1 && results[0] == (IDamageable)dummy);

                HitInfo info = new HitInfo(player.transform, data.Damage, Vector2.right);
                Check("ReceiveHit devuelve Hit", results.Count > 0 && results[0].ReceiveHit(in info) == HitResult.Hit);
                Check("HitCount incrementa", dummy.HitCount == 1);

                int away = PlayerAttackHitbox.Query(origin, Vector2.left, data, player.transform, results);
                Check("hitbox no encuentra al dummy mirando al lado contrario", away == 0);

                int applied = PlayerAttackHitbox.Apply(origin, Vector2.right, data, player.transform);
                Check("Apply conecta un golpe", applied == 1 && dummy.HitCount == 2);
            }

            // Descarta cualquier cambio temporal: reabre la escena sin guardar.
            EditorSceneManager.OpenScene(DevSetup.TestScenePath, OpenSceneMode.Single);

            Debug.Log($"[CombatChecks] Fallos: {_failures}");
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(_failures > 0 ? 1 : 0);
            }
        }

        /// <summary>Lógica pura del resolver y configuración de la escena (sin Play Mode).</summary>
        [MenuItem("DarkFantasyGD/Checks/Parry")]
        public static void RunParryChecks()
        {
            _failures = 0;

            const float window = 0.18f;
            const float halfAngle = 60f;
            Vector2 facing = Vector2.left;
            // Dirección del atacante hacia Varen: el atacante está a la izquierda, así que apunta a la derecha.
            Vector2 fromFront = Vector2.right;

            Check("resolver: frontal dentro de ventana -> Deflected",
                ParryResolver.Resolve(true, 0.05f, window, facing, fromFront, halfAngle) == ParryOutcome.Deflected);
            Check("resolver: frontal fuera de ventana -> FailedTiming",
                ParryResolver.Resolve(true, 0.3f, window, facing, fromFront, halfAngle) == ParryOutcome.FailedTiming);
            Check("resolver: por detrás dentro de ventana -> FailedDirection",
                ParryResolver.Resolve(true, 0.05f, window, facing, Vector2.left, halfAngle) == ParryOutcome.FailedDirection);
            Check("resolver: lado a 90 grados -> FailedDirection",
                ParryResolver.Resolve(true, 0.05f, window, facing, Vector2.up, halfAngle) == ParryOutcome.FailedDirection);
            Check("resolver: diagonal a 45 grados -> Deflected",
                ParryResolver.Resolve(true, 0.05f, window, facing, new Vector2(1f, 1f), halfAngle) == ParryOutcome.Deflected);
            Check("resolver: sin parry -> NotParrying",
                ParryResolver.Resolve(false, 0.05f, window, facing, fromFront, halfAngle) == ParryOutcome.NotParrying);
            Check("resolver: vector casi cero -> FailedDirection",
                ParryResolver.Resolve(true, 0.05f, window, facing, Vector2.zero, halfAngle) == ParryOutcome.FailedDirection);

            Scene scene = EditorSceneManager.OpenScene(DevSetup.TestScenePath, OpenSceneMode.Single);
            PlayerController player = null;
            TrainingAttacker attacker = null;

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (player == null) player = root.GetComponentInChildren<PlayerController>(true);
                if (attacker == null) attacker = root.GetComponentInChildren<TrainingAttacker>(true);
            }

            Check("parryData asignado", player != null && player.ParryData != null);
            Check("PlayerFeedbackTint presente", player != null && player.GetComponent<PlayerFeedbackTint>() != null);
            Check("Training_Attacker presente", attacker != null);

            bool targetAssigned = false;
            if (attacker != null)
            {
                SerializedObject serializedAttacker = new SerializedObject(attacker);
                targetAssigned = serializedAttacker.FindProperty("target").objectReferenceValue != null;
            }

            Check("Training_Attacker con target asignado", targetAssigned);

            Debug.Log($"[CombatChecks] Fallos: {_failures}");
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(_failures > 0 ? 1 : 0);
            }
        }

        /// <summary>Smoke test del parry en Play Mode (la lógica vive en <see cref="ParryPlaymodeChecks"/>).</summary>
        [MenuItem("DarkFantasyGD/Checks/Parry (Play Mode)")]
        public static void RunParryPlaymodeChecks()
        {
            ParryPlaymodeChecks.Begin();
        }

        /// <summary>Geometría del cono, datos y configuración del enemigo en la escena (sin Play Mode).</summary>
        [MenuItem("DarkFantasyGD/Checks/Enemy")]
        public static void RunEnemyChecks()
        {
            _failures = 0;

            // Cono de ataque: 8 direcciones (360 grados) con la dirección bloqueada hacia el punto.
            const float range = 2f;
            const float halfAngle = 50f;
            Vector2 origin = new Vector2(1f, -2f);
            bool allInside = true;
            for (int i = 0; i < 8; i++)
            {
                float angle = i * 45f * Mathf.Deg2Rad;
                Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                allInside &= EnemyAttackArea.Contains(origin, direction, range, halfAngle, origin + direction * 1.4f);
            }

            Check("cono: dentro en las 8 direcciones", allInside);
            Check("cono: fuera de rango -> false",
                !EnemyAttackArea.Contains(origin, Vector2.right, range, halfAngle, origin + Vector2.right * 2.5f));
            Check("cono: punto detrás -> false",
                !EnemyAttackArea.Contains(origin, Vector2.right, range, halfAngle, origin + Vector2.left * 1.4f));
            Check("cono: objetivo movido de lado -> false",
                !EnemyAttackArea.Contains(origin, Vector2.right, range, halfAngle, origin + Vector2.up * 1.4f));
            Check("cono: punto en el origen -> false",
                !EnemyAttackArea.Contains(origin, Vector2.right, range, halfAngle, origin));
            Check("cono: dirección nula -> false",
                !EnemyAttackArea.Contains(origin, Vector2.zero, range, halfAngle, origin + Vector2.right));

            // Asset de datos.
            TrainingAttackerData assetData =
                AssetDatabase.LoadAssetAtPath<TrainingAttackerData>(DevSetup.DefaultTrainingAttackerAssetPath);
            PlayerParryData parryAsset = AssetDatabase.LoadAssetAtPath<PlayerParryData>(DevSetup.DefaultParryAssetPath);
            Check("asset TrainingAttackerData existe", assetData != null);
            Check("telegraphDuration >= 0.35",
                assetData != null && assetData.TelegraphDuration >= TrainingAttackerData.MinTelegraphDuration);
            Check("telegraphDuration >= 2 x parryWindow",
                assetData != null && parryAsset != null
                && assetData.TelegraphDuration >= 2f * parryAsset.ParryWindow);

            // Escena.
            Scene scene = EditorSceneManager.OpenScene(DevSetup.TestScenePath, OpenSceneMode.Single);
            List<TrainingAttacker> attackers = new List<TrainingAttacker>();
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                attackers.AddRange(root.GetComponentsInChildren<TrainingAttacker>(true));
            }

            Check("exactamente un TrainingAttacker", attackers.Count == 1);
            if (attackers.Count == 1)
            {
                TrainingAttacker attacker = attackers[0];
                SerializedObject so = new SerializedObject(attacker);
                Check("data asignado", so.FindProperty("data").objectReferenceValue != null);
                Check("target asignado", so.FindProperty("target").objectReferenceValue != null);

                Rigidbody2D body = attacker.GetComponent<Rigidbody2D>();
                Check("Rigidbody2D dynamic con gravedad 0",
                    body != null && body.bodyType == RigidbodyType2D.Dynamic && body.gravityScale == 0f);

                bool solid = false;
                bool trigger = false;
                foreach (Collider2D collider in attacker.GetComponents<Collider2D>())
                {
                    if (collider.isTrigger) trigger = true;
                    else solid = true;
                }

                Check("collider sólido de pies", solid);
                Check("hurtbox trigger", trigger);
                Check("LineRenderer telegraphOutline asignado",
                    so.FindProperty("telegraphOutline").objectReferenceValue != null);
                Check("LineRenderer telegraphProgress asignado",
                    so.FindProperty("telegraphProgress").objectReferenceValue != null);
            }

            Debug.Log($"[CombatChecks] Fallos: {_failures}");
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(_failures > 0 ? 1 : 0);
            }
        }

        /// <summary>Prueba del enemigo en Play Mode (la lógica vive en <see cref="EnemyPlaymodeChecks"/>).</summary>
        [MenuItem("DarkFantasyGD/Checks/Enemy (Play Mode)")]
        public static void RunEnemyPlaymodeChecks()
        {
            EnemyPlaymodeChecks.Begin();
        }

        /// <summary>Datos y configuración de vida/reinicio en la escena (sin Play Mode).</summary>
        [MenuItem("DarkFantasyGD/Checks/Health")]
        public static void RunHealthChecks()
        {
            _failures = 0;

            CheckHealthAsset("HealthData del jugador", DevSetup.DefaultPlayerHealthAssetPath);
            CheckHealthAsset("HealthData del enemigo", DevSetup.DefaultTrainingAttackerHealthAssetPath);
            Check("TestLighting en Build Settings", DevSetup.IsSceneInBuild(DevSetup.TestScenePath));

            Scene scene = EditorSceneManager.OpenScene(DevSetup.TestScenePath, OpenSceneMode.Single);
            PlayerController player = null;
            Core.TestSceneRestarter restarter = null;
            List<TrainingAttacker> attackers = new List<TrainingAttacker>();
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (player == null) player = root.GetComponentInChildren<PlayerController>(true);
                if (restarter == null) restarter = root.GetComponentInChildren<Core.TestSceneRestarter>(true);
                attackers.AddRange(root.GetComponentsInChildren<TrainingAttacker>(true));
            }

            Check("exactamente un TrainingAttacker", attackers.Count == 1);
            Check("jugador presente", player != null);

            Health playerHealth = null;
            Health attackerHealth = null;

            if (player != null)
            {
                playerHealth = player.GetComponent<Health>();
                Check("jugador con Health y data", HasHealthData(playerHealth));
                Check("PlayerController.health asignado",
                    playerHealth != null && new SerializedObject(player).FindProperty("health").objectReferenceValue == playerHealth);
                CheckBar("jugador", player.gameObject, playerHealth);
            }

            if (attackers.Count == 1)
            {
                attackerHealth = attackers[0].GetComponent<Health>();
                Check("enemigo con Health y data", HasHealthData(attackerHealth));
                Check("TrainingAttacker.health asignado",
                    attackerHealth != null
                    && new SerializedObject(attackers[0]).FindProperty("health").objectReferenceValue == attackerHealth);
                CheckBar("enemigo", attackers[0].gameObject, attackerHealth);
            }

            Check("Test_Restarter presente", restarter != null);
            if (restarter != null)
            {
                SerializedObject so = new SerializedObject(restarter);
                Check("restarter referencia la vida del jugador",
                    playerHealth != null && so.FindProperty("playerHealth").objectReferenceValue == playerHealth);
                Check("restarter referencia la vida del enemigo",
                    attackerHealth != null && so.FindProperty("enemyHealth").objectReferenceValue == attackerHealth);
            }

            Debug.Log($"[CombatChecks] Fallos: {_failures}");
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(_failures > 0 ? 1 : 0);
            }
        }

        /// <summary>Prueba de vida, daño, knockback, muerte y reinicio en Play Mode (<see cref="HealthPlaymodeChecks"/>).</summary>
        [MenuItem("DarkFantasyGD/Checks/Health (Play Mode)")]
        public static void RunHealthPlaymodeChecks()
        {
            HealthPlaymodeChecks.Begin();
        }

        private static void CheckHealthAsset(string label, string path)
        {
            HealthData data = AssetDatabase.LoadAssetAtPath<HealthData>(path);
            Check(label + " existe", data != null);
            Check(label + " con valores > 0",
                data != null && data.MaxHealth > 0f && data.InvulnerabilityDuration > 0f
                && data.KnockbackSpeed > 0f && data.KnockbackDuration > 0f);
        }

        private static bool HasHealthData(Health health)
        {
            return health != null && new SerializedObject(health).FindProperty("data").objectReferenceValue != null;
        }

        private static void CheckBar(string label, GameObject go, Health health)
        {
            HealthBarPlaceholder bar = go.GetComponent<HealthBarPlaceholder>();
            bool referenced = false;
            if (bar != null)
            {
                SerializedObject so = new SerializedObject(bar);
                referenced = health != null && so.FindProperty("health").objectReferenceValue == health;
            }

            Check("barra de vida del " + label + " presente y referenciada", referenced);
        }

        private static bool Approximately(Vector2 a, Vector2 b)
        {
            return (a - b).sqrMagnitude < 0.0001f;
        }

        private static void Check(string name, bool passed)
        {
            if (!passed) _failures++;
            Debug.Log($"[CombatChecks] {(passed ? "PASS" : "FAIL")} {name}");
        }
    }
}
