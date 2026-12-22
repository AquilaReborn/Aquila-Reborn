// Работа выполнена Claude (Anthropic).

using Content.Server.Administration;
using Content.Server._Aquila.EventContent.Atlas739.Systems;
using Content.Shared.Administration;
using Robust.Shared.Console;

namespace Content.Server._Aquila.EventContent.Atlas739.Commands;

/// <summary>sotbattleend [ID часов участника] ([ID победителя] | draw)</summary>
[AdminCommand(AdminFlags.Round)]
public sealed class SotBattleEndCommand : LocalizedEntityCommands
{
    [Dependency] private readonly SotRoundSystem _sot = default!;

    public override string Command => "sotbattleend";
    public override string Description =>
        "Принудительно завершает битву и объявляет победителя на весь сервер. Без указания победителя побеждает тот, чьи часы целее.";
    public override string Help =>
        "Использование: sotbattleend <ID часов любого участника> [ID победителя | draw]";

    public override void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        if (args.Length is < 1 or > 2)
        {
            shell.WriteError(Help);
            return;
        }

        var winnerArg = args.Length == 2 ? args[1] : null;

        if (!_sot.TryEndBattle(args[0], winnerArg, out var battle, out var error) || battle == null)
        {
            shell.WriteError(error);
            return;
        }

        var result = battle.WinnerId == null ? "ничья" : $"победитель \"{battle.WinnerId}\"";
        shell.WriteLine($"Битва №{battle.Number} завершена принудительно: {result}.");
    }

    public override CompletionResult GetCompletion(IConsoleShell shell, string[] args)
    {
        return args.Length switch
        {
            1 => CompletionResult.FromHint("<ID часов участника>"),
            2 => CompletionResult.FromHint("[ID победителя | draw]"),
            _ => CompletionResult.Empty
        };
    }
}
