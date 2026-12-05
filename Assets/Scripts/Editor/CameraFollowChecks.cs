using System.IO;
using System.Text.RegularExpressions;
using DarkFantasyGD.CameraRig;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DarkFantasyGD.EditorTools
{
    /// <summary>
    /// Checks estáticos de la cámara con seguimiento: dato por defecto, reglas del proyecto en CameraRig y que
    /// cada escena de Camp y del Acto I tenga CameraFollow2D con data y objetivo principal.
    /// Ejecutable con -executeMethod DarkFantasyGD.EditorTools.CameraFollowChecks.RunCameraFollowChecks (-quit).
    /// </summary>
    public static class CameraFollowChecks
    {
        private static int _failures;

        [MenuItem("DarkFantasyGD/Checks/Camera Follow")]
        public static void RunCameraFollowChecks()
        {
            _failures = 0;

            CheckData();
            CheckSourceRules();
            foreach (string path in DevSetup.CameraFollowScenePaths)
            {
                CheckScene(path);
            }

            Debug.Log($"[CameraFollowChecks] Fallos: {_failures}");
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(_failures > 0 ? 1 : 0);
            }
        }

        private static void CheckData()
        {
            CameraFollowData data = AssetDatabase.LoadAssetAtPath<CameraFollowData>(DevSetup.CameraFollowAssetPath);
            Check("CameraFollowData existe en Assets/Data/Camera", data != null);
            if (data == null)
            {
                return;
            }

            Check("CameraFollowData con valores válidos",
                data.FollowSpeed > 0f && data.SmoothTime >= 0f && data.CompanionWeight >= 0f && data.CompanionWeight <= 1f
                && data.MaxCompanionInfluence >= 0f && data.BoundsSoftness >= 0f);
        }

        private static void CheckSourceRules()
        {
            string[] files = Directory.GetFiles("Assets/Scripts/CameraRig", "*.cs");
            bool noFind = true;
            bool noDebugLog = true;
            bool oneTypePerFile = true;
            foreach (string file in files)
            {
                string text = File.ReadAllText(file);
                noFind &= !Regex.IsMatch(text, @"FindObjectOfType|FindObjectsOfType|FindFirstObjectByType|GameObject\.Find|Camera\.main|FindWithTag|CompareTag");
                noDebugLog &= !text.Contains("Debug.Log(");
                int types = Regex.Matches(text, @"^\s*(public|internal)\s+(sealed\s+|static\s+|abstract\s+)?(class|enum|struct|interface)\s", RegexOptions.Multiline).Count;
                oneTypePerFile &= types == 1;
            }

            Check("CameraRig: sin Find/FindObjectOfType/Camera.main ni búsquedas por tag", noFind);
            Check("CameraRig: sin Debug.Log de depuración", noDebugLog);
            Check("CameraRig: un tipo público por archivo", oneTypePerFile);
        }

        private static void CheckScene(string path)
        {
            string label = Path.GetFileNameWithoutExtension(path);
            Check($"{label}.unity existe", File.Exists(path));
            if (!File.Exists(path))
            {
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            Camera camera = null;
            CameraFollow2D follow = null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (camera == null)
                {
                    camera = root.GetComponentInChildren<Camera>(true);
                }

                if (follow == null)
                {
                    follow = root.GetComponentInChildren<CameraFollow2D>(true);
                }
            }

            Check($"{label}: la cámara tiene CameraFollow2D", camera != null && follow != null && follow.gameObject == camera.gameObject);
            if (follow == null)
            {
                return;
            }

            SerializedObject so = new SerializedObject(follow);
            Check($"{label}: CameraFollow2D con data y primaryTarget asignados",
                so.FindProperty("data").objectReferenceValue != null && so.FindProperty("primaryTarget").objectReferenceValue != null);
            Check($"{label}: CameraFollow2D con límites (objeto de límites o rectángulo)",
                so.FindProperty("boundsRoot").objectReferenceValue != null
                || (so.FindProperty("useFallbackBounds").boolValue && so.FindProperty("fallbackBounds").rectValue.size.sqrMagnitude > 0f));
        }

        private static void Check(string name, bool passed)
        {
            if (!passed) _failures++;
            Debug.Log($"[CameraFollowChecks] {(passed ? "PASS" : "FAIL")} {name}");
        }
    }
}
