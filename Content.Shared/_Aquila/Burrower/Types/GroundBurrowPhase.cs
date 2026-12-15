namespace Content.Shared._Aquila.Burrower.Types;

/// <summary>
/// Фаза зарывания существа в землю.
/// </summary>
public enum GroundBurrowPhase : byte
{
    /// <summary>
    /// Существо на поверхности и не участвует в зарывании.
    /// </summary>
    Idle,

    /// <summary>
    /// Существо зарывается в землю.
    /// </summary>
    Burrowing,

    /// <summary>
    /// Существо находится под землёй.
    /// </summary>
    Burrowed,

    /// <summary>
    /// Существо выныривает из земли.
    /// </summary>
    Emerging,
}
