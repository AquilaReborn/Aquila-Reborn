namespace Content.Client._Aquila.StationRadio.Components;

/// <summary>
/// Поправка громкости музыки радиоведущего для локального игрока.
/// </summary>
[RegisterComponent]
public sealed partial class RadioMusicVolumeComponent : Component
{
    /// <summary>
    /// Поправка громкости в дБ, прибавляемая к базовой громкости музыкальных потоков радио.
    /// </summary>
    [ViewVariables]
    public float VolumeOffset;
}
