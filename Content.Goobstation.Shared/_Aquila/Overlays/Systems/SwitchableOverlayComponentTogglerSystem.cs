using Content.Goobstation.Shared.Overlays;
using Content.Shared.Inventory;
using Content.Shared.Inventory.Events;
using Content.Shared.Item.ItemToggle;
using Content.Shared.Item.ItemToggle.Components;
using Robust.Shared.Prototypes;

namespace Content.Goobstation.Shared._Aquila.Overlays.Systems;

/// <summary>
/// Связывает <see cref="ComponentTogglerComponent"/> с переключением оверлеев зрения и экипировкой.
/// </summary>
public sealed partial class SwitchableOverlayComponentTogglerSystem : EntitySystem
{
    [Dependency] private ComponentTogglerSystem _componentTogglerSystem = default!;
    [Dependency] private InventorySystem _inventorySystem = default!;

    /// <summary>
    /// Подписывается на переключение оверлеев, экипировку, запуск и удаление компонента.
    /// </summary>
    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<ComponentTogglerComponent, SwitchableOverlayToggledEvent>(OnSwitchableOverlayToggled);
        SubscribeLocalEvent<ComponentTogglerComponent, GotEquippedEvent>(OnGotEquipped);
        SubscribeLocalEvent<ComponentTogglerComponent, GotUnequippedEvent>(OnGotUnequipped);
        SubscribeLocalEvent<ComponentTogglerComponent, ComponentStartup>(OnStartup);
        SubscribeLocalEvent<ComponentTogglerComponent, ComponentShutdown>(OnShutdown);
    }

    private void OnSwitchableOverlayToggled(EntityUid uid, ComponentTogglerComponent component, ref SwitchableOverlayToggledEvent args)
    {
        if (!TryGetSwitchableOverlay(uid, out var overlay))
            return;

        if (overlay.PulseTime > 0f)
            return;

        if (!overlay.IsEquipment)
        {
            _componentTogglerSystem.ToggleComponent(uid, args.Activated);
            return;
        }

        if (!TryGetEquippedWearer(uid, out var wearer))
            return;

        if (args.Activated)
        {
            AddComponentsIfNeeded(uid, component, wearer);
            return;
        }

        _componentTogglerSystem.ToggleComponent(uid, false);
    }

    private void OnGotEquipped(EntityUid uid, ComponentTogglerComponent component, GotEquippedEvent args)
    {
        if (!component.Parent)
            return;

        if (!TryGetSwitchableOverlay(uid, out var overlay))
            return;

        if (!overlay.IsEquipment)
            return;

        if (!overlay.IsActive)
            return;

        if (overlay.PulseTime > 0f)
            return;

        if (!TryGetEquippedWearer(uid, out var wearer))
            return;

        if (wearer != args.Equipee)
            return;

        AddComponentsIfNeeded(uid, component, wearer);
    }

    private void OnGotUnequipped(EntityUid uid, ComponentTogglerComponent component, GotUnequippedEvent args)
    {
        if (!component.Parent)
            return;

        if (!TryGetSwitchableOverlay(uid, out var overlay))
            return;

        if (!overlay.IsEquipment)
            return;

        if (!overlay.IsActive)
            return;

        if (overlay.PulseTime > 0f)
            return;

        if (component.Target == null)
            return;

        if (component.Target != args.Equipee)
            return;

        if (TerminatingOrDeleted(component.Target.Value))
            return;

        _componentTogglerSystem.ToggleComponent(uid, false);
    }

    private void OnStartup(EntityUid uid, ComponentTogglerComponent component, ComponentStartup args)
    {
        if (!component.Parent)
            return;

        if (!TryGetSwitchableOverlay(uid, out var overlay))
            return;

        if (!overlay.IsEquipment)
            return;

        if (!overlay.IsActive)
            return;

        if (overlay.PulseTime > 0f)
            return;

        if (!TryGetEquippedWearer(uid, out var wearer))
            return;

        AddComponentsIfNeeded(uid, component, wearer);
    }

    private void OnShutdown(EntityUid uid, ComponentTogglerComponent component, ref ComponentShutdown args)
    {
        if (!component.Parent)
            return;

        if (!TryGetSwitchableOverlay(uid, out var overlay))
            return;

        if (overlay.PulseTime > 0f)
            return;

        if (!overlay.IsActive)
            return;

        if (component.Target == null)
            return;

        if (TerminatingOrDeleted(component.Target.Value))
            return;

        if (overlay.IsEquipment)
        {
            if (!TryGetEquippedWearer(uid, out var wearer))
                return;

            if (component.Target != wearer)
                return;
        }

        _componentTogglerSystem.ToggleComponent(uid, false);
    }

    #region Helpers

    private void AddComponentsIfNeeded(EntityUid uid, ComponentTogglerComponent component, EntityUid wearer)
    {
        if (component.Target == wearer && AreComponentsGranted(wearer, component.Components))
            return;

        _componentTogglerSystem.ToggleComponent(uid, true);
    }

    private bool AreComponentsGranted(EntityUid target, ComponentRegistry registry)
    {
        foreach (var entry in registry.Values)
        {
            if (!EntityManager.HasComponent(target, entry.Component.GetType()))
                return false;
        }

        return true;
    }

    private bool TryGetEquippedWearer(EntityUid uid, out EntityUid wearer)
    {
        wearer = EntityUid.Invalid;

        if (!_inventorySystem.TryGetContainingSlot((uid, null, null), out var slot))
            return false;

        if ((slot.SlotFlags & ~SlotFlags.POCKET) == 0)
            return false;

        var parent = Transform(uid).ParentUid;
        if (!parent.IsValid())
            return false;

        if (!_inventorySystem.TryGetSlotContainer(parent, slot.Name, out var container, out _))
            return false;

        if (!container.Contains(uid))
            return false;

        wearer = parent;
        return true;
    }

    private bool TryGetSwitchableOverlay(EntityUid uid, out SwitchableVisionOverlayComponent overlay)
    {
        foreach (var component in EntityManager.GetComponents(uid))
        {
            if (component is SwitchableVisionOverlayComponent switchable)
            {
                overlay = switchable;
                return true;
            }
        }

        overlay = default!;
        return false;
    }

    #endregion
}
