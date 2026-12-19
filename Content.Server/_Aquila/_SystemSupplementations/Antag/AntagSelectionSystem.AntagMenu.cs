using Content.Server.Antag.Components;
using Content.Server.GameTicking.Rules.Components;
using Content.Shared.GameTicking.Components;
using Content.Shared.Mind;
using Content.Shared.Players;
using Content.Shared.Roles;
using Content.Shared.Roles.Components;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;

namespace Content.Server.Antag;

public sealed partial class AntagSelectionSystem
{
    private const int RankRuleMatch = 0;
    private const int RankPrefRole = 1;
    private const int RankFallbackRole = 2;
    private const int RankPickedMindRole = 3;
    private const int RankGhostMindRole = 4;
    private const int RankNoMatch = int.MaxValue;

    /// <summary>
    /// Выдаёт игроку роль антагониста через уже запущенное правило, а если подходящего правила нет - запускает его из прототипа.
    /// </summary>
    /// <param name="session">Сессия игрока.</param>
    /// <param name="antag">Прототип антагониста.</param>
    /// <returns>True, если роль выдана.</returns>
    public bool TryForceMakeAntag(ICommonSession session, ProtoId<AntagPrototype> antag)
    {
        if (TryForceMakeAntagFromActiveRule(session, antag))
            return true;

        return TryForceMakeAntagFromRulePrototype(session, antag);
    }

    /// <summary>
    /// Оставляет только тех антагонистов, для которых хотя бы в одном прототипе правила есть подходящее определение.
    /// </summary>
    /// <param name="candidates">Антагонисты, среди которых идёт поиск.</param>
    /// <returns>Антагонисты, которых можно выдать через правило.</returns>
    public HashSet<ProtoId<AntagPrototype>> FilterGrantableAntags(IReadOnlySet<ProtoId<AntagPrototype>> candidates)
    {
        var grantable = new HashSet<ProtoId<AntagPrototype>>();
        if (candidates.Count == 0)
            return grantable;

        foreach (var prototype in ProtoMan.EnumeratePrototypes<EntityPrototype>())
        {
            if (!prototype.TryComp<AntagSelectionComponent>(out var selection, Factory))
                continue;

            foreach (var antag in candidates)
            {
                if (grantable.Contains(antag))
                    continue;

                if (TryFindBestAntagDefinition(prototype.ID, selection, antag, out _, out _))
                    grantable.Add(antag);
            }

            if (grantable.Count == candidates.Count)
                break;
        }

        return grantable;
    }

    private bool TryForceMakeAntagFromActiveRule(ICommonSession session, ProtoId<AntagPrototype> antag)
    {
        Entity<AntagSelectionComponent>? bestRule = null;
        AntagSelectionDefinition bestDefinition = default;
        var bestRank = RankNoMatch;

        var query = EntityQueryEnumerator<AntagSelectionComponent>();
        while (query.MoveNext(out var rule, out var selection))
        {
            if (!HasComp<ActiveGameRuleComponent>(rule))
                continue;

            if (MetaData(rule).EntityPrototype?.ID is not { } ruleId
                || !TryFindBestAntagDefinition(ruleId, selection, antag, out var definition, out var rank)
                || rank >= RankGhostMindRole
                || rank >= bestRank)
            {
                continue;
            }

            bestRank = rank;
            bestRule = new Entity<AntagSelectionComponent>(rule, selection);
            bestDefinition = definition;
        }

        if (bestRule is not { } match)
            return false;

        MakeAntag(match, session, bestDefinition, ignoreSpawner: true);
        return true;
    }

    private bool TryForceMakeAntagFromRulePrototype(ICommonSession session, ProtoId<AntagPrototype> antag)
    {
        string? bestRuleId = null;
        var bestRank = RankNoMatch;

        foreach (var prototype in ProtoMan.EnumeratePrototypes<EntityPrototype>())
        {
            if (!prototype.TryComp<AntagSelectionComponent>(out var selection, Factory)
                || !TryFindBestAntagDefinition(prototype.ID, selection, antag, out _, out var rank)
                || rank >= bestRank)
            {
                continue;
            }

            bestRank = rank;
            bestRuleId = prototype.ID;
        }

        if (bestRuleId == null)
            return false;

        return TryStartRuleAndMakeAntag(bestRuleId, session, antag);
    }

    private bool TryStartRuleAndMakeAntag(string rulePrototype, ICommonSession session, ProtoId<AntagPrototype> antag)
    {
        var rule = GameTicker.AddGameRule(rulePrototype);
        if (!TryComp<AntagSelectionComponent>(rule, out var selection)
            || !TryFindBestAntagDefinition(rulePrototype, selection, antag, out var definition, out _))
        {
            QueueDel(rule);
            return false;
        }

        selection.AssignmentComplete = true;
        RemComp<LoadMapRuleComponent>(rule);
        EnsureComp<DelayedStartRuleComponent>(rule);
        GameTicker.StartGameRule(rule);

        MakeAntag((rule, selection), session, definition, ignoreSpawner: true);

        if (!HasAntagRole(session.GetMind(), antag))
        {
            QueueDel(rule);
            return false;
        }

        return true;
    }

    private bool TryFindBestAntagDefinition(
        string ruleId,
        AntagSelectionComponent selection,
        ProtoId<AntagPrototype> antag,
        out AntagSelectionDefinition definition,
        out int bestRank)
    {
        definition = default;
        bestRank = RankNoMatch;

        foreach (var candidate in selection.Definitions)
        {
            var rank = GetAntagMatchRank(ruleId, candidate, antag);
            if (rank >= bestRank)
                continue;

            bestRank = rank;
            definition = candidate;
        }

        return bestRank != RankNoMatch;
    }

    private int GetAntagMatchRank(string ruleId, AntagSelectionDefinition definition, ProtoId<AntagPrototype> antag)
    {
        if (ruleId == antag.Id)
            return RankRuleMatch;

        if (definition.PrefRoles.Contains(antag))
            return RankPrefRole;

        if (definition.FallbackRoles.Contains(antag))
            return RankFallbackRole;

        if (!HasAntagMindRole(definition, antag))
            return RankNoMatch;

        return definition.PickPlayer ? RankPickedMindRole : RankGhostMindRole;
    }

    private bool HasAntagRole(EntityUid? mindId, ProtoId<AntagPrototype> antag)
    {
        if (mindId is not { } mind
            || !TryComp<MindComponent>(mind, out var mindComp)
            || mindComp.MindRoleContainer == null)
        {
            return false;
        }

        foreach (var roleEntity in mindComp.MindRoleContainer.ContainedEntities)
        {
            if (TryComp<MindRoleComponent>(roleEntity, out var role)
                && role.AntagPrototype is { } roleAntag
                && roleAntag == antag)
            {
                return true;
            }
        }

        return false;
    }

    private bool HasAntagMindRole(AntagSelectionDefinition definition, ProtoId<AntagPrototype> antag)
    {
        if (definition.MindRoles == null)
            return false;

        foreach (var roleId in definition.MindRoles)
        {
            if (!ProtoMan.TryIndex<EntityPrototype>(roleId, out var rolePrototype)
                || !rolePrototype.TryComp<MindRoleComponent>(out var role, Factory))
            {
                continue;
            }

            if (role.AntagPrototype is { } roleAntag && roleAntag == antag)
                return true;
        }

        return false;
    }
}
