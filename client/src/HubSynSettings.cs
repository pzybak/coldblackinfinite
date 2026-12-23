using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The Syndicate tab's Settings page, the owner's alone: who may do each thing the settings give (the owner, Treasurers too, or everyone), the heir, handing over ownership and dissolving.</summary>
public partial class Ui
{
    /// <summary>Each setting's words on the page, by its key in <see cref="World.Settings"/>.</summary>
    static readonly Dictionary<string, string> SettingNames = new() { ["invite"] = "Invite players", ["remove"] = "Remove members", ["bases"] = "Rearrange or pack up syndicate bases", ["baseout"] = "Give a base back to a member", ["marks"] = "Set and delete waypoints", ["stock"] = "Take stock from syndicate bases", ["emblem"] = "Change the emblem" };

    void SynSettings(Container page, SynView v, Syndicate y)
    {
        var (a, b) = HubBits.Split(page, 700, 34, 4, 8); HubBits.Head(a, "Who may"); var list = HubBits.Scroll(a, 0);
        foreach (var (key, _, start, what) in World.Settings)
        {
            var pc = new PanelContainer(); pc.AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = Colors.Transparent, BorderColor = Ux.Soft, BorderWidthBottom = 1, ContentMarginTop = 8, ContentMarginBottom = 8 }); list.AddChild(pc);
            var r = Ux.Row(pc, 16); Ux.Text(r, SettingNames.GetValueOrDefault(key, char.ToUpper(what[0]) + what[1..]), 16, new Color("e1e7ee")).SizeFlagsHorizontal = SizeFlags.ExpandFill;
            int lv = y.Levels.TryGetValue(key, out var l) ? l : start; Ux.Segments(r, new[] { "Owner", "Treasurers", "Everyone" }, lv, n => M.Send(new CSyn("level", "", key, n)), 112, 9);
        }
        HubBits.Head(b, "Heir"); var others = v.Mates.Where(m => m.Id != y.Owner).ToList();
        HubBits.Drop(b, y.Heir == "" ? "Nobody" : SynName(y.Heir), _hub, () => others.Select(m => (m.Name, Ux.Body, (Action)(() => M.Send(new CSyn("heir", m.Id))), false)).Append(("Nobody", Ux.Muted, () => M.Send(new CSyn("heir", "")), others.Count > 0)).ToList(), others.Count > 0);
        Ux.Text(b, "Takes your place if you leave or are away 14 days.", 13, Ux.Faint);
        HubBits.Fill(b); Button? hand = null;
        hand = HubBits.Big(b, "Hand over ownership", Ux.Kind.Secondary, () => HubBits.Menu(_hub, hand!, others.Select(m => (m.Name, Ux.Body, (Action)(() => Confirm("Hand over ownership?", $"{m.Name} becomes the owner. You stay a member.", () => M.Send(new CSyn("owner", m.Id)), Syndicate)), false)).ToList(), hand!.Size.X, true), others.Count > 0);
        HubBits.Big(b, "Dissolve syndicate", Ux.Kind.Danger, () => Confirm("Dissolve the syndicate?", $"The treasury ({Cr((int)Math.Min(y.Treasury, int.MaxValue))}) is shared out by what each member put in, and each syndicate base goes back to whoever built or handed it over. {y.Name} is no more.", () => M.Send(new CSyn("dissolve", "", "yes")), Syndicate));
    }
}
