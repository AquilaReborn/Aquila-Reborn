// Работа выполнена Claude (Anthropic).

namespace Content.Shared._Aquila.EventContent.Atlas739.Systems;

/// <summary>
///     Общая основа системы проклятия SoT. Компоненты SotCurse и SotCurseCaster закрыты атрибутом Access на эту
///     систему: менять их поля может только она и её наследники (серверная SotCurseSystem), остальные только читают
///     (например, клиентская SotCurseVisualsSystem читает цвет).
/// </summary>
public abstract class SharedSotCurseSystem : EntitySystem;
