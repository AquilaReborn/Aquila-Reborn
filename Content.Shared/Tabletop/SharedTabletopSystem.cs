// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using Content.Shared.ActionBlocker;
using Content.Shared.Hands.Components;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Interaction;
using Content.Shared.Tabletop.Components;
using Content.Shared.Tabletop.Events;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Serialization;
using Robust.Shared.Serialization.TypeSerializers.Implementations.Custom;
using Robust.Shared.Timing;

namespace Content.Shared.Tabletop
{
    public abstract class SharedTabletopSystem : EntitySystem
    {
        [Dependency] protected readonly ActionBlockerSystem ActionBlockerSystem = default!;
        [Dependency] protected readonly SharedHandsSystem Hands = default!;
        [Dependency] private readonly SharedInteractionSystem _interactionSystem = default!;
        [Dependency] private readonly SharedAppearanceSystem _appearance = default!;
        [Dependency] private readonly SharedMapSystem _mapSystem = default!;
        [Dependency] protected readonly SharedTransformSystem Transforms = default!;

        public override void Initialize()
        {
            SubscribeAllEvent<TabletopDraggingPlayerChangedEvent>(OnDraggingPlayerChanged);
            SubscribeAllEvent<TabletopMoveEvent>(OnTabletopMove);
        }

        /// <summary>
        ///     Move an entity which is dragged by the user, but check if they are allowed to do so and to these coordinates
        /// </summary>
        protected virtual void OnTabletopMove(TabletopMoveEvent msg, EntitySessionEventArgs args)
        {
            if (args.SenderSession is not { AttachedEntity: { } playerEntity } playerSession)
                return;

            var table = GetEntity(msg.TableUid);
            var moved = GetEntity(msg.MovedEntityUid);

            if (!CanSeeTable(playerEntity, table) || !CanDrag(playerEntity, moved, out _))
                return;

            // Move the entity and dirty it (we use the map ID from the entity so noone can try to be funny and move the item to another map)
            var transform = Comp<TransformComponent>(moved);
            Transforms.SetParent(moved, transform, _mapSystem.GetMapOrInvalid(transform.MapID));
            Transforms.SetLocalPositionNoLerp(moved, msg.Coordinates.Position, transform);
        }

        private void OnDraggingPlayerChanged(TabletopDraggingPlayerChangedEvent msg, EntitySessionEventArgs args)
        {
            var dragged = GetEntity(msg.DraggedEntityUid);

            if (!TryComp(dragged, out TabletopDraggableComponent? draggableComponent))
                return;

            draggableComponent.DraggingPlayer = msg.IsDragging ? args.SenderSession.UserId : null;
            Dirty(dragged, draggableComponent);

            if (!TryComp(dragged, out AppearanceComponent? appearance))
                return;

            if (draggableComponent.DraggingPlayer != null)
            {
                _appearance.SetData(dragged, TabletopItemVisuals.Scale, new Vector2(1.25f, 1.25f), appearance);
                _appearance.SetData(dragged, TabletopItemVisuals.DrawDepth, (int) DrawDepth.DrawDepth.Items + 1, appearance);
            }
            else
            {
                _appearance.SetData(dragged, TabletopItemVisuals.Scale, Vector2.One, appearance);
                _appearance.SetData(dragged, TabletopItemVisuals.DrawDepth, (int) DrawDepth.DrawDepth.Items, appearance);
            }
        }


        [Serializable, NetSerializable]
        public sealed class TabletopDraggableComponentState : ComponentState
        {
            public NetUserId? DraggingPlayer;

            public TabletopDraggableComponentState(NetUserId? draggingPlayer)
            {
                DraggingPlayer = draggingPlayer;
            }
        }

        [Serializable, NetSerializable]
        public sealed class TabletopRequestTakeOut : EntityEventArgs
        {
            public NetEntity Entity;
            public NetEntity TableUid;
        }

        #region Utility

        /// <summary>
        /// Whether the table exists, and the player can interact with it.
        /// </summary>
        /// <param name="playerEntity">The player entity to check.</param>
        /// <param name="table">The table entity to check.</param>
        protected bool CanSeeTable(EntityUid playerEntity, EntityUid? table)
        {
            // Table may have been deleted, hence TryComp
            if (!TryComp(table, out MetaDataComponent? meta) || meta.EntityLifeStage >= EntityLifeStage.Terminating)
                return false;

            // Hands are containers too. Only the holder can play a board that's in a container.
            if ((meta.Flags & MetaDataFlags.InContainer) != 0 && !Hands.IsHolding(playerEntity, table))
                return false;

            return _interactionSystem.InRangeUnobstructed(playerEntity, table.Value) && ActionBlockerSystem.CanInteract(playerEntity, table);
        }

        protected bool CanDrag(EntityUid playerEntity, EntityUid target, [NotNullWhen(true)] out TabletopDraggableComponent? draggable)
        {
            if (!TryComp(target, out draggable))
                return false;

            // CanSeeTable checks interaction action blockers. So no need to check them here.
            // If this ever changes, so that ghosts can spectate games, then the check needs to be moved here.

            return TryComp(playerEntity, out HandsComponent? hands) && hands.Hands.Count > 0;
        }
        #endregion
    }

