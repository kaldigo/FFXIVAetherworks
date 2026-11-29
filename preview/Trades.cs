using System.Numerics;

namespace AetherworksPreview;

public sealed class Trades() : Screen(WorkspaceStart.Features, "auto-accept-trades")
{
    public override string Name => "trades";
    public override Vector2 WindowSize => new(780, 700);
}
