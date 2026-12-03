using Content.Client.Crayon;
using Content.Goobstation.Shared.Enchanting.Components;
using Content.Shared._CorvaxGoob.CustomShader;
using Content.Shared.Crayon;
using Robust.Client.GameObjects;
using Robust.Client.Graphics;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;

namespace Content.Client._CorvaxGoob.CustomShader;

public sealed class CustomShaderSystem : EntitySystem
{
    [Dependency] private readonly IPrototypeManager _prototype = default!;
    [Dependency] private readonly ILogManager _logManager = default!;
    [Dependency] private readonly SpriteSystem _sprite = default!; // Aquila Change

    private const string PostShaderId = "CustomShader"; // Aquila Change

    private ISawmill _sawmill = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<CustomShaderComponent, ComponentStartup>(OnComponentStartup); // Aquila Change
        SubscribeLocalEvent<CustomShaderComponent, ComponentShutdown>(OnComponentShutdown);

        SubscribeLocalEvent<CustomShaderComponent, AfterAutoHandleStateEvent>(OnHandleState);

        _sawmill = _logManager.GetSawmill("customshader");
    }

    private void OnHandleState(Entity<CustomShaderComponent> entity, ref AfterAutoHandleStateEvent args)
    {
        if (entity.Comp.Shader is null)
            return;

        ApplyShader(entity, entity.Comp.Shader);
    }

    // Aquila Change start
    private void OnComponentStartup(Entity<CustomShaderComponent> entity, ref ComponentStartup ev)
    {
        if (entity.Comp.Shader is null)
            return;

        ApplyShader(entity, entity.Comp.Shader);
    }
    // Aquila Change end

    // Aquila Change start
    private void OnComponentShutdown(Entity<CustomShaderComponent> entity, ref ComponentShutdown ev)
    {
        if (!TerminatingOrDeleted(entity.Owner))
            RemoveShader(entity);
    }
    // Aquila Change end

    private void ApplyShader(EntityUid entity, string shaderId)
    {
        if (!_prototype.TryIndex<ShaderPrototype>(shaderId, out var shaderPrototype))
        {
            _sawmill.Error("Invalid custom shader prototype id " + shaderId);
            return;
        }

        // Aquila Change start
        if (!TryComp<SpriteComponent>(entity, out var sprite)
            || sprite.LifeStage < ComponentLifeStage.Initialized)
        {
            return;
        }

        _sprite.SetPostShader((entity, sprite),
            new SpriteComponent.PostShaderArgs(PostShaderId, shaderPrototype.InstanceUnique()));
        // Aquila Change end
    }

    // Aquila Change start
    private void RemoveShader(EntityUid entity)
    {
        if (TryComp<SpriteComponent>(entity, out var sprite))
            _sprite.RemovePostShader((entity, sprite), PostShaderId);
    }
    // Aquila Change end
}
