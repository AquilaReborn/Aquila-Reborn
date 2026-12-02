namespace Content.Shared._Aquila.Cyberware.Components;

/// <summary>
/// Имплант, который скрывает все импланты носителя от сканера имплантов,
/// включая кибернагрузку и стадию киберпсихоза.
/// </summary>
[RegisterComponent, Access(Other = AccessPermissions.ReadExecute)]
public sealed partial class ImplantConcealmentComponent : Component
{
}
