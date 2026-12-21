using Content.Shared._Aquila.Fov.Systems;

namespace Content.Server._Aquila.Fov.Systems;

/// <summary>
/// Серверная часть FOV: отдельной серверной логики нет, общие проверки выполняет <see cref="SharedFovSystem"/>.
/// </summary>
public sealed class FovSystem : SharedFovSystem;
