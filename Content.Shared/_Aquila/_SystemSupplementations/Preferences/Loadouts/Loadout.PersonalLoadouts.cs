namespace Content.Shared.Preferences.Loadouts;

public sealed partial class Loadout
{
    /// <summary>
    /// Переопределяет поведение замены старой вещи из <see cref="LoadoutPrototype.Replace"/>.
    /// null - использовать значение прототипа, true - удалять старую вещь, false - убирать её в руки или хранилище.
    /// </summary>
    [DataField]
    public bool? ReplaceOld;
}
