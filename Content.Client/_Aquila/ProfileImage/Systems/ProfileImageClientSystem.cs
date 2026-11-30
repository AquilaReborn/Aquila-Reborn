using Content.Client.Examine;
using Content.Client._Aquila.ProfileImage.Components;
using Content.Client._Aquila.ProfileImage.UI;
using Content.Shared._Aquila.OocNotes;
using Content.Shared._Aquila.ProfileImage.Events;
using Robust.Client.UserInterface;

namespace Content.Client._Aquila.ProfileImage.Systems;

/// <summary>
/// Запрашивает у сервера изображения профиля осматриваемых сущностей.
/// </summary>
public sealed class ProfileImageClientSystem : EntitySystem
{
    [Dependency] private readonly ExamineSystem _examine = default!;
    [Dependency] private readonly IUserInterfaceManager _ui = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<DetailsExamineOpenedEvent>(OnDetailsExamineOpened);
        SubscribeLocalEvent<OocNotesExamineOpenedEvent>(OnOocNotesExamineOpened);
        SubscribeNetworkEvent<ProfileImageResponseEvent>(OnProfileImageResponse);
    }

    private void OnDetailsExamineOpened(DetailsExamineOpenedEvent args)
    {
        _ui.GetUIController<ProfileImageUIController>().SetDetailsMode();

        if (TryComp<ClientProfileImageComponent>(args.Target, out var cached))
        {
            _examine.ShowProfileImage(args.Target, cached.Png);
            return;
        }

        RequestProfileImage(args.Target);
    }

    private void OnOocNotesExamineOpened(OocNotesExamineOpenedEvent args)
    {
        _ui.GetUIController<ProfileImageUIController>().SetOocNotesMode();

        if (TryComp<ClientProfileImageComponent>(args.Target, out var cached))
        {
            _examine.ShowOocNotesImage(args.Target, cached.OocPng);
            return;
        }

        RequestProfileImage(args.Target);
    }

    private void RequestProfileImage(EntityUid target)
    {
        if (!_examine.CanRequestExamineAquila(target))
            return;

        RaiseNetworkEvent(new RequestProfileImageEvent(GetNetEntity(target)));
    }

    private void OnProfileImageResponse(ProfileImageResponseEvent args)
    {
        if (!TryGetEntity(args.Target, out var entity))
            return;

        var comp = EnsureComp<ClientProfileImageComponent>(entity.Value);
        comp.Png = args.Png;
        comp.OocPng = args.OocPng;

        _examine.ShowProfileImage(entity.Value, args.Png);
        _examine.ShowOocNotesImage(entity.Value, args.OocPng);
    }
}
