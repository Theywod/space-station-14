// © SS220, An EULA/CLA with a hosting restriction, full text: https://raw.githubusercontent.com/SerbiaStrong-220/space-station-14/master/CLA.txt

using System;
using Content.Shared.SS220.ProgramBot;
using JetBrains.Annotations;
using Robust.Client.UserInterface;
using Robust.Shared.ViewVariables;

namespace Content.Client.SS220.ProgramBot;

[UsedImplicitly]
public sealed class ProgramBotBoundUserInterface(EntityUid owner, Enum uiKey) : BoundUserInterface(owner, uiKey)
{
    [ViewVariables]
    private ProgramBotWindow? _window;

    protected override void Open()
    {
        base.Open();

        _window = this.CreateWindow<ProgramBotWindow>();
        _window.OnAddStep += message => SendMessage(message);
        _window.OnRemoveStep += index => SendMessage(new ProgramBotRemoveStepMessage(index));
        _window.OnStart += () => SendMessage(new ProgramBotStartMessage());
        _window.OnPause += () => SendMessage(new ProgramBotPauseMessage());
        _window.OnStop += () => SendMessage(new ProgramBotStopMessage());
        _window.OnLoopChanged += loop => SendMessage(new ProgramBotSetLoopMessage(loop));
    }

    protected override void UpdateState(BoundUserInterfaceState state)
    {
        base.UpdateState(state);

        if (state is ProgramBotBuiState msg)
            _window?.UpdateState(msg);
    }
}
