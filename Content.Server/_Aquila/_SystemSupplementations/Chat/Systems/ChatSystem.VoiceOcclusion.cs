using Content.Server._Aquila.VoiceOcclusion;

namespace Content.Server.Chat.Systems;

public sealed partial class ChatSystem
{
    [Dependency] private readonly VoiceOcclusionSystem _voiceOcclusion = default!;
}
