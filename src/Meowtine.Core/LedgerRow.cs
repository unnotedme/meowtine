namespace Meowtine.Core;

// Fish earned (a plus number) or spent (a minus number).
// A record is a small class for data that never changes after it is made.
public record LedgerRow(string Reason, string Ref, int Amount, DateTimeOffset CreatedAt);
