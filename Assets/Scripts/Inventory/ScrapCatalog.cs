using System.Collections.Generic;
using UnityEngine;

namespace DarkFantasyGD.Inventory
{
    /// <summary>Catálogo de tipos de chatarra, con el tipo por defecto y búsqueda por id.</summary>
    [CreateAssetMenu(fileName = "ScrapCatalog", menuName = "DarkFantasyGD/Inventory/Scrap Catalog")]
    public sealed class ScrapCatalog : ScriptableObject
    {
        /// <summary>Id de respaldo cuando no hay catálogo o no tiene tipo por defecto.</summary>
        public const string FallbackDefaultId = "scrap_iron";

        [SerializeField] private List<ScrapType> types = new List<ScrapType>();
        [Tooltip("Tipo que se usa cuando una recogida no indica ninguno.")]
        [SerializeField] private ScrapType defaultType;

        public IReadOnlyList<ScrapType> Types => types;
        public ScrapType DefaultType => defaultType;

        /// <summary>Id del tipo por defecto (o el de respaldo si falta).</summary>
        public string DefaultTypeId => defaultType != null ? defaultType.Id : FallbackDefaultId;

        /// <summary>Busca un tipo por id. Devuelve null si no existe.</summary>
        public ScrapType Find(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return null;
            }

            for (int i = 0; i < types.Count; i++)
            {
                if (types[i] != null && types[i].Id == id)
                {
                    return types[i];
                }
            }

            return null;
        }
    }
}
