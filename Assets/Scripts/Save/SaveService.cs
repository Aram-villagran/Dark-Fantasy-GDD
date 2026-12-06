using System;
using System.IO;
using DarkFantasyGD.Core;
using UnityEngine;

namespace DarkFantasyGD.Save
{
    /// <summary>
    /// Lectura y escritura del guardado en JSON. Nunca lanza excepciones al juego: ante cualquier fallo devuelve false o
    /// un resultado de error. Vive en el mismo ensamblado que Core (no hay asmdef), así que RunSession puede usarlo y
    /// SaveService puede validar los enums de Core sin dependencia circular de ensamblados.
    /// </summary>
    public static class SaveService
    {
        /// <summary>Clave de SessionState que ponen los checks de Play Mode mientras corren (ver PlayModeStartScene).</summary>
        public const string EditorSuspendedKey = "DarkFantasyGD.PlayModeStartScene.Suspended";

        private const string TempSuffix = ".tmp";

        // Estado estático de PRUEBAS únicamente (no es estado de juego): permite a los checks redirigir el guardado a una
        // ruta temporal y forzar la supresión sin tocar nunca el guardado real del usuario.
        private static bool s_hasOverride;
        private static string s_overridePath;
        private static bool s_overrideSuppressed;

        /// <summary>Redirige el guardado a una ruta de archivo concreta y fija si está suprimido (solo pruebas).</summary>
        public static void SetTestOverride(string path, bool suppressed)
        {
            s_hasOverride = true;
            s_overridePath = path;
            s_overrideSuppressed = suppressed;
        }

        public static void ClearTestOverride()
        {
            s_hasOverride = false;
            s_overridePath = null;
            s_overrideSuppressed = false;
        }

        /// <summary>
        /// True si no se debe leer ni escribir: sin configuración o desactivada, override de pruebas, checks de Play Mode
        /// en curso o, en el editor, fuera de Play Mode.
        /// </summary>
        public static bool IsSuppressed(SaveConfig config)
        {
            if (config == null || !config.Enabled)
            {
                return true;
            }

            if (s_hasOverride)
            {
                return s_overrideSuppressed;
            }

#if UNITY_EDITOR
            if (UnityEditor.SessionState.GetBool(EditorSuspendedKey, false) || !Application.isPlaying)
            {
                return true;
            }
#endif
            return false;
        }

        /// <summary>Ruta completa del archivo de guardado (null si no hay configuración).</summary>
        public static string GetPath(SaveConfig config)
        {
            if (s_hasOverride && !string.IsNullOrEmpty(s_overridePath))
            {
                return s_overridePath;
            }

            if (config == null || string.IsNullOrEmpty(config.FileName))
            {
                return null;
            }

            return Path.Combine(Application.persistentDataPath, config.FileName);
        }

        /// <summary>Escribe el guardado de forma atómica (.tmp y luego reemplazo). Devuelve false si falla o está suprimido.</summary>
        public static bool Save(SaveConfig config, SaveData data)
        {
            if (data == null || IsSuppressed(config))
            {
                return false;
            }

            try
            {
                string path = GetPath(config);
                if (string.IsNullOrEmpty(path))
                {
                    return false;
                }

                string directory = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                data.version = config.Version;
                string temp = path + TempSuffix;
                File.WriteAllText(temp, JsonUtility.ToJson(data));
                if (File.Exists(path))
                {
                    File.Replace(temp, path, null);
                }
                else
                {
                    File.Move(temp, path);
                }

                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>
        /// Intenta cargar el guardado. Suppressed si está suprimido; NoSave si no hay archivo; Corrupt si es inválido
        /// (se renombra a copia de seguridad); Loaded con los datos validados. No lanza.
        /// </summary>
        public static SaveLoadOutcome TryLoad(SaveConfig config, out SaveData data)
        {
            data = null;
            if (IsSuppressed(config))
            {
                return SaveLoadOutcome.Suppressed;
            }

            string path;
            try
            {
                path = GetPath(config);
                if (string.IsNullOrEmpty(path) || !File.Exists(path))
                {
                    return SaveLoadOutcome.NoSave;
                }
            }
            catch (Exception)
            {
                return SaveLoadOutcome.NoSave;
            }

            SaveData parsed = null;
            try
            {
                string text = File.ReadAllText(path).Trim();
                if (text.Length > 1 && text[0] == '{' && text[text.Length - 1] == '}')
                {
                    parsed = JsonUtility.FromJson<SaveData>(text);
                }
            }
            catch (Exception)
            {
                parsed = null;
            }

            if (parsed != null && IsValid(parsed, config))
            {
                data = parsed;
                return SaveLoadOutcome.Loaded;
            }

            QuarantineCorrupt(path, config);
            return SaveLoadOutcome.Corrupt;
        }

        /// <summary>Borra el guardado y su copia de seguridad (herramientas de editor). Devuelve true si no queda archivo.</summary>
        public static bool Delete(SaveConfig config)
        {
            try
            {
                string path = GetPath(config);
                if (string.IsNullOrEmpty(path))
                {
                    return false;
                }

                if (File.Exists(path)) File.Delete(path);
                if (File.Exists(path + TempSuffix)) File.Delete(path + TempSuffix);
                return !File.Exists(path);
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>Ruta de la copia de seguridad de un guardado inválido.</summary>
        public static string GetBackupPath(SaveConfig config)
        {
            string path = GetPath(config);
            return path == null || config == null ? null : path + config.BackupSuffix;
        }

        private static void QuarantineCorrupt(string path, SaveConfig config)
        {
            try
            {
                string backup = path + config.BackupSuffix;
                if (File.Exists(backup))
                {
                    File.Delete(backup);
                }

                File.Move(path, backup);
            }
            catch (Exception)
            {
                // Si no se puede renombrar se intenta borrar para no volver a leer el mismo archivo inválido.
                try
                {
                    File.Delete(path);
                }
                catch (Exception)
                {
                    // Sin más remedio: se seguirá tratando como inválido en el próximo arranque.
                }
            }
        }

        private static bool IsValid(SaveData data, SaveConfig config)
        {
            if (data.version != config.Version)
            {
                return false;
            }

            if (!Enum.IsDefined(typeof(Act1Step), data.act1Step)
                || !Enum.IsDefined(typeof(Act2Step), data.act2Step)
                || !Enum.IsDefined(typeof(Act3Step), data.act3Step)
                || !Enum.IsDefined(typeof(KipTruthChoice), data.kipTruthChoice)
                || !Enum.IsDefined(typeof(KipFinalReaction), data.kipReaction)
                || !Enum.IsDefined(typeof(Act3MalenOutcome), data.malenOutcome)
                || !Enum.IsDefined(typeof(Act1WeightyOutcome), data.firstWeightyOutcome))
            {
                return false;
            }

            if (data.finalMoralLevel < 0 || data.finalMoralLevel > 5
                || data.raidsBegun < 0 || data.weightyExecuted < 0 || data.weightySpared < 0)
            {
                return false;
            }

            return StacksValid(data.raidScrap) && StacksValid(data.campStash);
        }

        private static bool StacksValid(System.Collections.Generic.List<Inventory.ScrapStack> stacks)
        {
            if (stacks == null)
            {
                return false;
            }

            for (int i = 0; i < stacks.Count; i++)
            {
                if (stacks[i] == null || string.IsNullOrEmpty(stacks[i].TypeId) || stacks[i].Count < 0)
                {
                    return false;
                }
            }

            return true;
        }
    }
}
