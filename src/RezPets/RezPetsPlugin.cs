using System.Text.Json;
using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Modules.Commands;
using CounterStrikeSharp.API.Modules.Utils;
using CounterStrikeSharp.API.Modules.Timers;
using Microsoft.Extensions.Logging;

namespace RezPets;

/// <summary>
/// Native CS2 chicken companion. The engine's own CChicken leader/owner handles
/// are used so the chicken AI can follow the player's pawn without scripted teleporting.
/// </summary>
public sealed class RezPetsPlugin : BasePlugin
{
    private readonly HashSet<ulong> _enabledPlayers = [];
    private readonly Dictionary<ulong, CChicken> _pets = [];
    private readonly Dictionary<ulong, CPointWorldText> _petLabels = [];
    private string _dataFile = string.Empty;

    public override string ModuleName => "RezPets";
    public override string ModuleVersion => "0.3.0";
    public override string ModuleAuthor => "JekProGamer";
    public override string ModuleDescription => "Native CS2 chicken companion system";

    public override void Load(bool hotReload)
    {
        _dataFile = Path.Combine(ModuleDirectory, "enabled_players.json");
        LoadPlayerSettings();

        AddCommand("css_pet", "Включить или выключить курицу-питомца", OnPetCommand);

        RegisterEventHandler<EventPlayerSpawn>(OnPlayerSpawn);
        RegisterEventHandler<EventPlayerDeath>(OnPlayerDeath);
        RegisterEventHandler<EventPlayerDisconnect>(OnPlayerDisconnect);
        RegisterListener<Listeners.OnEntityTakeDamagePre>(OnEntityTakeDamagePre);

        RegisterListener<Listeners.OnMapEnd>(OnMapEnd);
        AddTimer(0.5f, MaintainPets, TimerFlags.REPEAT | TimerFlags.STOP_ON_MAPCHANGE);

        if (hotReload)
        {
            AddTimer(1.0f, RestorePetsForConnectedPlayers);
        }

        Logger.LogInformation("RezPets v{Version} loaded. Command: !pet", ModuleVersion);
    }

    public override void Unload(bool hotReload)
    {
        foreach (var pet in _pets.Values.ToArray())
        {
            RemovePetEntity(pet);
        }

        _pets.Clear();
        foreach (var label in _petLabels.Values.ToArray()) RemoveLabelEntity(label);
        _petLabels.Clear();
        SavePlayerSettings();
    }

    private void OnPetCommand(CCSPlayerController? player, CommandInfo command)
    {
        if (player == null || !player.IsValid || player.SteamID == 0)
        {
            return;
        }

        var steamId = player.SteamID;

        if (_enabledPlayers.Remove(steamId))
        {
            RemovePet(steamId);
            SavePlayerSettings();
            player.PrintToChat("[RezPets] Питомец выключен.");
            return;
        }

        _enabledPlayers.Add(steamId);
        SavePlayerSettings();

        if (!TryGetAlivePawn(player, out _))
        {
            player.PrintToChat("[RezPets] Питомец включён и появится после возрождения.");
            return;
        }

        if (SpawnPet(player))
        {
            player.PrintToChat("[RezPets] Твоя курица теперь с тобой! Повторно !pet — убрать питомца.");
        }
    }

    private HookResult OnEntityTakeDamagePre(CBaseEntity entity, CTakeDamageInfo info)
    {
        // Cancel every damage source targeting one of our companion chickens.
        foreach (var pet in _pets.Values)
        {
            if (pet.IsValid && entity.Index == pet.Index)
            {
                return HookResult.Handled;
            }
        }

        return HookResult.Continue;
    }

    private HookResult OnPlayerSpawn(EventPlayerSpawn gameEvent, GameEventInfo info)
    {
        var player = gameEvent.Userid;
        if (player == null || !player.IsValid || !_enabledPlayers.Contains(player.SteamID))
        {
            return HookResult.Continue;
        }

        // Wait until the player's pawn is fully initialized by the game.
        AddTimer(0.25f, () =>
        {
            if (player.IsValid && _enabledPlayers.Contains(player.SteamID))
            {
                SpawnPet(player);
            }
        });

        return HookResult.Continue;
    }

