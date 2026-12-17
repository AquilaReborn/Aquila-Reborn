using System.Globalization;
using Content.Server._Aquila.Power.Systems;
using Content.Server.Administration;
using Content.Server.Administration.Logs;
using Content.Server.Station.Systems;
using Content.Shared.Administration;
using Content.Shared.Database;
using Robust.Shared.Console;

namespace Content.Server._Aquila.Power.Commands;

/// <summary>
/// Запускает, продлевает или досрочно завершает блэкаут станций.
/// </summary>
[AdminCommand(AdminFlags.Fun)]
public sealed class SetBlackoutCommand : LocalizedEntityCommands
{
    [Dependency] private readonly IAdminLogManager _adminLog = default!;
    [Dependency] private readonly StationBlackoutSystem _blackout = default!;
    [Dependency] private readonly StationSystem _station = default!;

    private static readonly LocId WrongArguments = "shell-wrong-arguments-number";
    private static readonly LocId InvalidTime = "cmd-setblackout-invalid-time";
    private static readonly LocId NoStations = "cmd-setblackout-no-stations";
    private static readonly LocId Started = "cmd-setblackout-started";
    private static readonly LocId Continued = "cmd-setblackout-continued";
    private static readonly LocId Stopped = "cmd-setblackout-stopped";
    private static readonly LocId NotActive = "cmd-setblackout-not-active";
    private static readonly LocId ArgTime = "cmd-setblackout-arg-time";

    /// <summary>
    /// Имя команды.
    /// </summary>
    public override string Command => "setblackout";

    /// <summary>
    /// Запускает, продлевает или досрочно завершает блэкаут.
    /// </summary>
    public override void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        if (args.Length != 1)
        {
            shell.WriteError(Loc.GetString(WrongArguments));
            return;
        }

        if (!TryParseDuration(args[0], out var duration))
        {
            shell.WriteError(Loc.GetString(InvalidTime, ("time", args[0])));
            return;
        }

        var stations = _station.GetStations();
        if (stations.Count == 0)
        {
            shell.WriteError(Loc.GetString(NoStations));
            return;
        }

        if (duration == TimeSpan.Zero)
        {
            var stoppedAny = false;
            foreach (var station in stations)
            {
                stoppedAny |= _blackout.TryStopBlackout(station);
            }

            if (!stoppedAny)
            {
                shell.WriteError(Loc.GetString(NotActive));
                return;
            }

            shell.WriteLine(Loc.GetString(Stopped));
            _adminLog.Add(LogType.AdminCommands, LogImpact.High,
                $"{shell.Player?.Name ?? "Server"} stopped station blackout");
            return;
        }

        var continued = false;
        foreach (var station in stations)
        {
            continued |= _blackout.HasBlackout(station);
        }

        var startedAny = false;
        foreach (var station in stations)
        {
            startedAny |= _blackout.TryStartBlackout(station, duration);
        }

        if (!startedAny)
        {
            shell.WriteError(Loc.GetString(NoStations));
            return;
        }

        shell.WriteLine(Loc.GetString(continued ? Continued : Started));
        var action = continued ? "continued" : "started";
        var durationSeconds = duration.TotalSeconds.ToString("0.#", CultureInfo.InvariantCulture);
        _adminLog.Add(LogType.AdminCommands, LogImpact.High,
            $"{shell.Player?.Name ?? "Server"} {action} station blackout for {durationSeconds} seconds");
    }

    /// <summary>
    /// Возвращает подсказку для аргумента времени.
    /// </summary>
    public override CompletionResult GetCompletion(IConsoleShell shell, string[] args)
    {
        return args.Length == 1
            ? CompletionResult.FromHint(Loc.GetString(ArgTime))
            : CompletionResult.Empty;
    }

    private static bool TryParseDuration(string raw, out TimeSpan duration)
    {
        duration = default;
        var text = raw.Trim();
        if (text.Length == 0)
            return false;

        var lower = text.ToLowerInvariant();
        if (lower is "stop" or "end" or "off" or "cancel" or "clear")
            return true;

        var multiplier = 1d;
        var last = lower[^1];
        if (last is 's' or 'с')
        {
            text = text[..^1];
        }
        else if (last is 'm' or 'м')
        {
            multiplier = 60d;
            text = text[..^1];
        }
        else if (last is 'h' or 'ч')
        {
            multiplier = 3600d;
            text = text[..^1];
        }

        if (!double.TryParse(text.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var value)
            || !double.IsFinite(value)
            || value < 0)
            return false;

        var totalSeconds = value * multiplier;
        if (totalSeconds >= TimeSpan.MaxValue.TotalSeconds)
            return false;

        duration = TimeSpan.FromSeconds(totalSeconds);
        if (duration == TimeSpan.Zero && value > 0)
            return false;

        return true;
    }
}
