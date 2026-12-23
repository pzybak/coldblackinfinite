using Godot; using ColdBlack.Sim; using ColdBlack.Sim.Computer;
namespace ColdBlack.Client;

/// <summary>The shipyard's Fitting tab (mockup TermYardFit): the slots of the ship in a bay here on the left; on the right, for the chosen slot, the player's parts of its kind in storage (those kept here lit, those kept at other stations greyed with where they are) and what the yard sells.
/// Moving a part to storage, fitting one from storage (a swap: the old part goes into storage), selling a stored part, buying a new one. See docs/fleet.md.</summary>
public partial class Ui
{
    /// <summary>The chosen slot ("module0", "gun1", "shield", "computer"), and the chosen thing on the right: "p:N" a stored part, "b:ID" a part for sale.</summary>
    internal string _slot = "", _fitPick = "";

    internal void YardFit() => Term("yardfit", "Shipyard", () =>
    {
        var s = W.ShipAt(P); var (a, b) = HubBits.Split(_body, 520, 32, 8, 8);
        if (s == null) { YardStores(b, null, "", ""); return; }
        var slots = World.SlotsOf(s).Append("computer").ToList(); if (!slots.Contains(_slot)) { _slot = slots.FirstOrDefault(x => x != "computer" && World.FittedIn(s, x) == "") ?? slots[0]; _fitPick = ""; }
        HubBits.Head(a, $"Your {s.H.Name}"); var list = Kept(HubBits.Scroll(a, 8, true), "fit"); var mounts = Weaponry.MountsOf(s.Model);
        foreach (var k in slots)
        {
            var kind = k == "computer" ? "computer" : World.SlotKind(k)!; int i = k == "computer" ? 0 : World.SlotIndex(s, k); var item = k == "computer" ? s.Computers[0].Cpu.Tier.Name : World.FittedIn(s, k) ?? "";
            string label = kind switch { "module" => $"Module {(char)('A' + i)}", "gun" => $"Gun {i + 1}", "shield" => "Shield", _ => "Computer" };
            string name = kind == "computer" ? item : item == "" ? "Empty" : World.PartInfo(kind, item).name;
            string sub = kind switch { "module" => s.Def.Rooms[s.Def.Fix("slot" + i).Room].Name.ToLower(), "gun" => mounts[i].Name.ToLower(), "computer" => CpuLine(s.Computers[0].Cpu.Tier), _ => "" };
            string key = k; var c = TermBits.Card(list, k == _slot ? TermBits.Look.Lit : TermBits.Look.Plain, () => { if (_slot != key) { _slot = key; _fitPick = ""; Refill(); } }, new(14, 11));
            var r = Ux.Row(c, 12); var l = Ux.Caps(r, label, 9, Ux.Faint, 0.14f); l.CustomMinimumSize = new(96, 0); var v = HubBits.Lines(r, 0); Ux.Text(v, name, 16, item == "" ? TermBits.Off : TermBits.Row); if (sub != "") Ux.Text(v, sub, 13, Ux.Faint);
        }
        var why = _slot == "computer" ? "The ship's computer is upgraded, not stored" : W.CantStore(P, s, _slot); var f = Ux.Row(a, 8);
        TermBits.Pay(f, "Move to storage", -1, Ux.Kind.Secondary, () => { M.Send(new CTrade("store", _slot)); _fitPick = ""; }, why == null, why ?? "");
        YardStores(b, s, _slot, _slot == "computer" ? "computer" : World.SlotKind(_slot)!);
    }, YardSig, YardTabs(1));

    static string CpuLine(Tier t) => $"{t.Ips / 1000}k/s · {t.Words / 1024}K · {t.Ports} ports";

