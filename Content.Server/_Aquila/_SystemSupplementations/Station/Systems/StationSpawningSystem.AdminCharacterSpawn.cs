using Content.Shared.CCVar;
using Content.Shared.DetailExaminable;
using Content.Shared.Humanoid;
using Content.Shared.Humanoid.Prototypes;
using Content.Shared.Preferences;
using Content.Shared.Roles;
using Robust.Shared.Map;

namespace Content.Server.Station.Systems;

public sealed partial class StationSpawningSystem
{
    /// <summary>
    /// Создаёт гуманоидное тело для указанного профиля и применяет пресет внешности.
    /// </summary>
    /// <param name="coordinates">Координаты для спавна тела.</param>
    /// <param name="profile">Профиль, применяемый к телу.</param>
    /// <param name="preset">Пресет внешности, если он указан.</param>
    /// <returns>Заспавненное тело.</returns>
    public EntityUid SpawnAdminCharacterBody(EntityCoordinates coordinates, HumanoidCharacterProfile profile,
        HumanoidProfilePrototype? preset)
    {
        if (!_prototypeManager.TryIndex<SpeciesPrototype>(profile.Species, out var species))
            throw new ArgumentException($"Invalid species prototype was used: {profile.Species}");

        var uid = SpawnAttachedTo(species.Prototype, coordinates);
        ApplyAdminPresetLayers(uid, preset);

        _humanoidSystem.LoadProfile(uid, profile);
        _metaSystem.SetEntityName(uid, profile.Name);

        if (profile.FlavorText != "" && _configurationManager.GetCVar(CCVars.FlavorText))
            AddComp<DetailExaminableComponent>(uid).Content = profile.FlavorText;

        _oocNotes.SetNotes(uid, profile.OocNotes, profile.OocImage != null);
        ApplyProfileImage(uid, profile.ProfileImage, profile.OocImage);
        return uid;
    }

    /// <summary>
    /// Экипирует стандартное стартовое снаряжение на теле, заспавненном администратором, и завершает его спавн.
    /// </summary>
    /// <param name="uid">Тело, которое нужно экипировать.</param>
    /// <param name="gear">Стартовое снаряжение, если оно задано.</param>
    /// <param name="profile">Профиль, из которого берётся набор снаряжения.</param>
    public void EquipAdminCharacterGear(EntityUid uid, StartingGearPrototype? gear, HumanoidCharacterProfile profile)
    {
        if (gear != null)
        {
            EquipAdminCharacterSpawnLoadout(uid, gear, profile, _actors.GetSession(uid));
            EquipStartingGear(uid, gear, raiseEvent: false);
        }

        var gearEquippedEv = new StartingGearEquippedEvent(uid);
        RaiseLocalEvent(uid, ref gearEquippedEv);
        _identity.QueueIdentityUpdate(uid);
    }

    private void ApplyAdminPresetLayers(EntityUid uid, HumanoidProfilePrototype? preset)
    {
        if (preset == null || !TryComp<HumanoidAppearanceComponent>(uid, out var appearance))
            return;

        foreach (var (layer, info) in preset.CustomBaseLayers)
            appearance.CustomBaseLayers[layer] = info;
    }
}
