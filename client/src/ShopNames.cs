namespace ColdBlack.Client;

/// <summary>Names for the shops, cafes and buildings of a city, from a number of their own: what is written on their signs (<see cref="FrontView"/>).</summary>
public static class ShopNames
{
    static readonly string[] Words = { "Halcyon", "Meridian", "Lumen", "Kepler", "Nova", "Orbit", "Zenith", "Vega", "Aster", "Solace", "Tessera", "Cobalt", "Juniper", "Corvid", "Marlow", "Ostrava", "Kintsugi", "Saffron", "Indigo", "Quill", "Larkspur", "Ember", "Tamsin", "Okoro", "Ines", "Mirabel", "Daeho", "Farrow", "Pell", "Yuen", "Abara", "Sorensen" };
    static readonly string[] Heads = { "Vel", "Ar", "Cass", "Dor", "Em", "Fen", "Hal", "Ix", "Jor", "Kal", "Mer", "Nyx", "Or", "Pax", "Sol", "Tel", "Ul", "Vos", "Wren", "Zar" };
    static readonly string[] Tails = { "a", "is", "on", "ett", "ine", "ora", "us", "ix", "elle", "and", "ory", "en" };
    static readonly string[][] Trades =
    {
        new[] { "{0} Market", "{0} Provisions", "{0} & Daughters", "Optics {0}", "{0} Electronics", "{0} Pharmacy", "{0} Goods", "{0} Hardware", "{0} Instruments", "Fresh {0}" },   /* goods */
        new[] { "{0} Outfitters", "Atelier {0}", "{0} Tailors", "{0} Threads", "{0} & Co", "Maison {0}", "{0} Wear" },                                                                 /* clothes */
        new[] { "Café {0}", "{0} Noodle Bar", "{0} Tea Room", "{0} Bakery", "{0} Kitchen", "{0} Dumplings", "{0} Coffee", "Bar {0}" },                                                  /* cafes */
        new[] { "{0} House", "One {0}", "{0} Tower", "{0} Centre", "{0} Exchange", "{0} Plaza", "{0} Court" },                                                                         /* buildings */
        new[] { "{0} Grocer", "{0} Repairs", "{0} Barber", "{0} Laundry", "{0} Deli", "Hair {0}", "{0} Flowers", "{0} Books" },                                                         /* corner shops */
    };
    static uint Mix(uint h, uint k) { h ^= k * 0x9E3779B1u; h ^= h >> 15; h *= 0x2C1B3C6Du; h ^= h >> 12; return h; }
    /// <summary>A name for a sign of this trade (0 goods, 1 clothes, 2 cafes, 3 buildings, 4 corner shops).</summary>
    public static string Of(int trade, uint h)
    {
        var who = Mix(h, 1) % 3 == 0 ? Heads[Mix(h, 2) % Heads.Length] + Tails[Mix(h, 3) % Tails.Length] : Words[Mix(h, 4) % (uint)Words.Length]; var t = Trades[trade];
        return string.Format(t[Mix(h, 5) % t.Length], who);
    }
}
