using Meowtine.Core;
using Microsoft.AspNetCore.Identity;

namespace Meowtine.Api;

// Each class here is one table. Most of them reuse a class from Core
// and add whose it is.

public class AppUser : IdentityUser<Guid>;

public class PlayerRow
{
    public Guid UserId { get; set; }
    public string ActiveBreed { get; set; } = "orange";

    public double TextSize { get; set; } = 1;
    public bool PlainTitles { get; set; }
    public bool HighContrast { get; set; }
    public bool ReduceMotion { get; set; }

    public bool RemindersOn { get; set; } = true;
    public TimeOnly QuietFrom { get; set; } = new(23, 0);
    public TimeOnly QuietTo { get; set; } = new(7, 0);
    public DateTimeOffset UpdatedAt { get; set; }
}

public class HabitRow : Habit { public Guid UserId { get; set; } }
public class CatRow : CatName { public Guid UserId { get; set; } }
public class EquippedRow : EquippedItem { public Guid UserId { get; set; } }
public class HabitDayRow : HabitDay;

// Someone buying fish with money. PaidAt stays empty until the payment went through.
public class OrderRow
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string PackId { get; set; } = "";
    public int Fish { get; set; }
    public int Cents { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public string? PaymentReference { get; set; }  // what Stripe calls this payment
    public DateTimeOffset? PaidAt { get; set; }
    public int FishTakenBack { get; set; }         // after a refund or a dispute
}

public class FishRow
{
    public Guid UserId { get; set; }
    public string Reason { get; set; } = "";
    public string Ref { get; set; } = "";
    public int Amount { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
