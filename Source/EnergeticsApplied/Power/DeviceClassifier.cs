using RimWorld;
using Verse;

namespace EnergeticsApplied
{
    /// <summary>Conservative grouping by vanilla classes and comps. Unknown buildings fall into Other.</summary>
    public static class DeviceClassifier
    {
        public static DeviceCategory Classify(Building building)
        {
            ThingDef def = building.def;
            if (building is Building_Turret || (def.building != null && def.building.IsTurret)) return DeviceCategory.Security;
            if (building is Building_ResearchBench) return DeviceCategory.Research;
            if (building is Building_NutrientPasteDispenser) return DeviceCategory.Food;
            if (building is Building_Bed) return DeviceCategory.Medical;
            if (building is Building_WorkTable)
                return IsFoodTable(def) ? DeviceCategory.Food : DeviceCategory.Production;
            if (building.GetComp<CompTempControl>() != null || building is Building_TempControl) return DeviceCategory.Climate;
            if (def.building != null && def.building.joyKind != null) return DeviceCategory.Recreation;
            if (def.IsWorkTable) return DeviceCategory.Production;
            if (building.GetComp<CompGlower>() != null) return DeviceCategory.Lighting;
            if (def.designationCategory != null)
            {
                string cat = def.designationCategory.defName;
                if (cat == "Security") return DeviceCategory.Security;
                if (cat == "Production") return DeviceCategory.Production;
                if (cat == "Temperature") return DeviceCategory.Climate;
                if (cat == "Joy") return DeviceCategory.Recreation;
                if (cat == "Misc" || cat == "Power" || cat == "Furniture") return DeviceCategory.Utility;
            }
            return DeviceCategory.Other;
        }

        /// <summary>Stoves and other cooking benches are grouped with food, everything else with production.</summary>
        private static bool IsFoodTable(ThingDef def)
        {
            var recipes = def.AllRecipes;
            if (recipes == null || recipes.Count == 0) return false;
            int food = 0;
            for (int i = 0; i < recipes.Count; i++)
            {
                ThingDef product = recipes[i].ProducedThingDef;
                if (product != null && product.IsIngestible) food++;
            }
            return food * 2 > recipes.Count;
        }

        public static string LabelKey(DeviceCategory category) => "EA_Category_" + category;
    }
}
