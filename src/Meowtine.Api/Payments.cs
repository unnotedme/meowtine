using Meowtine.Core;

namespace Meowtine.Api;

// Where to send the person to pay, and what the payment company calls this payment.
public record PaymentPage(string Address, string? Reference = null);

// A promise: "I can take a payment for this order, and tell you if it was paid".
// StripePayments and PretendPayments each keep that promise in their own way.
public interface IPayments
{
    MarketMode Mode { get; }

    Task<PaymentPage> StartAsync(OrderRow order);
    Task<PaymentState> CheckAsync(OrderRow order);
}

// For trying things out without a Stripe key. No money moves.
public class PretendPayments : IPayments
{
    public MarketMode Mode => MarketMode.Pretend;

    public Task<PaymentPage> StartAsync(OrderRow order) =>
        Task.FromResult(new PaymentPage($"/market/test-checkout?order={order.Id}"));

    // The pretend "Pay" button marks the order itself, so there is nobody to ask.
    public Task<PaymentState> CheckAsync(OrderRow order) => Task.FromResult(PaymentState.NotPaid);
}
