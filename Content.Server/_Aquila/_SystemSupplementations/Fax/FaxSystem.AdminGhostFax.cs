using Content.Server._CorvaxGoob.Photo;
using Content.Shared.Fax.Components;
using Content.Shared.Ghost;
using Content.Shared.Paper;
using Content.Shared.Storage;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;

namespace Content.Server.Fax;

public sealed partial class FaxSystem
{
    private static readonly EntProtoId CentcomFax = "FaxMachineCentcom";

    /// <summary>
    ///     Создаёт бумагу по образцу факса: содержимое, штампы, фото, имя и метку.
    /// </summary>
    private EntityUid SpawnPrintout(FaxPrintout printout, MapCoordinates coordinates, EntProtoId fallbackPaper)
    {
        var prototype = string.IsNullOrEmpty(printout.PrototypeId.Id) ? fallbackPaper.Id : printout.PrototypeId.Id;
        var printed = Spawn(prototype, coordinates);

        if (TryComp<PaperComponent>(printed, out var paper))
        {
            _paperSystem.SetContent((printed, paper), printout.Content);

            if (printout.StampState != null)
            {
                foreach (var stamp in printout.StampedBy)
                    _paperSystem.TryStamp((printed, paper), stamp, printout.StampState);
            }

            paper.EditingDisabled = printout.Locked;
        }
        else if (printout.EntityUid.HasValue && TryComp<PhotoCardComponent>(printout.EntityUid, out var photo))
            EnsureComp<PhotoCardComponent>(printed).ImageData = photo.ImageData;

        _metaData.SetEntityName(printed, printout.Name);

        if (printout.Label is { } label)
            _labelSystem.Label(printed, label);

        return printed;
    }

    /// <summary>
    ///     Дублирует бумагу входящего факса в сумку каждому активному админ-призраку.
    /// </summary>
    private void DuplicatePrintoutToAdminGhosts(FaxPrintout printout, EntProtoId fallbackPaper)
    {
        foreach (var admin in _adminManager.ActiveAdmins)
        {
            if (admin.AttachedEntity is not { } entity || !HasComp<GhostComponent>(entity))
                continue;

            if (!_inventory.TryGetSlotEntity(entity, "back", out var bag))
                continue;

            if (!TryComp<StorageComponent>(bag, out var storage))
                continue;

            var printed = SpawnPrintout(printout, _transform.GetMapCoordinates(entity), fallbackPaper);
            if (!_storage.Insert(bag.Value, printed, out _, storageComp: storage, playSound: false))
                QueueDel(printed);
        }
    }
}
