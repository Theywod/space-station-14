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
    /// <summary>
    /// The program steps executed by the bot. Limited to 64 steps when added through the UI.
    /// </summary>
    [DataField]
    public ProgramStep[] Steps = [];

    [ViewVariables]
    public int ProgramRevision;

    /// <summary>
    /// Whether the program restarts from the first step after the last one completes.
    /// </summary>
    [DataField]
    public bool Loop;

    /// <summary>
    /// Maximum time a movement step may take before it fails. Wait steps use their own duration.
    /// </summary>
    [DataField]
    public TimeSpan StepTimeout = TimeSpan.FromSeconds(60);

    /// <summary>
    /// Maximum number of characters allowed in an Announce step.
    /// </summary>
    [DataField]
    public int MaxAnnouncementLength = 100;

    /// <summary>
    /// Game time before which the Announce step will not run again. Used as a cooldown between announcements.
    /// </summary>
    [ViewVariables]
    public TimeSpan NextAnnouncementTime;

    /// <summary>
    /// Game time before which the Collect step will not run again. Uses <c>StorageComponent.QuickInsertCooldown</c>.
    /// </summary>
    [ViewVariables]
    public TimeSpan NextCollectionTime;

    /// <summary>
    /// Whether the program is active. A paused program is still considered running; only bots with
    /// <see cref="IsRunning"/> and without <see cref="Paused"/> are updated.
    /// </summary>
    [ViewVariables]
    public bool IsRunning;

    /// <summary>
    /// Whether program execution is paused, either manually or automatically (crit/death).
    /// </summary>
    [ViewVariables]
    public bool Paused;

    /// <summary>
    /// Whether the current pause was requested by the player. Automatic pauses resume after the bot is revived;
    /// manual pauses remain until the program is started or stopped.
    /// </summary>
    [ViewVariables]
    public bool PausedByUser;

    /// <summary>
    /// Game time when the current pause began. Used to compensate <see cref="StepStartedAt"/> when resuming.
    /// </summary>
    [ViewVariables]
    public TimeSpan PausedAt;

    /// <summary>
    /// Index of the currently executing step, or -1 when no program is running.
    /// </summary>
    [ViewVariables]
    public int CurrentStep = -1;

    /// <summary>
    /// Index of the step that failed, or -1 if there is no error. Cleared when steps are edited or a new program starts.
    /// </summary>
    [ViewVariables]
    public int ErrorStep = -1;

    /// <summary>
    /// Number of items left in storage after a partial DropContents failure. Used for the UI error message.
    /// </summary>
    [ViewVariables]
    public int UndroppedItemCount;

    /// <summary>
    /// Whether the current step has already been initialized. Collect and Announce are processed before this flag;
    /// other steps use it to avoid restarting every tick.
    /// </summary>
    [ViewVariables]
    public bool StepStarted;

    /// <summary>
    /// Game time when the current step started. Used for Wait duration and movement timeout, and adjusted by pause duration.
    /// </summary>
    [ViewVariables]
    public TimeSpan StepStartedAt;

    /// <summary>
    /// Current movement target in grid-local coordinates. Set by movement steps and cleared when the step completes
    /// or the program stops.
    /// </summary>
    [ViewVariables]
    public EntityCoordinates CurrentTarget;
}
