// © SS220, An EULA/CLA with a hosting restriction, full text: https://raw.githubusercontent.com/SerbiaStrong-220/space-station-14/master/CLA.txt

namespace Content.Server.SS220.ProgramBot;

/// <summary>
/// Added when a program starts or resumes. The marker can remain on paused or stopped bots;
/// <see cref="ProgramBotSystem"/> checks <see cref="ProgramBotComponent.IsRunning"/> and
/// <see cref="ProgramBotComponent.Paused"/> before updating.
/// </summary>
[RegisterComponent]
public sealed partial class ActiveProgramBotComponent : Component
{
}
