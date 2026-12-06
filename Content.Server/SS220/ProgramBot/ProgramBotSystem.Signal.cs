// © SS220, An EULA/CLA with a hosting restriction, full text: https://raw.githubusercontent.com/SerbiaStrong-220/space-station-14/master/CLA.txt

using Content.Server.DeviceLinking.Systems;
using Content.Shared.DeviceLinking;
using Content.Shared.DeviceLinking.Events;
using Content.Shared.SS220.ProgramBot;
using Robust.Shared.Prototypes;

namespace Content.Server.SS220.ProgramBot;

public sealed partial class ProgramBotSystem
{
    private static readonly ProtoId<SinkPortPrototype> SignalSinkPort = "Trigger";

    [Dependency] private DeviceLinkSystem _deviceLink = default!;

    private void InitializeSignal()
    {
        SubscribeLocalEvent<ProgramBotComponent, SignalReceivedEvent>(OnSignalReceived);
    }

    private void OnSignalReceived(Entity<ProgramBotComponent> ent, ref SignalReceivedEvent args)
    {
        if (args.Port != SignalSinkPort.Id)
            return;

        var component = ent.Comp;
        if (!component.IsRunning || component.Paused || !component.StepStarted)
            return;

        if (component.CurrentStep < 0 || component.CurrentStep >= component.Steps.Length)
            return;

        var step = component.Steps[component.CurrentStep];
        if (step.Type != ProgramStepType.WaitForSignal)
            return;

        if (_timing.CurTime - component.StepStartedAt >= step.Duration)
            return;

        CompleteStep(ent);
    }
}
