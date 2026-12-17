namespace Content.Goobstation.Shared.ModSuits.Components;

public sealed partial class ModModuleComponent
{
    /// <summary>
    /// Разрешает устанавливать несколько одинаковых модулей в один модсьют.
    /// </summary>
    [DataField]
    public bool AllowMultiple;
}
