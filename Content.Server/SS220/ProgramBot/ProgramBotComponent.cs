// © SS220, An EULA/CLA with a hosting restriction, full text: https://raw.githubusercontent.com/SerbiaStrong-220/space-station-14/master/CLA.txt

using System;
using Content.Shared.SS220.ProgramBot;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Serialization.Manager.Attributes;
using Robust.Shared.ViewVariables;

namespace Content.Server.SS220.ProgramBot;

[RegisterComponent]
public sealed partial class ProgramBotComponent : Component
{
    [DataField]
    public ProgramStep[] Steps = [];

    [DataField]
    public bool Loop;

    [DataField]
    public TimeSpan StepTimeout = TimeSpan.FromSeconds(60);

    [DataField]
    public int MaxAnnouncementLength = 100;

    [ViewVariables]
    public TimeSpan NextAnnouncementTime;

    [ViewVariables]
    public TimeSpan NextCollectionTime;

    [ViewVariables]
    public bool IsRunning;

    [ViewVariables]
    public bool Paused;

    [ViewVariables]
    public bool PausedByUser;

    [ViewVariables]
    public TimeSpan PausedAt;

    [ViewVariables]
    public int CurrentStep = -1;

    [ViewVariables]
    public int ErrorStep = -1;

    [ViewVariables]
    public bool StepStarted;

    [ViewVariables]
    public TimeSpan StepStartedAt;

    [ViewVariables]
    public EntityCoordinates CurrentTarget;
}
