using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The clinic's counter, in the terminals' frame: each part of the body and how it is, and what treating all of it costs.</summary>
public partial class Ui
{
    void Clinic() => Term("clinic", "Clinic", () =>
    {
        int c = (int)(600 - P.Head - P.Torso - P.ArmL - P.ArmR - P.LegL - P.LegR) / 4; var box = Ux.Col(_body, 10); box.CustomMinimumSize = new(620, 0); box.SizeFlagsHorizontal = SizeFlags.ShrinkCenter; box.SizeFlagsVertical = SizeFlags.ExpandFill; HubBits.Gap(box, 10); HubBits.Head(box, "How you are");
        foreach (var (n, v) in new[] { ("Head", P.Head), ("Body", P.Torso), ("Left arm", P.ArmL), ("Right arm", P.ArmR), ("Left leg", P.LegL), ("Right leg", P.LegR) })
        {
            var col = v >= 99.5 ? Ux.Good : v >= 50 ? Ux.Amber : Ux.Bad; var r = Ux.Row(TermBits.Card(box, TermBits.Look.Faint, null, new(16, 9)), 16); Ux.Text(r, n, 17, TermBits.Row).CustomMinimumSize = new(120, 0);
            float f = (float)v / 100; Ux.Bar(r, () => f, 6, col); var t = Ux.Text(r, v >= 99.5 ? "Sound" : $"{v:0}%", 16, col, 600); t.CustomMinimumSize = new(70, 0); t.HorizontalAlignment = HorizontalAlignment.Right;
        }
        HubBits.Gap(box, 6); var foot = Ux.Row(box, 16); Ux.Para(foot, c <= 0 ? "You are in one piece. Nothing to treat." : P.Credits < c ? $"Full treatment is {Cr(c)}. They will take the {Cr(P.Credits)} you have." : $"Full treatment is {Cr(c)}.", 16, Ux.Body2).SizeFlagsVertical = SizeFlags.ShrinkCenter;
        Ux.Btn(foot, "Treat everything", Ux.Kind.Grad, () => M.Send(new CTrade("heal")), c > 0, 11, new(22, 12));
    }, () => $"{(int)P.Head}|{(int)P.Torso}|{(int)P.ArmL}|{(int)P.ArmR}|{(int)P.LegL}|{(int)P.LegR}|{P.Credits}", brand: "Saint Clair Biomedical", sub: W.Site(Sid)?.Name ?? "");
}
