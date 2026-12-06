// © SS220, An EULA/CLA with a hosting restriction, full text: https://raw.githubusercontent.com/SerbiaStrong-220/space-station-14/master/CLA.txt

using System;
using Robust.Shared.Serialization;

namespace Content.Shared.SS220.ProgramBot;

[Serializable, NetSerializable]
public enum ProgramStepType : byte
{
    MoveToCoordinates,
    MoveByOffset,
    Wait,
    DropContents,
    PourContents,
    Announce,
    Collect,
    WaitForSignal
}
