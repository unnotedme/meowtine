namespace Meowtine.Core;

public class EquippedItem
{
    public string Slot { get; set; } = "";
    public string? ItemId { get; set; }     // missing means the slot is empty
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}
