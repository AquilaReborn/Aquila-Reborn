// Работа выполнена Claude (Anthropic).

using System.Globalization;
using Content.Server.Administration;
using Content.Server._Aquila.EventContent.Atlas739.Systems;
using Content.Shared.Administration;
using Robust.Shared.Console;

namespace Content.Server._Aquila.EventContent.Atlas739.Commands;

/// <summary>sotroundend [секунд до рестарта]</summary>
[AdminCommand(AdminFlags.Round)]
public sealed class SotRoundEndCommand : LocalizedEntityCommands
{
    [Dependency] private readonly SotRoundSystem _sot = default!;

    public override string Command => "sotroundend";
    public override string Description =>
        "Завершает раунд. В итогах раунда выводятся все битвы и их победители (Афина или Жнецы).";
    public override string Help => "Использование: sotroundend [секунд до рестарта]";

    public override void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        if (args.Length > 1)
        {
            shell.WriteError(Help);
            return;
        }

        TimeSpan? delay = null;
        if (args.Length == 1)
        {
            if (!float.TryParse(args[0].Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var seconds)
                || seconds < 0f)
            {
                shell.WriteError($"\"{args[0]}\" - не подходит, ожидалось неотрицательное число секунд.");
                return;
            }

            delay = TimeSpan.FromSeconds(seconds);
        }

        if (!_sot.TryEndRound(delay, out var error))
        {
            shell.WriteError(error);
            return;
        }

        shell.WriteLine("Раунд завершается. Итоги битв будут показаны на экране итогов.");
    }

    public override CompletionResult GetCompletion(IConsoleShell shell, string[] args)
    {
        return args.Length == 1
            ? CompletionResult.FromHint("[секунд до рестарта]")
            : CompletionResult.Empty;
    }
}
