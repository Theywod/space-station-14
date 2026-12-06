// © SS220, An EULA/CLA with a hosting restriction, full text: https://raw.githubusercontent.com/SerbiaStrong-220/space-station-14/master/CLA.txt

using System;
using System.Text;
using Robust.Shared.GameObjects;
using Robust.Shared.Serialization;
using Robust.Shared.Serialization.Manager.Attributes;

namespace Content.Shared.SS220.ProgramBot;

[Serializable, NetSerializable]
public enum ProgramBotUiKey : byte
{
    Key
}

[Serializable, NetSerializable]
[DataDefinition]
public sealed partial class ProgramStep
{
    public const int MinSignalWaitMinutes = 1;
    public const int MaxSignalWaitMinutes = 30;
    public const int DefaultSignalWaitMinutes = 30;

    [DataField]
    public ProgramStepType Type;

    [DataField]
    public int X;

    [DataField]
    public int Y;

    [DataField("waitDuration")]
    public TimeSpan Duration;

    // Older programs stored seconds for Wait and minutes for WaitForSignal in the same YAML field.
    [DataField("duration", readOnly: true, priority: 0)]
    private int LegacyDuration
    {
        get => 0;
        set
        {
            if (value != 0 && Duration == TimeSpan.Zero)
                Duration = Type == ProgramStepType.WaitForSignal ? TimeSpan.FromMinutes(value) : TimeSpan.FromSeconds(value);
        }
    }

    [DataField]
    public int Amount;

    [DataField]
    public string Announcement = string.Empty;

    public static bool IsValidWaitDuration(ProgramStepType type, TimeSpan duration)
    {
        return type switch
        {
            ProgramStepType.Wait => duration > TimeSpan.Zero,
            ProgramStepType.WaitForSignal => duration >= TimeSpan.FromMinutes(MinSignalWaitMinutes) &&
                duration <= TimeSpan.FromMinutes(MaxSignalWaitMinutes),
            _ => false,
        };
    }

    public static bool FitsAnnouncementField(string text, int maxLength)
    {
        var length = 0;
        foreach (var rune in text.EnumerateRunes())
        {
            // Keep announcements on one line and prevent direction controls from reordering chat text.
            if (++length > maxLength || Rune.IsControl(rune) ||
                rune.Value is 0x061C or 0x200E or 0x200F or (>= 0x2028 and <= 0x202E) or (>= 0x2066 and <= 0x2069))
            {
                return false;
            }
        }

        return true;
    }

    public static bool IsValidAnnouncement(string text, int maxLength)
    {
        return !string.IsNullOrWhiteSpace(text) && FitsAnnouncementField(text, maxLength);
    }
}

[Serializable, NetSerializable]
public sealed class ProgramBotBuiState : BoundUserInterfaceState
{
    public int ProgramRevision;
    public bool Running;
    public bool Paused;
    public bool PausedByUser;
    public bool Loop;
    public int CurrentStep;
    public int ErrorStep;
    public int UndroppedItemCount;
    public int MaxSteps;
    public int MaxAnnouncementLength;
    public bool CanDrop;
    public bool CanPour;
    public bool CanCollect;

    public ProgramBotBuiState(
        int programRevision,
        bool running,
        bool paused,
        bool pausedByUser,
        bool loop,
        int currentStep,
        int errorStep,
        int undroppedItemCount,
        int maxSteps,
        int maxAnnouncementLength,
        bool canDrop,
        bool canPour,
        bool canCollect)
    {
        ProgramRevision = programRevision;
        Running = running;
        Paused = paused;
        PausedByUser = pausedByUser;
        Loop = loop;
        CurrentStep = currentStep;
        ErrorStep = errorStep;
        UndroppedItemCount = undroppedItemCount;
        MaxSteps = maxSteps;
        MaxAnnouncementLength = maxAnnouncementLength;
        CanDrop = canDrop;
        CanPour = canPour;
        CanCollect = canCollect;
    }
}

[Serializable, NetSerializable]
public sealed class ProgramBotRequestStepsMessage : BoundUserInterfaceMessage;

[Serializable, NetSerializable]
public sealed class ProgramBotStepsMessage(int revision, ProgramStep[] steps) : BoundUserInterfaceMessage
{
    public readonly int Revision = revision;
    public readonly ProgramStep[] Steps = steps;
}

[Serializable, NetSerializable]
public sealed class ProgramBotAddStepMessage : BoundUserInterfaceMessage
{
    public ProgramStepType Type;
    public int X;
    public int Y;
    public TimeSpan Duration;
    public int Amount;
    public string Announcement;

    public ProgramBotAddStepMessage(ProgramStepType type, int x, int y, TimeSpan duration, int amount, string announcement = "")
    {
        Type = type;
        X = x;
        Y = y;
        Duration = duration;
        Amount = amount;
        Announcement = announcement;
    }
}

[Serializable, NetSerializable]
public sealed class ProgramBotRemoveStepMessage : BoundUserInterfaceMessage
{
    public int Index;
    public int ProgramRevision;

    public ProgramBotRemoveStepMessage(int index, int programRevision)
    {
        Index = index;
        ProgramRevision = programRevision;
    }
}

[Serializable, NetSerializable]
public sealed class ProgramBotStartMessage : BoundUserInterfaceMessage
{
}

[Serializable, NetSerializable]
public sealed class ProgramBotPauseMessage : BoundUserInterfaceMessage
{
}

[Serializable, NetSerializable]
public sealed class ProgramBotStopMessage : BoundUserInterfaceMessage
{
}

[Serializable, NetSerializable]
public sealed class ProgramBotSetLoopMessage : BoundUserInterfaceMessage
{
    public bool Loop;

    public ProgramBotSetLoopMessage(bool loop)
    {
        Loop = loop;
    }
}
