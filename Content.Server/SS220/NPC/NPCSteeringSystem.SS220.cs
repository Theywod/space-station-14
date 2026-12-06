// © SS220, An EULA/CLA with a hosting restriction, full text: https://raw.githubusercontent.com/SerbiaStrong-220/space-station-14/master/CLA.txt

using Content.Server.NPC.Components;
using Robust.Shared.Map;

namespace Content.Server.NPC.Systems;

public sealed partial class NPCSteeringSystem
{
    public NPCSteeringComponent Register(EntityUid uid, EntityCoordinates coordinates, float arrivalRange)
    {
        var steering = Register(uid, coordinates);
        steering.Range = arrivalRange;
        return steering;
    }
}
