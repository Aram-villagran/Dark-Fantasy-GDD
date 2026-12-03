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
