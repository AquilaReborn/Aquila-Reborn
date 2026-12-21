using Robust.Shared.Audio;

namespace Content.Shared._Aquila.Voice.Components;

/// <summary>
/// Задаёт звук, который синтетик издаёт при успешном оживлении дефибриллятором.
/// </summary>
[RegisterComponent, Access(Other = AccessPermissions.ReadExecute)]
public sealed partial class SynthDefibReviveSoundComponent : Component
{
    /// <summary>
    /// Звук успешного оживления из мёртвого состояния в критическое.
    /// </summary>
    [DataField]
    public SoundSpecifier ReviveSound = new SoundCollectionSpecifier("SynthDefibs");
}
