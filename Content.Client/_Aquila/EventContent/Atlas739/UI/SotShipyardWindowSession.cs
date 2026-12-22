using Robust.Client.UserInterface.Controls;

namespace Content.Client._Aquila.EventContent.Atlas739.UI;

/// <summary>
///     Состояние одного открытого окна верфи: выбранные ID, раскрытые меню и подписка на закрытие окна.
/// </summary>
public sealed class SotShipyardWindowSession
{
    /// <summary>Выбранные ID кораблей для покупки по ID прототипа корабля.</summary>
    public readonly Dictionary<string, string> ChosenShipIds = new();

    /// <summary>Ключи раскрытых меню кораблей каталога и купленных кораблей.</summary>
    public readonly HashSet<string> Expanded = new();

    /// <summary>Меню текущего содержимого окна по ключам кораблей.</summary>
    public readonly Dictionary<string, Collapsible> Collapsibles = new();

    /// <summary>Обработчик закрытия окна, нужный для отписки от события.</summary>
    public Action? CloseHandler;
}
