using Robust.Shared.Utility;

namespace Content.Shared._Lavaland.Shuttles.Components;

public sealed partial class DockingConsoleComponent
{
    /// <summary>
    /// Путь к карте шаттла, которую загружает кнопка вызова шаттла.
    /// </summary>
    [DataField]
    public ResPath ShuttlePath = new("/Maps/_CorvaxGoob/Lavaland/mining.yml");
}
