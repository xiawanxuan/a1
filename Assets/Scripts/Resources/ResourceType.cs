namespace MarsBase.Resources
{
    public enum ResourceType
    {
        IronOre,
        CopperOre,
        Silica,
        Ice,
        RareEarth,
        IronIngot,
        CopperIngot,
        Glass,
        Water,
        Oxygen,
        Food,
        Energy,
        BuildingMaterials,
        Electronics,
        Credits
    }

    public enum ResourceCategory
    {
        Raw,
        Processed,
        Vital,
        Energy
    }

    public static class ResourceExtensions
    {
        public static string GetDisplayName(this ResourceType type)
        {
            return type switch
            {
                ResourceType.IronOre => "铁矿石",
                ResourceType.CopperOre => "铜矿石",
                ResourceType.Silica => "硅石",
                ResourceType.Ice => "冰",
                ResourceType.RareEarth => "稀土",
                ResourceType.IronIngot => "铁锭",
                ResourceType.CopperIngot => "铜锭",
                ResourceType.Glass => "玻璃",
                ResourceType.Water => "水",
                ResourceType.Oxygen => "氧气",
                ResourceType.Food => "食物",
                ResourceType.Energy => "能源",
                ResourceType.BuildingMaterials => "建材",
                ResourceType.Electronics => "电子元件",
                ResourceType.Credits => "信用点",
                _ => type.ToString()
            };
        }

        public static string GetIconName(this ResourceType type)
        {
            return type.ToString();
        }

        public static ResourceCategory GetCategory(this ResourceType type)
        {
            return type switch
            {
                ResourceType.IronOre => ResourceCategory.Raw,
                ResourceType.CopperOre => ResourceCategory.Raw,
                ResourceType.Silica => ResourceCategory.Raw,
                ResourceType.Ice => ResourceCategory.Raw,
                ResourceType.RareEarth => ResourceCategory.Raw,
                ResourceType.IronIngot => ResourceCategory.Processed,
                ResourceType.CopperIngot => ResourceCategory.Processed,
                ResourceType.Glass => ResourceCategory.Processed,
                ResourceType.BuildingMaterials => ResourceCategory.Processed,
                ResourceType.Electronics => ResourceCategory.Processed,
                ResourceType.Water => ResourceCategory.Vital,
                ResourceType.Oxygen => ResourceCategory.Vital,
                ResourceType.Food => ResourceCategory.Vital,
                ResourceType.Energy => ResourceCategory.Energy,
                ResourceType.Credits => ResourceCategory.Energy,
                _ => ResourceCategory.Raw
            };
        }
    }
}
