using CounterStrikeSharp.API.Core;

namespace RezPets;

/// <summary>
/// Initial project scaffold for the native CS2 chicken companion.
/// Entity spawning and natural follow movement will be implemented only
/// after validating the chicken entity and movement API on the target server.
/// </summary>
public sealed class RezPetsPlugin : BasePlugin
{
    public override string ModuleName => "RezPets";
    public override string ModuleVersion => "0.1.0";
    public override string ModuleAuthor => "JekProGamer";
    public override string ModuleDescription => "Native CS2 chicken companion system";

    public override void Load(bool hotReload)
    {
        Logger.LogInformation(
            "RezPets scaffold loaded. Planned companion entity: native CS2 chicken (chicken). " +
            "No custom assets are required.");
    }
}
