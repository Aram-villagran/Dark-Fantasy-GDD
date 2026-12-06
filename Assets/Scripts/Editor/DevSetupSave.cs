using System.Diagnostics;
using System.IO;
using DarkFantasyGD.Core;
using DarkFantasyGD.Inventory;
using DarkFantasyGD.Save;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace DarkFantasyGD.EditorTools
{
    public static partial class DevSetup
    {
        public const string InventoryDataFolder = "Assets/Data/Inventory";
        public const string SaveDataFolder = "Assets/Data/Save";
        public const string ScrapCatalogAssetPath = InventoryDataFolder + "/ScrapCatalog.asset";
        public const string ScrapIronAssetPath = InventoryDataFolder + "/ScrapIron.asset";
        public const string ScrapCopperAssetPath = InventoryDataFolder + "/ScrapCopper.asset";
        public const string ScrapGearAssetPath = InventoryDataFolder + "/ScrapGear.asset";
        public const string SaveConfigAssetPath = SaveDataFolder + "/SaveConfig.asset";

        /// <summary>
        /// Crea el catálogo de chatarra, sus tres tipos y la SaveConfig, y los asigna en RunSession.asset.
        /// Idempotente. Batchmode: -executeMethod DarkFantasyGD.EditorTools.DevSetup.SetupSaveAndInventory (con -quit).
        /// </summary>
        [MenuItem("DarkFantasyGD/Setup Save & Inventory")]
        public static void SetupSaveAndInventory()
        {
            int changes = 0;

            ScrapType iron = EnsureScrapType(ScrapIronAssetPath, "scrap_iron", "Hierro", new Color(0.62f, 0.62f, 0.66f), ref changes);
            ScrapType copper = EnsureScrapType(ScrapCopperAssetPath, "scrap_copper", "Cobre", new Color(0.78f, 0.45f, 0.27f), ref changes);
            ScrapType gear = EnsureScrapType(ScrapGearAssetPath, "scrap_gear", "Engranaje", new Color(0.8f, 0.7f, 0.35f), ref changes);

            ScrapCatalog catalog = EnsureDataAsset<ScrapCatalog>(ScrapCatalogAssetPath, ref changes);
            SerializedObject catalogObject = new SerializedObject(catalog);
            SerializedProperty types = catalogObject.FindProperty("types");
            ScrapType[] wanted = { iron, copper, gear };
            bool listOk = types.arraySize == wanted.Length;
            for (int i = 0; listOk && i < wanted.Length; i++)
            {
                listOk = types.GetArrayElementAtIndex(i).objectReferenceValue == wanted[i];
            }

            if (!listOk)
            {
                types.arraySize = wanted.Length;
                for (int i = 0; i < wanted.Length; i++)
                {
                    types.GetArrayElementAtIndex(i).objectReferenceValue = wanted[i];
                }

                catalogObject.ApplyModifiedPropertiesWithoutUndo();
                changes++;
            }

            AssignReference(catalog, "defaultType", iron, ref changes);

            SaveConfig saveConfig = EnsureDataAsset<SaveConfig>(SaveConfigAssetPath, ref changes);
            RunSession session = EnsureDataAsset<RunSession>(RunSessionAssetPath, ref changes);
            AssignReference(session, "catalog", catalog, ref changes);
            AssignReference(session, "saveConfig", saveConfig, ref changes);

            EditorUtility.SetDirty(catalog);
            EditorUtility.SetDirty(session);
            AssetDatabase.SaveAssets();
            Debug.Log($"[DevSetup] Setup Save & Inventory: {changes} cambio(s) aplicados.");
        }

        private static ScrapType EnsureScrapType(string path, string id, string displayName, Color color, ref int changes)
        {
            ScrapType type = EnsureDataAsset<ScrapType>(path, ref changes);
            SerializedObject so = new SerializedObject(type);
            SerializedProperty idProperty = so.FindProperty("id");
            SerializedProperty nameProperty = so.FindProperty("displayName");
            SerializedProperty colorProperty = so.FindProperty("color");
            if (idProperty.stringValue != id || nameProperty.stringValue != displayName || colorProperty.colorValue != color)
            {
                idProperty.stringValue = id;
                nameProperty.stringValue = displayName;
                colorProperty.colorValue = color;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(type);
                changes++;
            }

            return type;
        }

        [MenuItem("DarkFantasyGD/Save/Borrar guardado")]
        public static void DeleteSave()
        {
            SaveConfig config = AssetDatabase.LoadAssetAtPath<SaveConfig>(SaveConfigAssetPath);
            if (config == null)
            {
                Debug.LogError("[DevSetup] Falta SaveConfig: ejecuta 'Setup Save & Inventory'.");
                return;
            }

            string path = SaveService.GetPath(config);
            bool ok = SaveService.Delete(config);
            string backup = SaveService.GetBackupPath(config);
            if (backup != null && File.Exists(backup))
            {
                File.Delete(backup);
            }

            Debug.Log(ok ? $"[DevSetup] Guardado borrado ({path})." : $"[DevSetup] No se pudo borrar el guardado ({path}).");
        }

        [MenuItem("DarkFantasyGD/Save/Abrir carpeta del guardado")]
        public static void OpenSaveFolder()
        {
            string folder = Application.persistentDataPath;
            if (!Directory.Exists(folder))
            {
                Directory.CreateDirectory(folder);
            }

            Process.Start(new ProcessStartInfo { FileName = folder, UseShellExecute = true });
        }
    }
}
