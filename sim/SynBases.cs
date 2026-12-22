namespace ColdBlack.Sim;

/// <summary>Building at somebody else's base: their crew, and their syndicate if they let it aboard, may set down modules that join it. A module set down there is the base's owner's.</summary>
public partial class World
{
    /// <summary>Whether a player may build at bases of this owner: their own, or as the owner's crew (named, or the syndicate when the owner lets it aboard).</summary>
    public bool Builds(Player p, string owner) => p.Id == owner || CrewOf(p, owner);
    /// <summary>The owner of the base a module set down here would join, if it is somebody else's that the player may build at; else null.</summary>
    Player? BuildsFor(Player p, string frame, D3 at)
    {
        var wb = OnBody(frame, at); var core = Modules.Where(c => c.Kind == "core" && c.Owner != p.Id && Builds(p, c.Owner) && GroundBody(c.Frame) == GroundBody(frame)).FirstOrDefault(c => BaseOf(c).Any(o => (OnBody(o.Frame, o.Pos) - wb).Length <= LinkReach));
        return core != null && !Modules.Any(c => c.Kind == "core" && c.Owner == p.Id && GroundBody(c.Frame) == GroundBody(frame) && BaseOf(c).Any(o => (OnBody(o.Frame, o.Pos) - wb).Length <= LinkReach)) ? Who(core.Owner) : null;
    }
}
