using Aetherworks.Trades;
using Aetherworks.Tweaks;
using Dalamud.Game.Addon.Lifecycle;
using Dalamud.Game.Addon.Lifecycle.AddonArgTypes;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Component.GUI;

namespace Aetherworks.Features;

public sealed unsafe class AutoAcceptTrades(IFramework framework, IGameGui gui, IPlayerState player, IAddonLifecycle lifecycle,
    IPluginLog log, IChatGui chat) : ITweak
{
    public const string FeatureId = "auto-accept-trades";
    public string Id => FeatureId;
    public string Name => "Auto-accept trades";
    public string Category => "Items and storage";
    public string Description => "Accept trades with any player after they click Trade, including the final confirmation. Applies to the items and gil currently offered on both sides.";

    private readonly TradeAcceptance acceptance = new();
    private bool enabled;
    private bool faulted;
    private nint tradeAddress;
    private ushort tradeId;
    private ulong character;
    private string partner = "";
    public bool Faulted => faulted;
    public string Status => faulted ? "Paused after an error. Disable and re-enable to retry." : "Waiting for the other player to click Trade.";

    public void Enable()
    {
        if (enabled) return;
        Reset();
        faulted = false;
        lifecycle.RegisterListener(AddonEvent.PostSetup, "Trade", OnTradeLifecycle);
        lifecycle.RegisterListener(AddonEvent.PreFinalize, "Trade", OnTradeLifecycle);
        enabled = true;
        framework.Update += Update;
    }

    public void Disable()
    {
        enabled = false;
        framework.Update -= Update;
        lifecycle.UnregisterListener(OnTradeLifecycle);
        Reset();
    }

    private void OnTradeLifecycle(AddonEvent _, AddonArgs args) => Reset();

    private void Reset()
    {
        acceptance.Reset();
        tradeAddress = 0;
        tradeId = 0;
        character = 0;
        partner = "";
    }

    private void Update(IFramework _)
    {
        if (!enabled || faulted) return;
        try
        {
            var inventory = InventoryManager.Instance();
            var trade = gui.GetAddonByName("Trade");
            if (player.ContentId == 0 || inventory == null || trade.IsNull || !trade.IsVisible)
            { Reset(); return; }
            var unit = (AtkUnitBase*)trade.Address;
            // Charon's TradeInterop identifies the partner with text node 17.
            var nameNode = unit->GetTextNodeById(17);
            var name = nameNode == null ? "" : nameNode->NodeText.ToString().Trim();
            if (name.Length == 0) { Reset(); return; }
            if (tradeAddress != trade.Address || tradeId != unit->Id || character != player.ContentId || partner != name)
            {
                Reset();
                tradeAddress = trade.Address;
                tradeId = unit->Id;
                character = player.ContentId;
                partner = name;
            }
            var dialog = gui.GetAddonByName("SelectYesno");
            var dialogOpen = !dialog.IsNull && dialog.IsVisible;
            var yesno = dialogOpen ? (AddonSelectYesno*)dialog.Address : null;
            // Fail closed if the generic yes/no dialog is not owned by this trade.
            var tradeConfirmation = yesno != null && yesno->ParentId == unit->Id &&
                yesno->YesButton != null && yesno->YesButton->IsEnabled;
            var action = acceptance.Next(Map(inventory->TradeLocalState), Map(inventory->TradeRemoteState),
                dialogOpen, tradeConfirmation);
            // Callback 0 = Trade / Yes. Callback 1 would cancel and is never sent.
            // Reference: ofnature/Charon, Charon/Services/Game/TradeInterop.cs.
            if (action == TradeAcceptanceAction.Lock) unit->FireCallbackInt(0);
            else if (action == TradeAcceptanceAction.Confirm) yesno->FireCallbackInt(0);
        }
        catch (Exception ex)
        {
            faulted = true;
            Reset();
            log.Error(ex, "Auto-accept trades failed; paused until disabled and enabled again");
            chat.PrintError("[Aetherworks] Auto-accept trades paused after an error. Disable and re-enable it to retry.");
        }
    }

    private static TradePhase Map(TradeState state) => state switch
    {
        TradeState.SelectingTradeGoods => TradePhase.Selecting,
        TradeState.LockedIn => TradePhase.Locked,
        TradeState.WaitingForConfirmation => TradePhase.Waiting,
        TradeState.Confirmed => TradePhase.Confirmed,
        _ => TradePhase.Inactive,
    };
}
