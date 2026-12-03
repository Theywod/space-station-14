// © SS220, An EULA/CLA with a hosting restriction, full text: https://raw.githubusercontent.com/SerbiaStrong-220/space-station-14/master/CLA.txt

using System.Numerics;
using Content.Server.NPC.Components;
using Content.Server.NPC.Systems;
using Content.Shared.Movement.Components;
using Content.Shared.NPC;
using Content.Shared.SS220.ProgramBot;
using Robust.Shared.Map;
using Robust.Shared.Utility;

namespace Content.Server.SS220.ProgramBot;

public sealed partial class ProgramBotSystem
{
    private const float ArrivalRange = 0.5f;

    [Dependency] private NPCSteeringSystem _steering = default!;
    [Dependency] private SharedTransformSystem _transform = default!;

    private EntityQuery<NPCSteeringComponent> _steeringQuery;
    private EntityQuery<InputMoverComponent> _moverQuery;

    private void InitializeMovement()
    {
        _steeringQuery = GetEntityQuery<NPCSteeringComponent>();
        _moverQuery = GetEntityQuery<InputMoverComponent>();
    }

    private void StartMovementStep(Entity<ProgramBotComponent> ent, ProgramStep step)
    {
        var component = ent.Comp;
        var xform = Transform(ent.Owner);
        if (xform.MapID == MapId.Nullspace || xform.GridUid is not { } gridUid)
        {
            FailStep(ent, $"bot is not on a grid (map: {xform.MapID}, grid: {xform.GridUid})");
            return;
        }

        var target = new Vector2(step.X, step.Y);
        if (step.Type == ProgramStepType.MoveByOffset)
        {
            var grid = (gridUid, Transform(gridUid));
            var mapCoords = _transform.GetMapCoordinates(ent.Owner, xform);
            target += _transform.ToCoordinates(grid, mapCoords).Position;
        }

        component.CurrentTarget = new EntityCoordinates(gridUid, target);
        if (!component.CurrentTarget.IsValid(EntityManager))
        {
            FailStep(ent, $"invalid target {component.CurrentTarget}");
            return;
        }

        StartMovement(ent);
    }

    private void StartMovement(Entity<ProgramBotComponent> ent)
    {
        var component = ent.Comp;
        DebugTools.Assert(component.StepStarted, "Tried to start movement without an active step.");

        EnsureComp<ActiveNPCComponent>(ent.Owner);
        var steering = _steering.Register(ent.Owner, component.CurrentTarget);
        steering.Range = ArrivalRange;
    }

    private void StopMovement(EntityUid uid)
    {
        if (_steeringQuery.TryGetComponent(uid, out var steering))
            _steering.Unregister(uid, steering);

        RemComp<ActiveNPCComponent>(uid);
    }

    private void UpdateMovement(Entity<ProgramBotComponent> ent)
    {
        var component = ent.Comp;
        if (_timing.CurTime - component.StepStartedAt > component.StepTimeout)
        {
            FailStep(ent, $"timeout after {component.StepTimeout.TotalSeconds:0.#}s");
            return;
        }

        if (!_steeringQuery.TryGetComponent(ent.Owner, out var steering))
        {
            StartMovement(ent);
            return;
        }

        switch (steering.Status)
        {
            case SteeringStatus.InRange:
                CompleteStep(ent);
                break;
            case SteeringStatus.NoPath:
                if (_moverQuery.TryGetComponent(ent.Owner, out var mover))
                {
                    Log.Warning(
                        $"ProgramBot {ToPrettyString(ent.Owner)} NoPath: status={steering.Status}, " +
                        $"failedPaths={steering.FailedPathCount}, pathNodes={steering.CurrentPath.Count}, " +
                        $"canMove={mover.CanMove}, range={steering.Range}, " +
                        $"bot={Transform(ent.Owner).Coordinates}, target={component.CurrentTarget}, steering={steering.Coordinates}");
                }

                FailStep(ent, "steering NoPath");
                break;
        }
    }
}
