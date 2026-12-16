using Content.Server._Aquila.PrivateVisibility.Components;
using Content.Server._Aquila.Psychosis;
using Content.Server.Chat.Systems;
using Content.Server.Silicons.StationAi;
using Content.Server.SurveillanceCamera;
using Content.Shared.Eye;
using Content.Shared.Speech;
using Content.Shared.Speech.Components;
using Robust.Server.GameObjects;
using Robust.Server.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Player;

namespace Content.Server._Aquila.PrivateVisibility.Systems;

/// <summary>
/// Делает сущность видимой и слышимой только для указанных
/// игроков.
/// </summary>
public sealed class PrivateVisibilitySystem : EntitySystem
{
    [Dependency] private readonly VisibilitySystem _visibility = default!;

    /// <summary>
    /// Подписывает систему на события видимости, чата и слушания.
    /// </summary>
    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<ExpandPvsEvent>(OnExpandPvs);
        SubscribeLocalEvent<ActiveListenerComponent, ListenAttemptEvent>(OnListenAttempt);
        SubscribeLocalEvent<ExpandICChatRecipientsEvent>(
            OnExpandRecipients,
            after:
            [
                typeof(StationAiSystem),
                typeof(SurveillanceCameraMicrophoneSystem),
                typeof(ImaginaryFriendSystem),
            ]);
        SubscribeLocalEvent<PrivateVisibilityComponent, ComponentShutdown>(OnShutdown);
    }

    /// <summary>
    /// Задаёт список игроков, которые могут видеть и слышать
    /// сущность.
    /// </summary>
    /// <param name="uid">Сущность, которую нужно ограничить.</param>
    /// <param name="viewers">Игроки, которым разрешено видеть и слышать
    /// сущность.</param>
    /// <returns><see langword="true"/>, если ограничение удалось установить.</returns>
    public bool SetViewers(EntityUid uid, IEnumerable<NetUserId> viewers)
    {
        if (TerminatingOrDeleted(uid))
            return false;

        var newViewers = new HashSet<NetUserId>(viewers);
        if (newViewers.Count == 0)
            return false;

        if (!TryComp<PrivateVisibilityComponent>(uid, out var privateVisibility))
        {
            privateVisibility = EnsureComp<PrivateVisibilityComponent>(uid);
            if (TryComp<VisibilityComponent>(uid, out var visibility))
            {
                privateVisibility.HadVisibility = true;
                privateVisibility.PreviousLayer = visibility.Layer;
            }
            else
            {
                privateVisibility.HadVisibility = false;
                privateVisibility.PreviousLayer = (ushort) VisibilityFlags.Normal;
            }
        }

        privateVisibility.Viewers.Clear();
        foreach (var viewer in newViewers)
        {
            privateVisibility.Viewers.Add(viewer);
        }

        _visibility.SetLayer(
            (uid, CompOrNull<VisibilityComponent>(uid)),
            (ushort) VisibilityFlags.PrivateEntity,
            refresh: true);
        return true;
    }

    /// <summary>
    /// Снимает ограничение видимости и слышимости с сущности.
    /// </summary>
    /// <param name="uid">Сущность, с которой нужно снять ограничение.</param>
    /// <returns><see langword="true"/>, если ограничение было снято.</returns>
    public bool ClearViewers(EntityUid uid)
    {
        if (!HasComp<PrivateVisibilityComponent>(uid))
            return false;

        RemComp<PrivateVisibilityComponent>(uid);
        return true;
    }

    /// <summary>
    /// Проверяет, может ли игрок слышать речь сущности.
    /// </summary>
    /// <param name="source">Сущность, которая говорит.</param>
    /// <param name="listener">Сессия слушателя.</param>
    /// <returns><see langword="true"/>, если игрок может слышать сущность.</returns>
    public bool CanHear(EntityUid source, ICommonSession listener)
    {
        return !TryComp<PrivateVisibilityComponent>(source, out var privateVisibility)
            || privateVisibility.Viewers.Contains(listener.UserId);
    }

    private void OnShutdown(Entity<PrivateVisibilityComponent> ent, ref ComponentShutdown args)
    {
        if (TerminatingOrDeleted(ent))
            return;

        if (!TryComp<VisibilityComponent>(ent.Owner, out var visibility))
            return;

        if (ent.Comp.HadVisibility)
        {
            _visibility.SetLayer((ent.Owner, visibility), ent.Comp.PreviousLayer, refresh: true);
            return;
        }

        _visibility.SetLayer((ent.Owner, visibility), (ushort) VisibilityFlags.Normal, refresh: true);
        RemComp<VisibilityComponent>(ent.Owner);
    }

    private void OnExpandPvs(ref ExpandPvsEvent args)
    {
        if (args.Session.AttachedEntity is not { } attached || TerminatingOrDeleted(attached))
            return;

        var mapId = Transform(attached).MapID;
        var query = EntityQueryEnumerator<PrivateVisibilityComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out var privateVisibility, out var xform))
        {
            if (!privateVisibility.Viewers.Contains(args.Session.UserId))
                continue;

            if (xform.MapID != mapId)
                continue;

            args.RecursiveEntities ??= new List<EntityUid>();
            args.RecursiveEntities.Add(uid);
            args.VisMask |= (int) VisibilityFlags.PrivateEntity;
        }
    }

    private void OnListenAttempt(EntityUid uid, ActiveListenerComponent component, ListenAttemptEvent args)
    {
        if (HasComp<PrivateVisibilityComponent>(args.Source))
            args.Cancel();
    }

    private void OnExpandRecipients(ExpandICChatRecipientsEvent ev)
    {
        if (!TryComp<PrivateVisibilityComponent>(ev.Source, out var privateVisibility))
            return;

        var remove = new List<ICommonSession>();
        foreach (var session in ev.Recipients.Keys)
        {
            if (!privateVisibility.Viewers.Contains(session.UserId))
                remove.Add(session);
        }

        foreach (var session in remove)
        {
            ev.Recipients.Remove(session);
        }
    }
}
