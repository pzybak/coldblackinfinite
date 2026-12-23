using System.Globalization; using System.Runtime.CompilerServices;
namespace ColdBlack.Sim;

/// <summary>The same text from the same numbers on every machine. Ids, keys and hashes are sometimes built from formatted numbers, and a player whose machine is set to,
/// say, German would write 1,5 where the server writes 1.5. So the simulation sets the invariant culture as soon as it is loaded, in the client, the server and the tests alike.
/// The projects also set InvariantGlobalization, which makes string comparison and sorting ordinal everywhere (ICU's collation is not the same as the server's).</summary>
static class Invariant
{
    [ModuleInitializer] internal static void Set() { CultureInfo.DefaultThreadCurrentCulture = CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.InvariantCulture; CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture; }
}
