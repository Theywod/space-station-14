// © SS220, An EULA/CLA with a hosting restriction, full text: https://raw.githubusercontent.com/SerbiaStrong-220/space-station-14/master/CLA.txt

using System.Buffers;
using Content.Server.Chat.Systems;
using Content.Server.Fluids.EntitySystems;
using Content.Shared.Chat;
using Content.Shared.Chemistry.EntitySystems;
using Content.Shared.FixedPoint;
using Content.Shared.Interaction;
using Content.Shared.Item;
using Content.Shared.SS220.ProgramBot;
using Content.Shared.Storage;
using Content.Shared.Storage.EntitySystems;
using Robust.Shared.Containers;

namespace Content.Server.SS220.ProgramBot;

public sealed partial class ProgramBotSystem
{
    private const string TankSolution = "tank";
    private static readonly TimeSpan AnnouncementInterval = TimeSpan.FromSeconds(5);

    [Dependency] private ChatSystem _chat = default!;
    [Dependency] private EntityLookupSystem _lookup = default!;
    [Dependency] private SharedInteractionSystem _interaction = default!;
    [Dependency] private SharedStorageSystem _storage = default!;
    [Dependency] private SharedContainerSystem _container = default!;
    [Dependency] private SharedSolutionContainerSystem _solution = default!;
    [Dependency] private PuddleSystem _puddle = default!;

    private EntityQuery<StorageComponent> _storageQuery;
    private EntityQuery<ItemComponent> _itemQuery;
    private readonly HashSet<EntityUid> _collectionCandidates = new();

    private void InitializeActions()
    {
        _storageQuery = GetEntityQuery<StorageComponent>();
        _itemQuery = GetEntityQuery<ItemComponent>();
    }

    private bool HasTank(EntityUid uid)
    {
        return _solution.TryGetSolution(uid, TankSolution, out _);
    }

    private void UpdateAnnouncement(Entity<ProgramBotComponent> ent, ProgramStep step)
    {
        if (_timing.CurTime < ent.Comp.NextAnnouncementTime)
            return;

        if (!ProgramStep.IsValidAnnouncement(step.Announcement, ent.Comp.MaxAnnouncementLength))
        {
            FailStep(ent, "invalid announcement text");
            return;
        }

        ent.Comp.NextAnnouncementTime = _timing.CurTime + AnnouncementInterval;
        _chat.TrySendInGameICMessage(ent.Owner, step.Announcement, InGameICChatType.Speak, ChatTransmitRange.Normal, checkRadioPrefix: false);
        CompleteStep(ent);
    }

    private void UpdateCollection(Entity<ProgramBotComponent> ent)
    {
        if (_timing.CurTime < ent.Comp.NextCollectionTime)
            return;

        if (!_storageQuery.TryGetComponent(ent.Owner, out var storage) || !storage.AreaInsert)
        {
            FailStep(ent, "storage does not support area pickup");
            return;
        }

        ent.Comp.NextCollectionTime = _timing.CurTime + storage.QuickInsertCooldown;
        if (!_container.IsEntityInContainer(ent.Owner))
            CollectNearbyItems((ent.Owner, storage));

        CompleteStep(ent);
    }

    private void CollectNearbyItems(Entity<StorageComponent> ent)
    {
        _collectionCandidates.Clear();
        _lookup.GetEntitiesInRange(ent.Owner, ent.Comp.AreaInsertRadius, _collectionCandidates, LookupFlags.Dynamic | LookupFlags.Sundries);

        var collected = 0;
        foreach (var uid in _collectionCandidates)
        {
            if (collected >= StorageComponent.AreaPickupLimit)
                break;

            if (uid == ent.Owner || TerminatingOrDeleted(uid) ||
                _container.IsEntityInContainer(uid) ||
                !_itemQuery.TryGetComponent(uid, out var item) ||
                !_storage.CanInsert(ent.Owner, uid, out _, ent.Comp, item) ||
                !_interaction.InRangeUnobstructed(ent.Owner, uid))
            {
                continue;
            }

            if (_storage.Insert(ent.Owner, uid, out _, storageComp: ent.Comp, playSound: false))
                collected++;
        }
    }

    private bool TryDropStorageContents(Entity<ProgramBotComponent> ent, out int remaining)
    {
        remaining = 0;
        if (!_storageQuery.TryGetComponent(ent.Owner, out var storage))
            return false;

        var container = storage.Container;
        var count = container.Count;
        if (count == 0)
            return true;

        var coords = Transform(ent.Owner).Coordinates;
        var items = ArrayPool<EntityUid>.Shared.Rent(count);
        try
        {
            for (var i = 0; i < count; i++)
                items[i] = container.ContainedEntities[i];

            var success = true;
            for (var i = 0; i < count; i++)
            {
                var item = items[i];
                if (!TerminatingOrDeleted(item))
                    success &= _container.Remove(item, container, destination: coords);
            }

            remaining = container.Count;
            return success || remaining == 0;
        }
        finally
        {
            ArrayPool<EntityUid>.Shared.Return(items);
        }
    }

    private bool TryPourLiquid(Entity<ProgramBotComponent> ent, int amount)
    {
        if (amount <= 0 || !_solution.TryGetSolution(ent.Owner, TankSolution, out var solutionEnt, out var solution))
            return false;

        var volume = solution.Volume;
        if (volume <= 0)
            return true;

        var quantity = amount >= volume.Double() ? volume : FixedPoint2.New(amount);
        var spilled = _solution.SplitSolution(solutionEnt.Value, quantity);
        // Like the bucket's spill verb, pouring consumes the liquid even when no puddle forms.
        _puddle.TrySpillAt(Transform(ent.Owner).Coordinates, spilled, out _);
        return true;
    }
}
