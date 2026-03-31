using System.ComponentModel;
using System.Reflection;

namespace TaskManager.Domain.Helpers;

public static class EnumHelper
{
    public static List<EnumItem> GetValuesWithDescription<TEnum>() where TEnum : Enum
    {
        var result = new List<EnumItem>();

        foreach (TEnum value in Enum.GetValues(typeof(TEnum)))
        {
            var field = typeof(TEnum).GetField(value.ToString())!;
            var description = field.GetCustomAttribute<DescriptionAttribute>()?.Description ?? value.ToString();

            result.Add(new EnumItem
            {
                Value = Convert.ToInt32(value),
                Key = value.ToString(),
                Description = description,
            });
        }

        return result;
    }
}

public class EnumItem
{
    public int Value { get; set; }
    public string Key { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
}
