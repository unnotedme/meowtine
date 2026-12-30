namespace Meowtine.Core;

// What the server and the app tell each other about buying fish.

public enum MarketMode { Closed, Pretend, StripeTest }

// Waiting means the person did their part, but the bank needs more time.
// Returned means all the money went back, and so did the fish.
public enum PaymentState { NotPaid, Waiting, Paid, Returned }

public record MarketInfo(MarketMode Mode);
public record Checkout(string Address);
public record OrderInfo(string PackId, PaymentState State);