    private HookResult OnPlayerDeath(EventPlayerDeath gameEvent, GameEventInfo info)
    {
        var player = gameEvent.Userid;
        if (player != null && player.IsValid)
        {
            RemovePet(player.SteamID);
        }

        return HookResult.Continue;
    }

    private HookResult OnPlayerDisconnect(EventPlayerDisconnect gameEvent, GameEventInfo info)
    {
        var steamId = gameEvent.Xuid;
        if (steamId != 0)
        {
            RemovePet(steamId);
        }

        return HookResult.Continue;
    }

    private void OnMapEnd()
    {
        foreach (var pet in _pets.Values.ToArray())
        {
            RemovePetEntity(pet);
        }

        _pets.Clear();
        foreach (var label in _petLabels.Values.ToArray()) RemoveLabelEntity(label);
        _petLabels.Clear();
    }

    private void RestorePetsForConnectedPlayers()
    {
        foreach (var player in Utilities.GetPlayers())
        {
            if (_enabledPlayers.Contains(player.SteamID))
            {
                SpawnPet(player);
            }
        }
    }

    private bool SpawnPet(CCSPlayerController player)
    {
        if (!TryGetAlivePawn(player, out var pawn))
        {
            return false;
        }

        var steamId = player.SteamID;

        if (_pets.TryGetValue(steamId, out var existing) && existing.IsValid)
        {
            return true;
        }

        _pets.Remove(steamId);

        try
        {
            var chicken = Utilities.CreateEntityByName<CChicken>("chicken");
            if (chicken == null || !chicken.IsValid)
            {
                Logger.LogWarning("Failed to create native chicken for SteamID {SteamId}", steamId);
                player.PrintToChat("[RezPets] Не удалось создать курицу. Проверь лог сервера.");
                return false;
            }

            var origin = pawn.AbsOrigin;
            if (origin != null)
            {
                chicken.Teleport(new Vector(origin.X + 36.0f, origin.Y + 24.0f, origin.Z));
            }

            chicken.DispatchSpawn();

            // CChicken exposes native AI handles for its player leader and owner.
            chicken.Leader.Raw = pawn.EntityHandle.Raw;
            chicken.Owner.Raw = player.EntityHandle.Raw;
            chicken.TurnRate = 360.0f;

            // SOLID_NONE: the companion must not block players or shots.
            chicken.Collision.SolidType = (SolidType_t)0;

            _pets[steamId] = chicken;
            SpawnPetLabel(player, chicken);
            Logger.LogInformation("Spawned native chicken for SteamID {SteamId}, entity {EntityIndex}",
                steamId, chicken.Index);
            return true;
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Failed to spawn native chicken for SteamID {SteamId}", steamId);
            player.PrintToChat("[RezPets] Ошибка создания курицы. Подробности в логе сервера.");
            return false;
        }
    }

    private static bool TryGetAlivePawn(CCSPlayerController player, out CCSPlayerPawn pawn)
    {
        pawn = null!;

        if (!player.IsValid || player.Connected != PlayerConnectedState.Connected)
        {
            return false;
        }

        var currentPawn = player.PlayerPawn.Value;
        if (currentPawn == null || !currentPawn.IsValid || currentPawn.Health <= 0)
        {
            return false;
        }

        pawn = currentPawn;
        return true;
    }

    private void RemovePet(ulong steamId)
    {
        if (!_pets.Remove(steamId, out var pet))
        {
            return;
        }

        RemovePetEntity(pet);
        if (_petLabels.Remove(steamId, out var label)) RemoveLabelEntity(label);
    }

