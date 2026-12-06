// © SS220, An EULA/CLA with a hosting restriction, full text: https://raw.githubusercontent.com/SerbiaStrong-220/space-station-14/master/CLA.txt

using System;
using Content.Shared.DeviceLinking;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Components;
using Content.Shared.SS220.ProgramBot;
using JetBrains.Annotations;
using Robust.Shared.Timing;

namespace Content.Server.SS220.ProgramBot;

[UsedImplicitly]
public sealed partial class ProgramBotSystem : EntitySystem
{
    [Dependency] private IGameTiming _timing = default!;

    public override void Initialize()
    {
        base.Initialize();
        InitializeUi();
        InitializeMovement();
        InitializeActions();
        InitializeSignal();

        SubscribeLocalEvent<ProgramBotComponent, MobStateChangedEvent>(OnMobStateChanged);
        SubscribeLocalEvent<ProgramBotComponent, ComponentShutdown>(OnShutdown);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var query = EntityQueryEnumerator<ActiveProgramBotComponent, ProgramBotComponent>();
        while (query.MoveNext(out var uid, out _, out var component))
        {
            // Deferred marker removal takes effect at the end of the tick.
            if (component.IsRunning && !component.Paused)
                UpdateStep((uid, component));
        }
    }

    private void UpdateStep(Entity<ProgramBotComponent> ent)
    {
        var component = ent.Comp;
        if (component.CurrentStep < 0 || component.CurrentStep >= component.Steps.Length)
        {
            FailStep(ent, $"invalid step index {component.CurrentStep} (steps: {component.Steps.Length})");
            return;
        }

        var step = component.Steps[component.CurrentStep];
        if (step.Type == ProgramStepType.Collect)
        {
            UpdateCollection(ent);
            return;
        }

        if (step.Type == ProgramStepType.Announce)
        {
            UpdateAnnouncement(ent, step);
            return;
        }

        if (!component.StepStarted)
        {
            component.StepStarted = true;
            component.StepStartedAt = _timing.CurTime;

            switch (step.Type)
            {
                case ProgramStepType.DropContents:
                    if (TryDropStorageContents(ent, out var remaining))
                        CompleteStep(ent);
                    else if (remaining > 0)
                        FailStep(ent, $"could not unload storage, {remaining} items remained", remaining);
                    else
                        FailStep(ent, "missing storage");
                    return;
                case ProgramStepType.PourContents:
                    if (TryPourLiquid(ent, step.Amount))
                        CompleteStep(ent);
                    else
                        FailStep(ent, "invalid pour amount or missing tank");
                    return;
                case ProgramStepType.MoveToCoordinates:
                case ProgramStepType.MoveByOffset:
                    StartMovementStep(ent, step);
                    return;
                default:
                    FailStep(ent, $"unknown step type {step.Type}");
                    return;
            }
        }

        if (step.Type is ProgramStepType.Wait or ProgramStepType.WaitForSignal)
        {
            if (_timing.CurTime - component.StepStartedAt >= step.Duration)
                CompleteStep(ent);
            return;
        }

        UpdateMovement(ent);
    }

    private void OnMobStateChanged(Entity<ProgramBotComponent> ent, ref MobStateChangedEvent args)
    {
        var component = ent.Comp;

        if (!component.IsRunning)
            return;

        if (args.NewMobState == MobState.Alive)
        {
            if (!component.Paused || component.PausedByUser)
                return;

            Resume(ent);
            return;
        }

        Pause(ent);
    }

    private void OnShutdown(Entity<ProgramBotComponent> ent, ref ComponentShutdown args)
    {
        RemCompDeferred<ActiveProgramBotComponent>(ent);
        StopMovement(ent.Owner);
    }

