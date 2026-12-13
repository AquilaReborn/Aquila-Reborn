using Content.Shared._Aquila.Administration.AntagMenu.Components;
using Content.Shared.Objectives.Components;

namespace Content.Shared._Aquila.Administration.AntagMenu.Systems;

/// <summary>
/// Отдаёт прогресс кастомным целям администратора: цель выполнена или нет.
/// </summary>
public sealed class CustomObjectiveSystem : EntitySystem
{
    /// <inheritdoc/>
    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<CustomObjectiveComponent, ObjectiveGetProgressEvent>(OnGetProgress);
    }

    /// <summary>
    /// Отмечает кастомную цель выполненной или невыполненной.
    /// </summary>
    /// <param name="uid">Сущность цели.</param>
    /// <param name="completed">Выполнена ли цель.</param>
    /// <param name="comp">Компонент кастомной цели.</param>
    public void SetCompleted(EntityUid uid, bool completed, CustomObjectiveComponent? comp = null)
    {
        if (!Resolve(uid, ref comp))
            return;

        comp.Completed = completed;
    }

    private void OnGetProgress(Entity<CustomObjectiveComponent> ent, ref ObjectiveGetProgressEvent args)
    {
        args.Progress = ent.Comp.Completed ? 1f : 0f;
    }
}
