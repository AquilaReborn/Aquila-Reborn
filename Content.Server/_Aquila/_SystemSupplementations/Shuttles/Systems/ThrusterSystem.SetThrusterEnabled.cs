using Content.Server.Shuttles.Components;

namespace Content.Server.Shuttles.Systems;

public sealed partial class ThrusterSystem
{
    /// <summary>
    /// Задаёт общий флаг включения двигателя и сразу применяет его к тяге.
    /// </summary>
    public void SetThrusterEnabled(EntityUid uid, ThrusterComponent component, bool enabled, TransformComponent? xform = null)
    {
        if (component.Enabled == enabled)
            return;

        component.Enabled = enabled;
        Dirty(uid, component);

        if (!enabled)
        {
            DisableThruster(uid, component, xform);
            return;
        }

        if (CanEnable(uid, component))
            EnableThruster(uid, component, xform);
    }
}
