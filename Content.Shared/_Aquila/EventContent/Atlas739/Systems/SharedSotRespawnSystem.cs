// Работа выполнена Claude (Anthropic).

namespace Content.Shared._Aquila.EventContent.Atlas739.Systems;

/// <summary>
///     Общая основа системы платформ воскрешения SoT. Компонент SotRespawnPad закрыт атрибутом Access на эту
///     систему: менять его поля может только она и её наследники (серверная SotRespawnSystem).
/// </summary>
public abstract class SharedSotRespawnSystem : EntitySystem;
