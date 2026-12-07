namespace Content.Client.Explosion;

public sealed partial class ExplosionOverlaySystem
{
    private void InitializeAquila()
    {
        SubscribeLocalEvent<ExplosionVisualsTexturesComponent, ComponentShutdown>(OnTexturesShutdown);
    }

    private void OnTexturesShutdown(EntityUid uid, ExplosionVisualsTexturesComponent component, ref ComponentShutdown args)
    {
        QueueDeleteLight(component);
    }

    private void QueueDeleteLight(ExplosionVisualsTexturesComponent textures)
    {
        var light = textures.LightEntity;
        textures.LightEntity = EntityUid.Invalid;

        if (TerminatingOrDeleted(light))
            return;

        QueueDel(light);
    }
}
