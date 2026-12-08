namespace Content.Server._Aquila.Movement.Components;

/// <summary>
/// Помечает сущность, которой система <see cref="TileMovementCvarSystem"/> выдала потайловую ходьбу по CVar.
/// При выключении CVar компонент снимается только с помеченных, поэтому врождённая потайловая ходьба
/// и выданная другими механиками не затрагивается.
/// </summary>
[RegisterComponent, Access(Other = AccessPermissions.ReadExecute)]
public sealed partial class TileMovementCvarComponent : Component
{
}
