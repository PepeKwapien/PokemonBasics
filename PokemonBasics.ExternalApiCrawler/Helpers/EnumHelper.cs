namespace PokemonBasics.ExternalApiCrawler.Helpers
{
    public class EnumHelper
    {
        public static T? FindEnumValue<T>(string key) where T : struct, Enum
        {
            var enumType = typeof(T);

            var enumNames = Enum.GetNames(enumType);
            foreach (var enumName in enumNames)
            {
                if (string.Equals(enumName, key, StringComparison.OrdinalIgnoreCase))
                {
                    return (T)Enum.Parse(enumType, enumName);
                }
            }

            return null;
        }
    }
}