    /// <summary>The right of the Fitting tab: the stored parts of the slot's kind and what is for sale, and the buttons for what is chosen. With no ship here, every stored part (they can still be sold).</summary>
    void YardStores(VBoxContainer b, Ship? s, string slot, string kind)
    {
        var parts = P.Parts.Where(x => kind == "" || x.Kind == kind).OrderBy(x => x.Station != Sid).ThenBy(x => x.Id).ToList();
        if (_fitPick == "" && parts.FirstOrDefault(x => x.Station == Sid) is { } first) _fitPick = $"p:{first.Id}";
        var list = Kept(HubBits.Scroll(b, 8, true), "fitr" + kind);
        if (parts.Count > 0)
        {
            HubBits.Head(list, "In storage");
            foreach (var x in parts)
            {
                var (name, _) = World.PartInfo(x.Kind, x.Item); bool here = x.Station == Sid, on = _fitPick == $"p:{x.Id}"; string key = $"p:{x.Id}";
                var info = x.Kind switch { "module" => Items.Modules.FirstOrDefault(m => m.Id == x.Item)?.Info, "gun" => Weaponry.Weapon(x.Item)?.Info, _ => Weaponry.Shield(x.Item)?.Info } ?? "";
                var c = TermBits.Card(list, on ? TermBits.Look.Picked : here ? TermBits.Look.Plain : TermBits.Look.Faint, () => { _fitPick = key; Refill(); }, new(14, 12)); if (!here) c.Modulate = new(1, 1, 1, 0.45f);
                var r = Ux.Row(c, 14); var v = HubBits.Lines(r, 2); Ux.Text(v, name, 16, TermBits.Row); var sl = TermBits.Trim(Ux.Text(v, here ? $"{TermBits.Short(info)} · stored here" : $"stored at {W.NameOf(x.Station)}", 13, Ux.Faint)); sl.TooltipText = info; sl.MouseFilter = MouseFilterEnum.Pass;
                Ux.Caps(r, "Owned", 9, Ux.Good, 0.14f);
            }
            HubBits.Gap(list, 8);
        }
        // for sale
        var sale = new List<(string id, string name, string info, int price, int cost, bool can)>(); var cr = P.Credits;
        if (s != null)
        {
            int i = kind == "computer" ? 0 : World.SlotIndex(s, slot);
            if (kind == "module") foreach (var m in Items.Modules.Where(m => s.Slots.All(o => o.Module != m.Id) && !World.PartsAt(P, Sid).Any(x => x.Item == m.Id))) sale.Add((m.Id, m.Name, m.Info, m.Price, m.Price, !s.Slots.Any(o => o.Module == m.Id) && cr >= m.Price));
            if (kind == "gun") { var old = Weaponry.Weapon(s.Guns[i]); foreach (var w in Weaponry.Weapons.Where(w => Weaponry.Fits(w, Weaponry.MountsOf(s.Model)[i]))) { int cost = w.Price - (old?.Price ?? 0) / 2; sale.Add((w.Id, w.Name, w.Info, w.Price, cost, old != w && cr >= cost)); } }
            if (kind == "shield") foreach (var sd in Weaponry.Shields) { int cost = sd.Price - (s.Shielding?.Price ?? 0) / 2; sale.Add((sd.Id, sd.Name, sd.Info, sd.Price, cost, s.Shielding != sd && cr >= cost)); }
            if (kind == "computer") foreach (var (t, pr) in World.ComputerPrices) { var tt = Tier.Get(t); if (tt.Ips > s.Computers[0].Cpu.Tier.Ips) sale.Add((t, t, CpuLine(tt), pr, pr, cr >= pr)); }
        }
        if (sale.Count > 0)
        {
            HubBits.Head(list, "For sale");
            foreach (var x in sale)
            {
                string key = $"b:{x.id}"; var c = TermBits.Card(list, _fitPick == key ? TermBits.Look.Picked : TermBits.Look.Faint, () => { _fitPick = key; Refill(); }, new(14, 12));
                var r = Ux.Row(c, 14); var v = HubBits.Lines(r, 2); Ux.Text(v, x.name, 16, TermBits.Row); var sl = TermBits.Trim(Ux.Text(v, TermBits.Short(x.info), 13, Ux.Faint)); sl.TooltipText = x.info; sl.MouseFilter = MouseFilterEnum.Pass;
                Ux.Money(r, x.price, 17, TermBits.Row, 600, "", 13, 5);
            }
        }
        // what the chosen thing can do
        var f = Ux.Row(b, 8);
        if (_fitPick.StartsWith("b:") && s != null && sale.FirstOrDefault(x => "b:" + x.id == _fitPick) is { id: not null } buy)
        {
            int i = kind == "computer" ? 0 : World.SlotIndex(s, slot);
            CTrade cmd = kind switch { "module" => new("module", buy.id, i), "gun" => new("weapon", buy.id, i), "shield" => new("shield", buy.id), _ => new("upgrade", buy.id) };
            TermBits.Pay(f, "Buy", buy.cost, Ux.Kind.Grad, () => { M.Send(cmd); _fitPick = ""; }, buy.can, cr < buy.cost ? "Not enough credits" : "");
            return;
        }
        var part = _fitPick.StartsWith("p:") && int.TryParse(_fitPick[2..], out var pid) ? P.Parts.FirstOrDefault(x => x.Id == pid) : null;
        if (part != null && part.Station == Sid) TermBits.Pay(f, "Sell", World.PartInfo(part.Kind, part.Item).price / 2, Ux.Kind.Secondary, () => { M.Send(new CTrade("sellpart", "", part.Id)); _fitPick = ""; });
        if (s == null) return; var why = part == null ? "" : W.CantFitPart(P, s, slot, part.Id);
        TermBits.Pay(f, "Fit from storage", -1, Ux.Kind.Grad, () => { M.Send(new CTrade("fitpart", slot, part!.Id)); _fitPick = ""; }, part != null && why == null, why ?? "");
    }
}