    private void SpawnPetLabel(CCSPlayerController player, CChicken chicken)
    {
        if (_petLabels.Remove(player.SteamID, out var oldLabel)) RemoveLabelEntity(oldLabel);

        try
        {
            var label = Utilities.CreateEntityByName<CPointWorldText>("point_worldtext");
            if (label == null || !label.IsValid)
            {
                Logger.LogWarning("Could not create overhead label for pet owned by {SteamId}", player.SteamID);
                return;
            }

            label.MessageText = $"Твоя ручная цыпа RezTop\n{player.PlayerName}";
            label.FontSize = 22.0f;
            label.WorldUnitsPerPx = 0.05f;
            label.Fullbright = true;
            label.DrawBackground = false;
            label.Enabled = true;
            label.DispatchSpawn();

            var origin = chicken.AbsOrigin;
            if (origin != null)
                label.Teleport(new Vector(origin.X, origin.Y, origin.Z + 30.0f));

            _petLabels[player.SteamID] = label;
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Failed to create overhead label for pet owned by {SteamId}", player.SteamID);
        }
    }

    private void MaintainPets()
    {
        foreach (var pair in _pets.ToArray())
        {
            var steamId = pair.Key;
            var chicken = pair.Value;
            var player = Utilities.GetPlayers().FirstOrDefault(p => p.IsValid && p.SteamID == steamId);

            if (player == null || !TryGetAlivePawn(player, out var pawn))
            {
                RemovePet(steamId);
                continue;
            }

            if (!chicken.IsValid)
            {
                _pets.Remove(steamId);
                if (_petLabels.Remove(steamId, out var missingLabel)) RemoveLabelEntity(missingLabel);
                SpawnPet(player);
                continue;
            }

            var playerOrigin = pawn.AbsOrigin;
            var chickenOrigin = chicken.AbsOrigin;
            if (playerOrigin == null || chickenOrigin == null) continue;

            var dx = playerOrigin.X - chickenOrigin.X;
            var dy = playerOrigin.Y - chickenOrigin.Y;
            var dz = playerOrigin.Z - chickenOrigin.Z;
            var distanceSquared = dx * dx + dy * dy + dz * dz;

            // Native chicken AI follows the Leader handle. This leash is a safety net
            // for cases where navigation gets stuck or the chicken wanders too far away.
            if (distanceSquared > 450.0f * 450.0f)
            {
                chicken.Teleport(new Vector(playerOrigin.X + 42.0f, playerOrigin.Y + 24.0f, playerOrigin.Z));
                chicken.Leader.Raw = pawn.EntityHandle.Raw;
                chicken.Owner.Raw = player.EntityHandle.Raw;
            }

            if (_petLabels.TryGetValue(steamId, out var label) && label.IsValid)
            {
                var currentOrigin = chicken.AbsOrigin;
                if (currentOrigin != null)
                    label.Teleport(new Vector(currentOrigin.X, currentOrigin.Y, currentOrigin.Z + 30.0f));
                var expectedText = $"Твоя ручная цыпа RezTop\n{player.PlayerName}";
                if (label.MessageText != expectedText) label.MessageText = expectedText;
            }
            else
            {
                SpawnPetLabel(player, chicken);
            }
        }
    }

    private static void RemoveLabelEntity(CPointWorldText label)
    {
        if (label.IsValid) label.Remove();
    }

    private static void RemovePetEntity(CChicken pet)
    {
        if (pet.IsValid)
        {
            pet.Remove();
        }
    }

    private void LoadPlayerSettings()
    {
        try
        {
            if (!File.Exists(_dataFile))
            {
                return;
            }

            var saved = JsonSerializer.Deserialize<HashSet<ulong>>(File.ReadAllText(_dataFile));
            if (saved != null)
            {
                _enabledPlayers.UnionWith(saved);
            }
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Failed to load RezPets player settings from {Path}", _dataFile);
        }
    }

    private void SavePlayerSettings()
    {
        try
        {
            Directory.CreateDirectory(ModuleDirectory);
            File.WriteAllText(_dataFile, JsonSerializer.Serialize(_enabledPlayers.OrderBy(id => id)));
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Failed to save RezPets player settings to {Path}", _dataFile);
        }
    }
}
