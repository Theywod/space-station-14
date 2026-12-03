// © SS220, An EULA/CLA with a hosting restriction, full text: https://raw.githubusercontent.com/SerbiaStrong-220/space-station-14/master/CLA.txt

namespace Content.Server.SS220.ProgramBot;

/// <summary>
/// Marks bots with a running, unpaused program so <see cref="ProgramBotSystem"/> updates only those bots each tick.
/// </summary>
[RegisterComponent]
public sealed partial class ActiveProgramBotComponent : Component
{
}