    private bool TryEnterCurrentStep(Entity<ProgramBotComponent> ent)
    {
        var component = ent.Comp;
        component.StepStarted = false;
        component.StepStartedAt = default;
        component.CurrentTarget = default;
        var step = component.Steps[component.CurrentStep];
        if (step.Type is not (ProgramStepType.Wait or ProgramStepType.WaitForSignal))
            return true;

        if (!ProgramStep.IsValidWaitDuration(step.Type, step.Duration))
        {
            FailStep(ent, $"invalid wait duration {step.Duration}");
            return false;
        }

        if (step.Type == ProgramStepType.WaitForSignal)
        {
            if (!TryComp<DeviceLinkSinkComponent>(ent.Owner, out var sink) ||
                Array.IndexOf(_deviceLink.GetSinkPortIds((ent.Owner, sink)), SignalSinkPort) < 0)
            {
                FailStep(ent, "missing Trigger sink port");
                return false;
            }
        }

        component.StepStartedAt = _timing.CurTime;
        component.StepStarted = true;
        return true;
    }

    private void CompleteStep(Entity<ProgramBotComponent> ent)
    {
        var component = ent.Comp;
        var previousStep = component.CurrentStep;
        component.CurrentStep++;
        if (component.CurrentStep == component.Steps.Length)
        {
            if (!component.Loop)
            {
                StopProgram(ent);
                UpdateUi(ent);
                return;
            }

            component.CurrentStep = 0;
        }

        StopMovement(ent.Owner);
        if (TryEnterCurrentStep(ent) && component.CurrentStep != previousStep)
            UpdateUi(ent);
    }

    private void FailStep(Entity<ProgramBotComponent> ent, string reason, int undroppedItemCount = 0)
    {
        var component = ent.Comp;
        var xform = Transform(ent.Owner);
        var stepInfo = "n/a";
        if (component.CurrentStep >= 0 && component.CurrentStep < component.Steps.Length)
        {
            var step = component.Steps[component.CurrentStep];
            stepInfo = step.Type switch
            {
                ProgramStepType.Wait or ProgramStepType.WaitForSignal => $"{step.Type} ({step.Duration})",
                ProgramStepType.DropContents or ProgramStepType.Collect or ProgramStepType.Announce => $"{step.Type}",
                ProgramStepType.PourContents => $"{step.Type} ({step.Amount} units)",
                _ => $"{step.Type} ({step.X}, {step.Y})"
            };
        }
        Log.Warning(
            $"ProgramBot {ToPrettyString(ent.Owner)} failed step {component.CurrentStep + 1} ({stepInfo}): {reason}. " +
            $"Coords: {xform.Coordinates}, map: {xform.MapID}, grid: {xform.GridUid}, target: {component.CurrentTarget}");

        component.ErrorStep = component.CurrentStep;
        component.UndroppedItemCount = undroppedItemCount;
        StopProgram(ent);
        UpdateUi(ent);
    }

    private void Pause(Entity<ProgramBotComponent> ent, bool byUser = false)
    {
        var component = ent.Comp;
        if (component.Paused)
        {
            if (!byUser || component.PausedByUser)
                return;

            component.PausedByUser = true;
            UpdateUi(ent);
            return;
        }

        component.Paused = true;
        component.PausedByUser = byUser;
        component.PausedAt = _timing.CurTime;
        RemCompDeferred<ActiveProgramBotComponent>(ent);
        StopMovement(ent.Owner);
        UpdateUi(ent);
    }

    private void Resume(Entity<ProgramBotComponent> ent)
    {
        var component = ent.Comp;
        if (!component.Paused)
            return;

        if (!TryComp<MobStateComponent>(ent, out var mobState) || mobState.CurrentState != MobState.Alive)
        {
            component.PausedByUser = false;
            UpdateUi(ent);
            return;
        }

        component.Paused = false;
        component.PausedByUser = false;

        if (component.StepStarted)
            component.StepStartedAt += _timing.CurTime - component.PausedAt;

        component.PausedAt = default;
        EnsureComp<ActiveProgramBotComponent>(ent);
        UpdateUi(ent);
    }

    private void StopProgram(Entity<ProgramBotComponent> ent)
    {
        var component = ent.Comp;
        RemCompDeferred<ActiveProgramBotComponent>(ent);
        StopMovement(ent.Owner);
        component.IsRunning = false;
        component.Paused = false;
        component.PausedByUser = false;
        component.PausedAt = default;
        component.CurrentStep = -1;
        component.StepStarted = false;
        component.CurrentTarget = default;
        component.StepStartedAt = default;
    }
}
