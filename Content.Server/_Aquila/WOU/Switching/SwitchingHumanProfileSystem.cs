using Content.Server.Humanoid;
using Content.Shared._Aquila.WOU.Switching;
using Content.Shared.DetailExaminable;
using Content.Shared.Humanoid;
using Content.Shared.Inventory;
using Content.Shared.Station;
using Robust.Shared.GameObjects;

namespace Content.Server._Aquila.WOU.Switching;

public sealed class SwitchingHumanProfileSystem : EntitySystem
{
    [Dependency] private readonly HumanoidAppearanceSystem _humanoid = default!;
    [Dependency] private readonly MetaDataSystem _meta = default!;
    [Dependency] private readonly InventorySystem _inventory = default!;
    [Dependency] private readonly SharedTransformSystem _transform = default!;
    [Dependency] private readonly SharedStationSpawningSystem _stationSpawning = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<SwitchingHumanProfileComponent, MapInitEvent>(OnMapInit);
    }

    private void OnMapInit(EntityUid uid, SwitchingHumanProfileComponent comp, MapInitEvent args)
    {
        if (!TryComp<HumanoidAppearanceComponent>(uid, out var humanoid))
            return;

        _humanoid.LoadProfile(uid, comp.Profile, humanoid);

        if (!string.IsNullOrEmpty(comp.Profile.Name))
            _meta.SetEntityName(uid, comp.Profile.Name);

        if (!string.IsNullOrEmpty(comp.Profile.FlavorText))
        {
            var detail = EnsureComp<DetailExaminableComponent>(uid);
            detail.Content = comp.Profile.FlavorText;
        }

        var coords = _transform.GetMapCoordinates(uid);
        var spawnedItems = new List<EntityUid>();

        foreach (var (slot, proto) in comp.Gear)
        {
            var item = Spawn(proto, coords);
            spawnedItems.Add(item);

            if (!_inventory.TryEquip(uid, item, slot, silent: true, force: true))
                QueueDel(item);
        }

        _stationSpawning.DeleteDetachedGear(uid, spawnedItems);
    }
}