namespace Meowtine.Core;

// How much of a payment went back to the buyer, by a refund or by a dispute.
// In a dispute, the buyer asks their bank to take the money back.
public record MoneyBack(long RefundedCents, bool Disputed)
{
    // The ledger rows that take fish back. If the buyer loses a dispute, a row returns them.
    public const string Reason = "refund";

    // Half the money back means half the fish back. Part of a fish stays with the player.
    public int FishFor(int fish, int cents) =>
        Disputed || RefundedCents >= cents ? fish : (int)(fish * Math.Max(0, RefundedCents) / cents);
}
