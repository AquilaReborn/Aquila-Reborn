using Robust.Shared.Prototypes;

namespace Content.Shared._Aquila.Cyberware.Prototypes;

/// <summary>
/// Набор имплантов, которые сканер имплантов не опознаёт при быстром сканировании.
/// </summary>
[Prototype]
public sealed partial class ImplantConcealmentPrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    /// <summary>
    /// Импланты, которые быстрый скан не опознаёт.
    /// Наследники этих прототипов тоже считаются неопознаваемыми.
    /// </summary>
    [DataField]
    public List<EntProtoId> Concealed = new();

    /// <summary>
    /// Считаются ли клинки богомола скрытыми. Скрытые клинки опознаёт только глубокий скан.
    /// </summary>
    [DataField]
    public bool ConcealMantisBlades = true;
}
