using Meowtine.Core;
using Stripe;
using Stripe.Checkout;

namespace Meowtine.Api;

// Takes payments on Stripe's own page, so card numbers never reach Meowtine.
public class StripePayments(StripeClient stripe, string publicUrl) : IPayments
{
    private readonly SessionService sessions = new(stripe);
    private readonly RefundService refunds = new(stripe);
    private readonly DisputeService disputes = new(stripe);

    public MarketMode Mode => MarketMode.StripeTest;

    public async Task<PaymentPage> StartAsync(OrderRow order)
    {
        var back = $"{publicUrl}/market?order={order.Id}";

        var session = await sessions.CreateAsync(new SessionCreateOptions
        {
            Mode = "payment", // pay once, no subscription
            ClientReferenceId = order.Id.ToString(),
            SuccessUrl = back,
            CancelUrl = back,
            AllowedPaymentMethodTypes = ["card"], // Apple Pay and Google Pay count as cards. No "pay later".
            AdaptivePricing = new SessionAdaptivePricingOptions { Enabled = false }, // charge the price we showed
            LineItems =
            [
                new SessionLineItemOptions
                {
                    Quantity = 1,
                    PriceData = new SessionLineItemPriceDataOptions
                    {
                        Currency = "usd",
                        UnitAmount = order.Cents,
                        ProductData = new SessionLineItemPriceDataProductDataOptions
                        {
                            Name = $"{order.Fish} fish for Meowtine",
                        },
                    },
                },
            ],
        }, new RequestOptions { IdempotencyKey = $"order-{order.Id}" }); // sending it twice makes one payment

        return new PaymentPage(session.Url, session.Id);
    }

    public async Task<PaymentState> CheckAsync(OrderRow order) =>
        order.PaymentReference is null
            ? PaymentState.NotPaid
            : StateOf(await sessions.GetAsync(order.PaymentReference));

    // Some ways to pay, such as bank transfers, take days. Those are finished but not paid yet.
    public static PaymentState StateOf(Session session) =>
        session.PaymentStatus == "paid" ? PaymentState.Paid
        : session.Status == "complete" ? PaymentState.Waiting
        : PaymentState.NotPaid;

    // Refunds and disputes only name Stripe's payment. This finds our order for it.
    public async Task<Guid?> FindOrderAsync(string payment)
    {
        var found = await sessions.ListAsync(new SessionListOptions { PaymentIntent = payment, Limit = 1 });
        return Guid.TryParse(found.FirstOrDefault()?.ClientReferenceId, out var id) ? id : null;
    }

    public async Task<MoneyBack> MoneyBackAsync(string payment)
    {
        var given = await refunds.ListAsync(new RefundListOptions { PaymentIntent = payment, Limit = 100 });
        var argued = await disputes.ListAsync(new DisputeListOptions { PaymentIntent = payment, Limit = 100 });

        return new MoneyBack(
            given.Where(r => r.Status is not ("failed" or "canceled")).Sum(r => r.Amount),
            // The bank holds the money while it decides. The "warning" ones are only questions.
            argued.Any(d => d.Status is "needs_response" or "under_review" or "lost"));
    }
}
