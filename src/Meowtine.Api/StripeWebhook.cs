using Meowtine.Core;
using Stripe;
using Stripe.Checkout;

namespace Meowtine.Api;

// Stripe calls this address when something happens to a payment: it was paid
// (maybe the person closed the page before coming back), refunded or disputed.
public static class StripeWebhook
{
    public static void MapStripeWebhook(this WebApplication app)
    {
        var secret = app.Configuration["Stripe:WebhookSecret"];
        if (string.IsNullOrWhiteSpace(secret)) return;
        if (app.Services.GetService<IPayments>() is not StripePayments payments) return;

        app.MapPost("/api/stripe/webhook", async (HttpRequest request, OrderRepository orders) =>
        {
            var signature = request.Headers["Stripe-Signature"].ToString();
            if (signature == "") return Results.BadRequest();

            using var reader = new StreamReader(request.Body);
            var text = await reader.ReadToEndAsync();

            Event message;
            try
            {
                // Anyone can call this address. The signature proves that it was Stripe.
                message = EventUtility.ConstructEvent(text, signature, secret,
                    throwOnApiVersionMismatch: false); // we only read fields that every version has
            }
            catch (StripeException)
            {
                return Results.BadRequest();
            }

            if (message.Livemode) return Results.Ok(); // real money, which isn't ready yet

            switch (message.Data.Object)
            {
                case Session session when IsPayment(message) && StripePayments.StateOf(session) == PaymentState.Paid
                    && Guid.TryParse(session.ClientReferenceId, out var orderId):
                    await orders.MarkPaidAsync(orderId);
                    break;

                // The message only says which payment changed. If asking Stripe about it
                // fails, this address answers with an error and Stripe tries again later.
                case Refund { PaymentIntentId: { } payment }:
                    await MatchAsync(payment);
                    break;
                case Dispute { PaymentIntentId: { } payment }:
                    await MatchAsync(payment);
                    break;
            }

            return Results.Ok(); // otherwise Stripe keeps sending it again

            async Task MatchAsync(string payment)
            {
                if (await payments.FindOrderAsync(payment) is { } order)
                    await orders.MatchMoneyBackAsync(order, () => payments.MoneyBackAsync(payment));
            }
        });
    }

    private static bool IsPayment(Event message) => message.Type
        is EventTypes.CheckoutSessionCompleted or EventTypes.CheckoutSessionAsyncPaymentSucceeded;
}
