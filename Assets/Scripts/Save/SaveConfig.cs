using UnityEngine;

namespace DarkFantasyGD.Save
{
    /// <summary>Configuración del guardado en disco.</summary>
    [CreateAssetMenu(fileName = "SaveConfig", menuName = "DarkFantasyGD/Save/Save Config")]
    public sealed class SaveConfig : ScriptableObject
    {
        [Tooltip("Nombre del archivo dentro de Application.persistentDataPath.")]
        [SerializeField] private string fileName = "darkfantasy_save.json";
        [Tooltip("Versión actual del formato. Un guardado con otra versión se trata como inválido.")]
        [SerializeField, Min(1)] private int version = 1;
        [Tooltip("Sufijo con el que se renombra un guardado inválido (se conserva una copia).")]
        [SerializeField] private string backupSuffix = ".corrupt";
        [Tooltip("Si está desactivado no se lee ni se escribe nada.")]
        [SerializeField] private bool enabled = true;

        public string FileName => fileName;
        public int Version => version;
        public string BackupSuffix => backupSuffix;
        public bool Enabled => enabled;
    }
}
