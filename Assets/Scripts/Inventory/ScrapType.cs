using UnityEngine;

namespace DarkFantasyGD.Inventory
{
    /// <summary>Tipo de chatarra (dato de diseño). El id es estable: es lo que se guarda en disco.</summary>
    [CreateAssetMenu(fileName = "ScrapType", menuName = "DarkFantasyGD/Inventory/Scrap Type")]
    public sealed class ScrapType : ScriptableObject
    {
        [Tooltip("Identificador estable (no cambiar una vez publicado: se guarda en el archivo de guardado).")]
        [SerializeField] private string id = "scrap_iron";
        [SerializeField] private string displayName = "Hierro";
        [Tooltip("Color para el HUD.")]
        [SerializeField] private Color color = Color.white;

        public string Id => id;
        public string DisplayName => displayName;
        public Color Color => color;
    }
}
