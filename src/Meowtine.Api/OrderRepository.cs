using Meowtine.Core;
using Microsoft.EntityFrameworkCore;

namespace Meowtine.Api;

public class OrderRepository(AppDb db)
{
    public async Task<OrderRow?> StartAsync(Guid userId, string packId)
    {
        var pack = Catalog.FishPacks.FirstOrDefault(p => p.Id == packId);
        if (pack is null || !await db.Players.AnyAsync(p => p.UserId == userId)) return null;

        var order = new OrderRow
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            PackId = pack.Id,
            Fish = pack.Fish,
            Cents = pack.Cents,
            CreatedAt = DateTimeOffset.UtcNow,
        };
        db.Add(order);
        await db.SaveChangesAsync();
        return order;
    }

    public Task<OrderRow?> FindAsync(Guid userId, Guid orderId) =>
        db.Orders.AsNoTracking().FirstOrDefaultAsync(o => o.Id == orderId && o.UserId == userId);

    public Task SetReferenceAsync(Guid orderId, string? reference) =>
        db.Orders.Where(o => o.Id == orderId)
            .ExecuteUpdateAsync(set => set.SetProperty(o => o.PaymentReference, reference));

    // Hands over the fish. Payment companies sometimes report the same payment twice,
    // so only the first call for an order does anything.
    public Task MarkPaidAsync(Guid orderId) => ChangeAsync(orderId, order =>
    {
        HandOver(order);
        return Task.CompletedTask;
    });

    // Makes the fish match the money. It asks for the totals instead of counting messages,
    // so it doesn't matter if a message comes twice, or in the wrong order.
    public Task MatchMoneyBackAsync(Guid orderId, Func<Task<MoneyBack>> ask) => ChangeAsync(orderId, async order =>
    {
        var takeBack = (await ask()).FishFor(order.Fish, order.Cents);
        if (takeBack == order.FishTakenBack) return;

        HandOver(order); // money can only go back if it was paid, even if we hadn't heard yet
        AddFish(order, MoneyBack.Reason, $"{order.Id}:{Guid.NewGuid():N}", order.FishTakenBack - takeBack);
        order.FishTakenBack = takeBack;
    });

    private void HandOver(OrderRow order)
    {
        if (order.PaidAt is not null) return;

        order.PaidAt = DateTimeOffset.UtcNow;
        AddFish(order, SaveRepository.PaidFish, order.Id.ToString(), order.Fish);
    }

    private void AddFish(OrderRow order, string reason, string reference, int amount) => db.Add(new FishRow
    {
        UserId = order.UserId,
        Reason = reason,
        Ref = reference,
        Amount = amount,
        CreatedAt = DateTimeOffset.UtcNow,
    });

    // "for update" locks the order, so two messages about it wait for each other.
    private async Task ChangeAsync(Guid orderId, Func<OrderRow, Task> change)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();

        var found = await db.Orders
            .FromSql($"select * from orders where id = {orderId} for update").ToListAsync();
        if (found.Count == 0) return; // the account was deleted

        await change(found[0]);
        await db.SaveChangesAsync();
        await transaction.CommitAsync(); // the order and the fish change together, or not at all
    }
}
