using Aetherworks.Trades;

internal static class TradeAcceptanceTests
{
    public static int Run()
    {
        var checks = 0;
        void Check(bool value, string name) { if (!value) throw new Exception(name); checks++; }
        var flow = new TradeAcceptance();
        foreach (var remote in new[] { TradePhase.Inactive, TradePhase.Selecting, TradePhase.Waiting, TradePhase.Confirmed })
            Check(flow.Next(TradePhase.Selecting, remote, false, false) == TradeAcceptanceAction.None, "Wait for partner's Trade click");
        Check(flow.Next(TradePhase.Selecting, TradePhase.Locked, true, false) == TradeAcceptanceAction.None, "Do not click beneath an unrelated dialog");
        Check(flow.Next(TradePhase.Selecting, TradePhase.Locked, false, false) == TradeAcceptanceAction.Lock, "Mirror partner lock");
        Check(flow.Next(TradePhase.Selecting, TradePhase.Locked, false, false) == TradeAcceptanceAction.None, "Do not retry a rejected lock");
        Check(flow.Next(TradePhase.Waiting, TradePhase.Locked, true, false) == TradeAcceptanceAction.None, "Unrelated confirmation remains manual");
        Check(flow.Next(TradePhase.Waiting, TradePhase.Selecting, true, true) == TradeAcceptanceAction.None, "Partner unlocking prevents confirmation");
        Check(flow.Next(TradePhase.Waiting, TradePhase.Locked, true, true) == TradeAcceptanceAction.None, "Old authorization cannot confirm a changed offer");
        Check(flow.Next(TradePhase.Selecting, TradePhase.Locked, false, false) == TradeAcceptanceAction.Lock, "Fresh offer requires another local lock");
        Check(flow.Next(TradePhase.Waiting, TradePhase.Locked, true, true) == TradeAcceptanceAction.Confirm, "Confirm only our trade after both commit");
        Check(flow.Next(TradePhase.Waiting, TradePhase.Locked, true, true) == TradeAcceptanceAction.None, "Confirm at most once");
        flow.Reset();
        Check(flow.Next(TradePhase.Waiting, TradePhase.Locked, true, true) == TradeAcceptanceAction.None, "No pending authorization survives reset or disable");
        Check(flow.Next(TradePhase.Selecting, TradePhase.Locked, false, false) == TradeAcceptanceAction.Lock, "Next trade can lock");
        flow.Next(TradePhase.Selecting, TradePhase.Selecting, false, false);
        Check(flow.Next(TradePhase.Selecting, TradePhase.Locked, false, false) == TradeAcceptanceAction.Lock, "Both players editing rearms changed offer");
        flow.Next(TradePhase.Inactive, TradePhase.Inactive, false, false);
        Check(flow.Next(TradePhase.Selecting, TradePhase.Locked, false, false) == TradeAcceptanceAction.Lock, "Completed trade rearms bulk receiving");
        return checks;
    }
}
