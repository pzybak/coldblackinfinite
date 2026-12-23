namespace ColdBlack.Sim;

/// <summary>Everything a client may ask for. The server checks each request; clients never change state themselves.</summary>
public abstract record Cmd;
public record CInput(MoveInput In) : Cmd;
public record CFly(double Throttle, double StrafeX, double StrafeY, double Pitch, double Yaw, double Roll) : Cmd;
public record CShip(string What, double V = 0, string S = "") : Cmd;                 // assist, super, dock, launch, auto, target, stand
public record CItem(string What, string Id = "", int N = 1) : Cmd;                   // use, suit, boots, stow, take, drop, craft, machine, stopmachine, track
/// <summary>Move N items from square I of one container to square J of another. J = -1 puts them anywhere. To can also be "ground" or "sort".</summary>
public record CSlot(string From, int I, string To, int J = -1, int N = 999) : Cmd;
public record CTrade(string What, string Id = "", int N = 1, bool Hold = true) : Cmd; // buy, sell, fuel, repair, upgrade, module, accept, deliver, pay, rescue, newship, heal, name
public record CKey(ushort Ch) : Cmd;
public record CLeaveTerminal : Cmd;
public record CFlash(int Computer, string Source, string Lang) : Cmd;                 // asm, lc, stock
/// <summary>A program already built. Never sent by a client.</summary>
public record CLoad(CFlash Flash, Computer.Image? Image, string Error) : Cmd;
public record CDebug(int Computer, string What, int V = 0) : Cmd;                     // pause, step, run, reset, break, wire
public record CRespawn : Cmd;
/// <summary>Lets somebody use your ship and machines, or stops them.</summary>
public record CCrew(string Id, bool On) : Cmd;
public record CSay(string Text) : Cmd;
/// <summary>A direct message to one player on the server, by id. Only somebody online hears it; nothing of it is kept.</summary>
public record CTell(string To, string Text) : Cmd;
/// <summary>Syndicates, crew shares and convoys: found, invite, accept, decline, leave, remove, rank, share, say, ping, course, start, pay; convoy, cinvite, cjoin, cdecline, cdrop, cleave.</summary>
public record CSyn(string What, string Id = "", string S = "", int N = 0) : Cmd;
public record CCheat(string Line) : Cmd;                                                // debug mode only

public record GameEvent(string Kind, string Who, double V, string Text = "");
/// <summary>Something lying about. Big is empty for a heap of small things; otherwise it is what the one big thing is: "canister", or an item too large for a pack.</summary>
public class Drop { public int Id; public string Frame = "", Big = "", Owner = ""; /* whose it is after they died; things put down on purpose are anybody's */ public D3 Pos; public double Turn; public Dictionary<string, int> Items = new(); public double Expires; /* a crate adrift with its owner's mark: the station to return it to (sim/FindWork.cs) */ public string Mark = ""; }
/// <summary>What the player is looking at and what the use keys would do to it.</summary>
public record Aim(string Key, string Name, string Use, double Hold = 0, string Alt = "", bool Repeat = false, /* done with what is in the hands, not with a free one */ bool Tool = false);
/// <summary>Something the ship is about to hit: metres to go, closing speed, seconds left.</summary>
public record Threat(string Name, double Dist, double Speed, double Time);
