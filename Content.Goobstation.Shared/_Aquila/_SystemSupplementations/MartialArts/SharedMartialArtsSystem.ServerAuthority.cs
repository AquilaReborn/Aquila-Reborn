namespace Content.Goobstation.Shared.MartialArts;

public abstract partial class SharedMartialArtsSystem
{
    /// <summary>
    /// Проверяет, что система работает на сервере. Комбо и эффекты боевых искусств нельзя предиктить на клиенте,
    /// иначе при высоком пинге клиентское состояние расходится с серверным.
    /// </summary>
    private bool IsServerAuthority()
    {
        return !_netManager.IsClient;
    }
}
