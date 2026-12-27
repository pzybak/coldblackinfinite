using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>Pictures for looking into playtest notes: `at` stands where an F8 note was written, and the rest repeat what the 27 December notes raised.</summary>
public partial class Tester
{
    async Task NoteShots()
    {
        // CBI_AT="0.20,-0.02,-5.76,-0.06,-0.96,-0.27;..." tools/shots.sh OUT at-: the position and the look of notes made aboard the Kestrel, copied from notes.md
        int k = 0; foreach (var at in (System.Environment.GetEnvironmentVariable("CBI_AT") ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            var n = at.Split(',').Select(x => double.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray(); await Shot("at-" + k++, (w, p, s) => { p.Frame = s.Id; p.Walking = true; p.Up = D3.Up; p.Pos = new(n[0], 0.02, n[2]); Aim2(p, p.Eye + new D3(n[3], n[4], n[5])); });
        }
        // at-dock-N: the note about the trim by the side window, docked, with the eye moved 4 mm a step: what jumps between the pictures pops in play
        for (int i = 0; i < 5; i++) { int n = i; await Shot("at-dock-" + n, (w, p, s) => { Docked(w, s, p); p.Frame = s.Id; p.Walking = true; p.Up = D3.Up; p.Pos = new(-0.63 + n * 0.004, 0.02, -6.89 + n * 0.004); Aim2(p, p.Eye + new D3(-0.5, -0.5, -0.45)); }); }
        void Seat(World w, Player p, Ship s, double yaw, double pitch) { p.Frame = s.Id; p.Walking = p.Seated = true; p.Up = D3.Up; p.Pos = new(0, 0, -7.35); p.Rot = Quat.Axis(D3.Up, yaw); p.Pitch = pitch; s.Target = "home/st0"; s.Pos = w.SiteNow["home/st0"].pos + new D3(300, 200, 2500); s.Vel = s.RefVel = w.SiteNow["home/st0"].vel; }
        D3 St(World w, Ship s) => (w.SiteNow["home/st0"].pos - s.Pos).Norm();
        await Shot("nt-glass-ahead", (w, p, s) => { Seat(w, p, s, 0, 0); s.Rot = Quat.Look(St(w, s), D3.Up) * Quat.Axis(D3.Up, 0.08); s.Vel += St(w, s) * 40; }, 60);
        await Shot("nt-glass-side", (w, p, s) => { Seat(w, p, s, 0, 0); s.Rot = Quat.Look(St(w, s), D3.Up) * Quat.Axis(D3.Up, 0.62); }, 60);
        await Shot("nt-glass-behind", (w, p, s) => { Seat(w, p, s, 0, 0); s.Rot = Quat.Look(-St(w, s), D3.Up) * Quat.Axis(D3.Up, 0.4); }, 60);
        await Shot("nt-glass-stand", (w, p, s) => { Seat(w, p, s, 0, 0); p.Seated = false; p.Pos = new(-0.24, 0.02, -6.49); p.Pitch = -0.1; s.Rot = Quat.Look(St(w, s), D3.Up) * Quat.Axis(D3.Up, -0.5); }, 60);
        await Shot("nt-glass-jump", (w, p, s) => { Seat(w, p, s, 0, 0); s.Target = ""; var here = w.StarOf(s.SysId); var to = w.Stars.Near(here, 8).First().s; s.SetJump(to.Id); s.Rot = Quat.Look((to.Ly - here.Ly).Norm(), D3.Up) * Quat.Axis(D3.Up, 0.1); }, 60);
        foreach (var h in new[] { "merlin", "pelican" }) await Shot("nt-glass-" + h, (w, p, s) => { s = Swap(w, s, h); s.Dock = DockState.Free; Seat(w, p, s, 0, 0); p.Pos = p.Pos with { Z = s.Def.Rooms[s.Def.Bridge].Box.Min.Z + 1.55 }; s.Rot = Quat.Look(St(w, s), D3.Up) * Quat.Axis(D3.Up, 0.45); }, 60);
        await Shot("nt-toasts", (w, p, s) => { p.Frame = s.Id; Stand(p, 0.3, -1.9); }, 30, 7, () => { M.Hud.Msg("Saved"); M.Hud.Msg("Note saved"); M.Hud.Msg("Breaker 3 tripped", true); });
        const string said = "Marek Mellis, loan officer\nSomething holed your hold on the way out. Small, but you're losing air. And the yard put your lights on the wrong breaker.";
        await Shot("nt-radio-foot", (w, p, s) => { p.Frame = s.Id; Stand(p, 0.3, -1.9); p.Torso = 45; p.ArmL = 80; p.Head = 70; M.Hud.Msg("Saved"); M.Hud.Msg("Note saved"); }, 200, 7, () => M.Hud.Radio(said));
        await Shot("nt-radio-seat", (w, p, s) => Seat(w, p, s, 0, 0), 200, 7, () => M.Hud.Radio(said));
        // the pages after a window has been in the middle of the screen, with their slide running as it does in play
        foreach (var page in new[] { "help", "settings0" }) await Shot("nt-menu-" + page, (w, p, s) => { p.Frame = s.Id; Stand(p, 0.2, -1.9); }, 40, 7, async () => { Ux.Instant = false; M.Ui.TakeNote(); await Frames(8); M.Ui.Close(); M.Ui.Pause(); M.Ui.MenuGo(page); }); Ux.Instant = true;
    }
}
