using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The syndicate's chat line and marks; the Syndicate tab itself is in HubSyn.cs, the convoy and crew shares in HubFleet.cs.</summary>
public partial class Ui
{
    string _synName = ""; bool _sayToSyn;
    SynView Syn => W.SynFor(P);
    /// <summary>Opens the chat line for the syndicate's own channel.</summary>
    public void SynChat() { if (Syn.Syn == null) { M.Hud.Msg("You are not in a syndicate"); return; } Chat(); _sayToSyn = true; _say.PlaceholderText = $"Say something on the {Syn.Syn.Name} channel"; }
    void SendSay(string t) { if (t.Trim() == "") return; if (_sayToSyn) M.Send(new CSyn("say", "", t.Trim())); else M.Send(new CSay(t.Trim())); }
    /// <summary>A button that marks a place (or a star) on every member's chart.</summary>
    void PingButton(Container r, string id) { if (Syn.Syn != null) B(r, "Mark for the syndicate", () => { M.Send(new CSyn("ping", id)); M.Hud.Msg("Marked for the syndicate"); }, true, 200); }
}
