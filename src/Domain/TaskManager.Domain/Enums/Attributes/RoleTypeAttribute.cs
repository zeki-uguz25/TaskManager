namespace TaskManager.Domain.Enums.Attributes;

[AttributeUsage(AttributeTargets.Field)]
public class RoleTypeAttribute : Attribute
{
    public RoleType RoleType { get; set; }
}
