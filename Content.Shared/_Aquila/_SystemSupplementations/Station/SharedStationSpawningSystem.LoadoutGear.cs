namespace Content.Shared.Station;

public abstract partial class SharedStationSpawningSystem
{
    /// <summary>
    /// Удаляет выданные предметы, которые не попали ни в один слот, руку или хранилище
    /// и остались вне сущности. Так снаряжение, которое не удалось надеть, не зависает
    /// в мире после удаления владельца.
    /// </summary>
    /// <param name="owner">Сущность, на которую выдавалось снаряжение.</param>
    /// <param name="items">Предметы, созданные при выдаче снаряжения.</param>
    public void DeleteDetachedGear(EntityUid owner, List<EntityUid> items)
    {
        foreach (var item in items)
        {
            if (!Exists(item) || EntityManager.IsQueuedForDeletion(item))
                continue;

            if (_xformSystem.ContainsEntity(owner, (item, Transform(item))))
                continue;

            QueueDel(item);
        }
    }
}
