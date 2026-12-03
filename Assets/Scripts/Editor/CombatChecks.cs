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
