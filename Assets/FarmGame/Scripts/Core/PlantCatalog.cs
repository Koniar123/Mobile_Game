using System.Collections.Generic;
using UnityEngine;

namespace FarmGame.Core
{
    /// <summary>
    /// Opcjonalny katalog roślin edytowalny w Inspectorze.
    /// Assets > Create > FarmGame > Plant Catalog, zapisz w folderze "Resources" pod nazwą "PlantCatalog".
    /// Gdy go nie ma, gra używa DefaultPlants. Tu podpinasz też grafiki (icon / growthStages).
    /// </summary>
    [CreateAssetMenu(menuName = "FarmGame/Plant Catalog", fileName = "PlantCatalog")]
    public class PlantCatalog : ScriptableObject
    {
        public List<PlantDefinition> plants = new List<PlantDefinition>();

        [ContextMenu("Wypełnij domyślnymi roślinami")]
        void FillDefaults() => plants = DefaultPlants.Create();
    }
}
