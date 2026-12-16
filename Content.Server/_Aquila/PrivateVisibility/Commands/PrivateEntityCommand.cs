using Content.Server._Aquila.PrivateVisibility.Systems;
using Content.Server.Administration;
using Content.Server.Administration.Logs;
using Content.Shared.Administration;
using Content.Shared.Database;
using Robust.Server.Player;
using Robust.Shared.Console;
using Robust.Shared.Network;
using Robust.Shared.Player;

namespace Content.Server._Aquila.PrivateVisibility.Commands;

/// <summary>
/// Делает сущность видимой и слышимой только для указанных
/// игроков.
/// </summary>
[AdminCommand(AdminFlags.Admin)]
public sealed class PrivateEntityCommand : LocalizedEntityCommands
{
    [Dependency] private readonly IAdminLogManager _adminLog = default!;
    [Dependency] private readonly IPlayerManager _playerManager = default!;
    [Dependency] private readonly PrivateVisibilitySystem _privateVisibility = default!;

    /// <summary>
    /// Имя команды.
    /// </summary>
    public override string Command => "privateentity";

    /// <summary>
    /// Устанавливает или снимает ограничение видимости и слышимости
    /// сущности.
    /// </summary>
    public override void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        if (args.Length < 2)
        {
            shell.WriteError(Loc.GetString("shell-wrong-arguments-number"));
            return;
        }

        if (!NetEntity.TryParse(args[0], out var net))
        {
            shell.WriteError(Loc.GetString("shell-entity-uid-must-be-number"));
            return;
        }

        if (!EntityManager.TryGetEntity(net, out var uid))
        {
            shell.WriteError(Loc.GetString("shell-invalid-entity-id"));
            return;
        }

        var entity = uid.Value;
        var entityName = EntityManager.ToPrettyString(entity, null).ToString();

        if (args.Length == 2 && string.Equals(args[1], "clear", StringComparison.OrdinalIgnoreCase))
        {
            if (!_privateVisibility.ClearViewers(entity))
            {
                shell.WriteLine(Loc.GetString("cmd-privateentity-not-restricted", ("entity", entityName)));
                return;
            }

            shell.WriteLine(Loc.GetString("cmd-privateentity-cleared", ("entity", entityName)));
            _adminLog.Add(LogType.AdminCommands, LogImpact.High,
                $"{shell.Player?.Name ?? "Server"} cleared private visibility of {entityName}");
            return;
        }

        var viewers = new HashSet<NetUserId>();
        var names = new List<string>();

        for (var i = 1; i < args.Length; i++)
        {
            var playerArg = args[i];
            var session = FindSession(playerArg);
            if (session is null)
            {
                shell.WriteError(Loc.GetString("cmd-privateentity-player-not-found", ("player", playerArg)));
                return;
            }

            if (viewers.Add(session.UserId))
                names.Add(session.Name);
        }

        if (viewers.Count == 0)
        {
            shell.WriteError(Loc.GetString("cmd-privateentity-player-not-found", ("player", args[1])));
            return;
        }

        if (!_privateVisibility.SetViewers(entity, viewers))
        {
            shell.WriteError(Loc.GetString("shell-invalid-entity-id"));
            return;
        }

        var playerNames = string.Join(", ", names);
        shell.WriteLine(Loc.GetString("cmd-privateentity-success", ("entity", entityName), ("players", playerNames)));
        _adminLog.Add(LogType.AdminCommands, LogImpact.High,
            $"{shell.Player?.Name ?? "Server"} made {entityName} visible and audible only to: {playerNames}");
    }

    /// <summary>
    /// Возвращает подсказки для аргументов команды.
    /// </summary>
    public override CompletionResult GetCompletion(IConsoleShell shell, string[] args)
    {
        if (args.Length == 1)
        {
            return CompletionResult.FromHintOptions(
                CompletionHelper.NetEntities(args[0], EntityManager),
                Loc.GetString("cmd-privateentity-arg-entity"));
        }

        if (args.Length >= 2)
        {
            return CompletionResult.FromHintOptions(
                CompletionHelper.SessionNames(players: _playerManager),
                Loc.GetString("cmd-privateentity-arg-player"));
        }

        return CompletionResult.Empty;
    }

    private ICommonSession? FindSession(string playerArg)
    {
        if (_playerManager.TryGetSessionByUsername(playerArg, out var session))
            return session;

        if (Guid.TryParse(playerArg, out var id)
            && _playerManager.TryGetSessionById(new NetUserId(id), out session))
            return session;

        return null;
    }
}
