namespace Aetherworks.Trades;

public enum TradePhase { Inactive, Selecting, Locked, Waiting, Confirmed }
public enum TradeAcceptanceAction { None, Lock, Confirm }

/// <summary>One submission per phase; a new offer must be selected before rearming.</summary>
public sealed class TradeAcceptance
{
    private bool lockSent;
    private bool confirmSent;

    public void Reset() { lockSent = false; confirmSent = false; }

    public TradeAcceptanceAction Next(TradePhase local, TradePhase remote, bool anyDialogOpen,
        bool tradeConfirmationOpen)
    {
        if (local == TradePhase.Inactive || remote == TradePhase.Inactive)
        { Reset(); return TradeAcceptanceAction.None; }
        if (remote == TradePhase.Selecting) Reset();
        if (!lockSent && local == TradePhase.Selecting && remote == TradePhase.Locked && !anyDialogOpen)
        {
            lockSent = true;
            return TradeAcceptanceAction.Lock;
        }
        if (lockSent && !confirmSent && tradeConfirmationOpen && Committed(local) && Committed(remote))
        {
            confirmSent = true;
            return TradeAcceptanceAction.Confirm;
        }
        return TradeAcceptanceAction.None;
    }

    private static bool Committed(TradePhase phase) => phase is TradePhase.Locked or TradePhase.Waiting or TradePhase.Confirmed;
}
