// © SS220, An EULA/CLA with a hosting restriction, full text: https://raw.githubusercontent.com/SerbiaStrong-220/space-station-14/master/CLA.txt

using Content.Shared.Mobs;
using Content.Shared.Mobs.Components;
using Content.Shared.SS220.ProgramBot;

namespace Content.Server.SS220.ProgramBot;

public sealed partial class ProgramBotSystem
{
    private const int MaxSteps = 64;

    [Dependency] private SharedUserInterfaceSystem _ui = default!;

    private void InitializeUi()
    {
        Subs.BuiEvents<ProgramBotComponent>(ProgramBotUiKey.Key, subs =>
        {
            subs.Event<BoundUIOpenedEvent>(OnUiOpened);
            subs.Event<ProgramBotAddStepMessage>(OnAddStep);
            subs.Event<ProgramBotRemoveStepMessage>(OnRemoveStep);
            subs.Event<ProgramBotStartMessage>(OnStart);
            subs.Event<ProgramBotPauseMessage>(OnPause);
            subs.Event<ProgramBotStopMessage>(OnStop);
            subs.Event<ProgramBotSetLoopMessage>(OnSetLoop);
        });
    }

    private void OnUiOpened(Entity<ProgramBotComponent> ent, ref BoundUIOpenedEvent args)
    {
        UpdateUi(ent);
    }

    private void OnAddStep(Entity<ProgramBotComponent> ent, ref ProgramBotAddStepMessage msg)
    {
        var component = ent.Comp;

        if (component.IsRunning || component.Steps.Length >= MaxSteps)
            return;

        var step = new ProgramStep { Type = msg.Type };
        switch (msg.Type)
        {
            case ProgramStepType.MoveByOffset when msg.X == 0 && msg.Y == 0:
                return;
            case ProgramStepType.MoveByOffset:
            case ProgramStepType.MoveToCoordinates:
                step.X = msg.X;
                step.Y = msg.Y;
                break;
            case ProgramStepType.Wait when msg.Duration > 0:
                step.Duration = msg.Duration;
                break;
            case ProgramStepType.Announce when ProgramStep.IsValidAnnouncement(msg.Announcement, component.MaxAnnouncementLength):
                step.Announcement = msg.Announcement.Trim();
                break;
            case ProgramStepType.PourContents when msg.Amount > 0 && HasTank(ent):
                step.Amount = msg.Amount;
                break;
            case ProgramStepType.DropContents when _storageQuery.HasComponent(ent):
            case ProgramStepType.Collect when _storageQuery.TryGetComponent(ent.Owner, out var storage) && storage.AreaInsert:
                break;
            default:
                return;
        }

        // Published UI states share this array. Replace it on edits.
        component.Steps = [.. component.Steps, step];
        component.ErrorStep = -1;
        UpdateUi(ent);
    }

    private void OnRemoveStep(Entity<ProgramBotComponent> ent, ref ProgramBotRemoveStepMessage msg)
    {
        var component = ent.Comp;

        if (component.IsRunning)
            return;

        if (msg.Index < 0 || msg.Index >= component.Steps.Length)
            return;

        var steps = component.Steps;
        var remaining = new ProgramStep[steps.Length - 1];
        Array.Copy(steps, remaining, msg.Index);
        Array.Copy(steps, msg.Index + 1, remaining, msg.Index, remaining.Length - msg.Index);
        component.Steps = remaining;
        component.ErrorStep = -1;
        UpdateUi(ent);
    }

    private void OnStart(Entity<ProgramBotComponent> ent, ref ProgramBotStartMessage msg)
    {
        var component = ent.Comp;

        if (component.Steps.Length == 0)
            return;

        if (component.IsRunning)
        {
            if (!component.Paused)
                return;

            Resume(ent);
            return;
        }

        component.IsRunning = true;
        component.Paused = false;
        component.PausedByUser = false;
        component.PausedAt = default;
        component.CurrentStep = 0;
        component.ErrorStep = -1;
        component.StepStarted = false;
        component.StepStartedAt = default;
        component.CurrentTarget = default;
        if (!TryComp<MobStateComponent>(ent, out var mobState) || mobState.CurrentState != MobState.Alive)
        {
            Pause(ent);
            return;
        }

        EnsureComp<ActiveProgramBotComponent>(ent);
        UpdateUi(ent);
    }

    private void OnPause(Entity<ProgramBotComponent> ent, ref ProgramBotPauseMessage msg)
    {
        var component = ent.Comp;

        if (!component.IsRunning || component.Paused)
            return;

        Pause(ent, byUser: true);
    }

    private void OnStop(Entity<ProgramBotComponent> ent, ref ProgramBotStopMessage msg)
    {
        if (!ent.Comp.IsRunning)
            return;

        StopProgram(ent);
        UpdateUi(ent);
    }

    private void OnSetLoop(Entity<ProgramBotComponent> ent, ref ProgramBotSetLoopMessage msg)
    {
        if (ent.Comp.Loop == msg.Loop)
            return;

        ent.Comp.Loop = msg.Loop;
        UpdateUi(ent);
    }

    private void UpdateUi(Entity<ProgramBotComponent> ent)
    {
        if (!_ui.IsUiOpen(ent.Owner, ProgramBotUiKey.Key))
            return;

        var component = ent.Comp;
        var hasStorage = _storageQuery.TryGetComponent(ent.Owner, out var storage);
        _ui.SetUiState(
            ent.Owner,
            ProgramBotUiKey.Key,
            new ProgramBotBuiState(
                component.Steps,
                component.IsRunning,
                component.Paused,
                component.Loop,
                component.CurrentStep,
                component.ErrorStep,
                MaxSteps,
                component.MaxAnnouncementLength,
                hasStorage,
                HasTank(ent),
                storage?.AreaInsert == true));
    }
}
