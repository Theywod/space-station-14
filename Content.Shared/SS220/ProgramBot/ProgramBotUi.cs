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
    [DataField]
    public ProgramStepType Type;

    [DataField]
    public int X;

    [DataField]
    public int Y;

    [DataField]
    public int Duration;

    [DataField]
    public int Amount;

    [DataField]
    public string Announcement = string.Empty;

    public static bool FitsAnnouncementField(string text, int maxLength)
    {
        var length = 0;
        foreach (var rune in text.EnumerateRunes())
        {
            if (++length > maxLength || Rune.IsControl(rune) || rune.Value is 0x2028 or 0x2029)
                return false;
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
    public ProgramStep[] Steps;
    public bool Running;
    public bool Paused;
    public bool Loop;
    public int CurrentStep;
    public int ErrorStep;
    public int MaxSteps;
    public int MaxAnnouncementLength;
    public bool CanDrop;
    public bool CanPour;
    public bool CanCollect;

    public ProgramBotBuiState(
        ProgramStep[] steps,
        bool running,
        bool paused,
        bool loop,
        int currentStep,
        int errorStep,
        int maxSteps,
        int maxAnnouncementLength,
        bool canDrop,
        bool canPour,
        bool canCollect)
    {
        Steps = steps;
        Running = running;
        Paused = paused;
        Loop = loop;
        CurrentStep = currentStep;
        ErrorStep = errorStep;
        MaxSteps = maxSteps;
        MaxAnnouncementLength = maxAnnouncementLength;
        CanDrop = canDrop;
        CanPour = canPour;
        CanCollect = canCollect;
    }
}

[Serializable, NetSerializable]
public sealed class ProgramBotAddStepMessage : BoundUserInterfaceMessage
{
    public ProgramStepType Type;
    public int X;
    public int Y;
    public int Duration;
    public int Amount;
    public string Announcement;

    public ProgramBotAddStepMessage(ProgramStepType type, int x, int y, int duration, int amount, string announcement = "")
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

    public ProgramBotRemoveStepMessage(int index)
    {
        Index = index;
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
