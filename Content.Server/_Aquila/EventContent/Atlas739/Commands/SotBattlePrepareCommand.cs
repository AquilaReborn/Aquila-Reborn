// Работа выполнена Claude (Anthropic).

using Content.Server.Administration;
using Content.Server._Aquila.EventContent.Atlas739.Systems;
using Content.Shared.Administration;
using Robust.Shared.Console;

namespace Content.Server._Aquila.EventContent.Atlas739.Commands;

/// <summary>sotbattleprepare [ID часов]</summary>
[AdminCommand(AdminFlags.Round)]
public sealed class SotBattlePrepareCommand : LocalizedEntityCommands
{
    [Dependency] private readonly SotRoundSystem _sot = default!;

    public override string Command => "sotbattleprepare";
    public override string Description => "Отправляет шаттл с указанными песочными часами (и всё на нём) в FTL-пространство и удерживает там до sotbattlestart.";
    public override string Help => "Использование: sotbattleprepare <ID часов>";

    public override void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        if (args.Length != 1)
        {
            shell.WriteError(Help);
            return;
        }

        if (!_sot.TryPrepare(args[0], out var error))
        {
            shell.WriteError(error);
            return;
        }

        shell.WriteLine($"Шаттл \"{args[0]}\" уходит в FTL-пространство и будет ждать там до sotbattlestart.");
    }

    public override CompletionResult GetCompletion(IConsoleShell shell, string[] args)
    {
        return args.Length == 1
            ? CompletionResult.FromHint("<ID часов>")
            : CompletionResult.Empty;
    }
}