    public abstract class SharedChessClockSystem : EntitySystem
    {
        [Dependency] protected readonly IGameTiming Timing = default!;

        public const int MinSeconds = 10;
        public const int MaxSeconds = 99 * 60 + 59;

        public override void Initialize()
        {
            base.Initialize();
            SubscribeLocalEvent<ChessClockComponent, ChessClockMessage>(OnClockMessage);
        }

        public static TimeSpan Remaining(ChessClockComponent clock, ChessClockSide side, TimeSpan now)
        {
            if (clock.ActiveSide == side && clock.EndTime is { } end)
                return end > now ? end - now : TimeSpan.Zero;

            return side == ChessClockSide.White ? clock.WhiteRemaining : clock.BlackRemaining;
        }

        private void OnClockMessage(Entity<ChessClockComponent> ent, ref ChessClockMessage args)
        {
            if (args.UiKey is not ChessClockUiKey.Key)
                return;

            var clock = ent.Comp;
            var now = Timing.CurTime;
            if (args.Action == ChessClockAction.Reset)
            {
                Reset(ent, clock.InitialTime);
                return;
            }

            // A message can arrive on the flag tick before the server update.
            if (TryExpire(ent, now) || clock.WhiteRemaining <= TimeSpan.Zero || clock.BlackRemaining <= TimeSpan.Zero)
                return;

            switch (args.Action)
            {
                case ChessClockAction.PressWhite:
                    Start(ent, ChessClockSide.Black, now);
                    break;
                case ChessClockAction.PressBlack:
                    Start(ent, ChessClockSide.White, now);
                    break;
                case ChessClockAction.Pause when clock.EndTime != null:
                    Stop(clock, now);
                    Dirty(ent);
                    break;
                case ChessClockAction.Resume when clock.EndTime == null && clock.ActiveSide is { } side:
                    Start(ent, side, now);
                    break;
                case ChessClockAction.SetTime when clock.EndTime == null && args.Seconds is >= MinSeconds and <= MaxSeconds:
                    Reset(ent, TimeSpan.FromSeconds(args.Seconds));
                    break;
            }
        }

        private void Start(Entity<ChessClockComponent> ent, ChessClockSide side, TimeSpan now)
        {
            var clock = ent.Comp;
            if (clock.EndTime != null && clock.ActiveSide == side)
                return;

            Stop(clock, now);
            clock.ActiveSide = side;
            clock.EndTime = now + Remaining(clock, side, now);
            Dirty(ent);
        }

        private static void Stop(ChessClockComponent clock, TimeSpan now)
        {
            if (clock.EndTime == null || clock.ActiveSide is not { } side)
                return;

            var remaining = Remaining(clock, side, now);
            if (side == ChessClockSide.White)
                clock.WhiteRemaining = remaining;
            else
                clock.BlackRemaining = remaining;

            clock.EndTime = null;
        }

        private void Reset(Entity<ChessClockComponent> ent, TimeSpan time)
        {
            var clock = ent.Comp;
            clock.InitialTime = time;
            clock.WhiteRemaining = clock.BlackRemaining = time;
            clock.ActiveSide = null;
            clock.EndTime = null;
            Dirty(ent);
        }

        protected bool TryExpire(Entity<ChessClockComponent> ent, TimeSpan now)
        {
            if (ent.Comp.EndTime is not { } end || end > now)
                return false;

            Stop(ent.Comp, now);
            Dirty(ent);
            return true;
        }
    }
}

namespace Content.Shared.Tabletop.Components
{
    [RegisterComponent, NetworkedComponent, AutoGenerateComponentState, AutoGenerateComponentPause]
    [Access(typeof(SharedChessClockSystem))]
    public sealed partial class ChessClockComponent : Component
    {
        private static readonly TimeSpan DefaultTime = TimeSpan.FromMinutes(5);

        [DataField, AutoNetworkedField]
        public TimeSpan InitialTime = DefaultTime;

        // Balances at the last button press. While running, EndTime determines the active balance.
        [DataField, AutoNetworkedField]
        public TimeSpan WhiteRemaining = DefaultTime;

        [DataField, AutoNetworkedField]
        public TimeSpan BlackRemaining = DefaultTime;

        /// <summary>Retained on pause and flag fall. Null before the first press.</summary>
        [DataField, AutoNetworkedField]
        public ChessClockSide? ActiveSide;

        [DataField(customTypeSerializer: typeof(TimeOffsetSerializer)), AutoPausedField, AutoNetworkedField]
        public TimeSpan? EndTime;
    }

    [Serializable, NetSerializable]
    public enum ChessClockSide : byte
    {
        White,
        Black,
    }
}

namespace Content.Shared.Tabletop.Events
{
    [Serializable, NetSerializable]
    public enum ChessClockUiKey : byte
    {
        Key,
    }

    [Serializable, NetSerializable]
    public enum ChessClockAction : byte
    {
        PressWhite,
        PressBlack,
        Pause,
        Resume,
        Reset,
        SetTime,
    }

    [Serializable, NetSerializable]
    public sealed class ChessClockMessage(ChessClockAction action, int seconds = 0) : BoundUserInterfaceMessage
    {
        public ChessClockAction Action { get; } = action;
        public int Seconds { get; } = seconds;
    }
}
