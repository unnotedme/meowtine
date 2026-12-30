using System.Security.Claims;
using Meowtine.Core;
using Stripe;

namespace Meowtine.Api;

public record OrderRequest(string PackId);

// Buying fish. The server decides the price and when an order is paid.
public static class MarketEndpoints
{
    public static void MapMarket(this WebApplication app)
    {
        var payments = app.Services.GetService<IPayments>();
        var market = app.MapGroup("/api/market");

        // Without anyone to take payments, the market is closed.
        market.MapGet("", () => new MarketInfo(payments?.Mode ?? MarketMode.Closed));
        if (payments is null) return;

        var orders = market.MapGroup("/orders").RequireAuthorization();

        orders.MapPost("", async (OrderRequest request, ClaimsPrincipal who, OrderRepository repository,
            ILogger<StripePayments> log) =>
        {
            var order = await repository.StartAsync(SaveEndpoints.IdOf(who), request.PackId);
            if (order is null) return Results.BadRequest();

            try
            {
                var page = await payments.StartAsync(order);
                await repository.SetReferenceAsync(order.Id, page.Reference);
                return Results.Ok(new Checkout(page.Address));
            }
            catch (Exception e) when (IsPaymentTrouble(e))
            {
                log.LogWarning("Could not start a payment: {Reason}", e.Message);
                return Results.StatusCode(StatusCodes.Status502BadGateway);
            }
        });

        // The market asks this when someone comes back from paying.
        orders.MapGet("/{id:guid}", async (Guid id, ClaimsPrincipal who, OrderRepository repository,
            ILogger<StripePayments> log) =>
        {
            var order = await repository.FindAsync(SaveEndpoints.IdOf(who), id);
            if (order is null) return Results.NotFound();
            if (order.PaidAt is not null)
                return Results.Ok(new OrderInfo(order.PackId,
                    order.FishTakenBack == order.Fish ? PaymentState.Returned : PaymentState.Paid));

            try
            {
                // Never believe the address bar. Ask the payment company.
                var state = await payments.CheckAsync(order);
                if (state == PaymentState.Paid) await repository.MarkPaidAsync(id);
                return Results.Ok(new OrderInfo(order.PackId, state));
            }
            catch (Exception e) when (IsPaymentTrouble(e))
            {
                log.LogWarning("Could not check a payment: {Reason}", e.Message);
                return Results.StatusCode(StatusCodes.Status502BadGateway);
            }
        });

        // The pretend "Pay" button. It must never exist next to a real payment company.
        if (payments is not PretendPayments) return;

        orders.MapPost("/{id:guid}/test-pay", async (Guid id, ClaimsPrincipal who, OrderRepository repository) =>
        {
            if (await repository.FindAsync(SaveEndpoints.IdOf(who), id) is null) return Results.NotFound();
            await repository.MarkPaidAsync(id);
            return Results.Ok();
        });
    }

    private static bool IsPaymentTrouble(Exception e) =>
        e is StripeException or HttpRequestException or TaskCanceledException;
}
