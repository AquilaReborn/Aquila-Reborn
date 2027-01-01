using Content.Shared.Hands.EntitySystems;
using Content.Shared.Inventory;
using Content.Shared.Preferences.Loadouts;
using Content.Shared.Roles;
using Content.Shared.Storage;
using Content.Shared.Storage.EntitySystems;
using Robust.Shared.Prototypes;

namespace Content.Shared._Aquila.PersonalLoadouts;

/// <summary>
/// Выдаёт личные вещи из лоадаута. Личная вещь занимает слот, а старая вещь удаляется,
/// если выбрано удаление, иначе убирается в рюкзак или руки, а не падает на пол.
/// Вещь с содержимым не удаляется. Если игрок не переопределил поведение в профиле,
/// значение по умолчанию берётся из <see cref="LoadoutPrototype.Replace"/>.
/// Вещи из зависимых слотов (карманы, ID) после замены возвращаются на место.
/// </summary>
public sealed class PersonalLoadoutSystem : EntitySystem
{
    /// <summary>
    /// Группа лоадаутов, в которой лежат личные вещи.
    /// </summary>
    public static readonly ProtoId<LoadoutGroupPrototype> Group = "Inventory";

    private const string BackSlot = "back";

    [Dependency] private readonly IPrototypeManager _prototype = default!;
    [Dependency] private readonly InventorySystem _inventory = default!;
    [Dependency] private readonly SharedHandsSystem _hands = default!;
    [Dependency] private readonly SharedStorageSystem _storage = default!;

    /// <summary>
    /// Выдаёт сущности все выбранные личные вещи из лоадаута роли.
    /// </summary>
    public void EquipPersonalLoadouts(EntityUid uid, RoleLoadout loadout)
    {
        if (!loadout.SelectedLoadouts.TryGetValue(Group, out var selected))
            return;

        foreach (var item in selected)
        {
            if (!_prototype.Resolve(item.Prototype, out var proto))
                continue;

            var replace = item.ReplaceOld ?? proto.Replace;

            if (_prototype.Resolve(proto.StartingGear, out var startingGear))
                Equip(uid, proto.ID, startingGear, replace);

            Equip(uid, proto.ID, proto, replace);
        }
    }

    private void Equip(EntityUid uid, string loadoutId, IEquipmentLoadout gear, bool replace)
    {
        var coords = Transform(uid).Coordinates;

        foreach (var (slot, protoId) in gear.Equipment)
        {
            EquipToSlot(uid, loadoutId, slot, SpawnAttachedTo(protoId, coords), replace);
        }

        foreach (var protoId in gear.Inhand)
        {
            var spawned = SpawnAttachedTo(protoId, coords);
            if (!_hands.TryPickupAnyHand(uid, spawned, checkActionBlocker: false, animate: false))
                Stash(uid, spawned);
        }

        foreach (var (slot, protoIds) in gear.Storage)
        {
            foreach (var protoId in protoIds)
            {
                var spawned = SpawnAttachedTo(protoId, coords);
                if (!_inventory.TryGetSlotEntity(uid, slot, out var slotEntity)
                    || !HasComp<StorageComponent>(slotEntity))
                {
                    Log.Error($"Personal loadout {loadoutId}: slot '{slot}' of {ToPrettyString(uid)} has no storage for {ToPrettyString(spawned)}");
                    Stash(uid, spawned);
                    continue;
                }

                if (!TryInsertIntoSlotStorage(uid, slot, spawned))
                    Stash(uid, spawned);
            }
        }
    }

    private void EquipToSlot(EntityUid uid, string loadoutId, string slot, EntityUid item, bool replace)
    {
        if (!_inventory.TryGetSlot(uid, slot, out var slotDefinition))
        {
            Log.Error($"Personal loadout {loadoutId}: {ToPrettyString(uid)} has no slot '{slot}' for {ToPrettyString(item)}");
            Stash(uid, item);
            return;
        }

        if (!_inventory.CanEquip(uid, uid, item, slot, out var reason, slotDefinition, assumeEmpty: true))
        {
            Log.Error($"Personal loadout {loadoutId}: {ToPrettyString(item)} cannot be equipped into slot '{slot}' of {ToPrettyString(uid)}: {Loc.GetString(reason)}");
            Stash(uid, item);
            return;
        }

        if (!_inventory.TryGetSlotEntity(uid, slot, out _))
        {
            if (!_inventory.TryEquip(uid, item, slot, silent: true, force: true))
                Stash(uid, item);

            return;
        }

        var dependents = GetDependentItems(uid, slot);

        if (!_inventory.TryUnequip(uid, slot, out var old, silent: true, force: true))
        {
            RestoreDependents(uid, dependents);
            Stash(uid, item);
            return;
        }

        if (!_inventory.TryEquip(uid, item, slot, silent: true, force: true))
        {
            _inventory.TryEquip(uid, old.Value, slot, silent: true, force: true);
            RestoreDependents(uid, dependents);
            Stash(uid, item);
            return;
        }

        RestoreDependents(uid, dependents);
        ReplaceOldItem(uid, old.Value, replace);
    }

    private List<(string Slot, EntityUid Item)> GetDependentItems(EntityUid uid, string slot)
    {
        var dependents = new List<(string Slot, EntityUid Item)>();

        if (_inventory.TryGetSlots(uid, out var slots))
            CollectDependentItems(uid, slot, slots, dependents, new HashSet<string>());

        return dependents;
    }

    private void CollectDependentItems(EntityUid uid, string parent, SlotDefinition[] slots, List<(string Slot, EntityUid Item)> dependents, HashSet<string> visited)
    {
        foreach (var definition in slots)
        {
            if (definition.DependsOn != parent || !visited.Add(definition.Name))
                continue;

            if (_inventory.TryGetSlotEntity(uid, definition.Name, out var dependent))
                dependents.Add((definition.Name, dependent.Value));

            CollectDependentItems(uid, definition.Name, slots, dependents, visited);
        }
    }

    private void RestoreDependents(EntityUid uid, List<(string Slot, EntityUid Item)> dependents)
    {
        foreach (var (slot, item) in dependents)
        {
            if (_inventory.TryGetSlotEntity(uid, slot, out var current))
            {
                if (current != item)
                    Stash(uid, item);

                continue;
            }

            if (!_inventory.TryEquip(uid, item, slot, silent: true, force: true))
                Stash(uid, item);
        }
    }

    private bool TryInsertIntoSlotStorage(EntityUid uid, string slot, EntityUid item)
    {
        return _inventory.TryGetSlotEntity(uid, slot, out var slotEntity)
               && TryComp<StorageComponent>(slotEntity, out var storage)
               && _storage.Insert(slotEntity.Value, item, out _, storageComp: storage, playSound: false);
    }

    private void ReplaceOldItem(EntityUid uid, EntityUid item, bool replace)
    {
        if (!replace || Transform(item).ChildCount > 0)
        {
            Stash(uid, item);
            return;
        }

        QueueDel(item);
    }

    private void Stash(EntityUid uid, EntityUid item)
    {
        if (TryInsertIntoSlotStorage(uid, BackSlot, item))
            return;

        _hands.TryPickupAnyHand(uid, item, checkActionBlocker: false, animate: false);
    }
}
