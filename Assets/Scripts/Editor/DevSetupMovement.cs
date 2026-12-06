using DarkFantasyGD.Player;
using UnityEditor;
using UnityEngine;

namespace DarkFantasyGD.EditorTools
{
    public static partial class DevSetup
    {
        public const string TessaMovementAssetPath = PlayerDataFolder + "/TessaMovement.asset";

        /// <summary>
        /// Datos de movimiento propios de Tessa (Acto III): copia de los de March pero SIN bonus de velocidad,
        /// para que el +12% de March no altere el Acto III. Idempotente: si existe solo fuerza speedBonus a 0.
        /// </summary>
        private static PlayerMovementData EnsureTessaMovementData(ref int changes)
        {
            PlayerMovementData tessa = AssetDatabase.LoadAssetAtPath<PlayerMovementData>(TessaMovementAssetPath);
            if (tessa == null)
            {
                PlayerMovementData march = EnsureDefaultMovementData();
                EnsureFolder(PlayerDataFolder);
                tessa = ScriptableObject.CreateInstance<PlayerMovementData>();
                EditorUtility.CopySerialized(march, tessa);
                AssetDatabase.CreateAsset(tessa, TessaMovementAssetPath);
                changes++;
            }

            SerializedObject so = new SerializedObject(tessa);
            SerializedProperty bonus = so.FindProperty("speedBonus");
            if (!Mathf.Approximately(bonus.floatValue, 0f))
            {
                bonus.floatValue = 0f;
                so.ApplyModifiedPropertiesWithoutUndo();
                changes++;
            }

            AssetDatabase.SaveAssets();
            return tessa;
        }
    }
}
