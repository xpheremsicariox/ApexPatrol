using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Rage;
using ApexPatrol.Infrastructure;

namespace ApexPatrol.Entities
{
    // All operations must run on the owning game fiber or a non-yielding duty callback.
    // The only admission path is a factory creating a NEW ApexPatrol entity.
    internal sealed class OwnedEntityRegistry
    {
        private sealed class Entry
        {
            internal Guid Id;
            internal Entity Entity;
            internal long Expires;
            internal bool PendingRelease;
            internal int Attempts;
        }

        private readonly Dictionary<Guid, Entry> entries = new Dictionary<Guid, Entry>();
        private readonly int limit;
        private readonly Func<Entity, bool> externallyProtected;
        private readonly int releaseRetries;
        private readonly int retentionLimitSeconds;
        private int reservations;
        private int sweepCursor;
        private bool closed;

        internal OwnedEntityRegistry(int limit, int retentionLimitSeconds, int releaseRetries, Func<Entity, bool> externallyProtected = null)
        {
            this.limit = limit;
            this.externallyProtected = externallyProtected;
            this.retentionLimitSeconds = retentionLimitSeconds;
            this.releaseRetries = releaseRetries;
        }

        internal int Count { get { return entries.Count + reservations; } }
        internal bool CanSpawn { get { return HasCapacity(1); } }
        internal bool HasCapacity(int slots) { return !closed && slots > 0 && slots <= limit - Count; }
        internal bool Owns(Guid id)
        {
            Entry entry;
            return !closed && entries.TryGetValue(id, out entry) && !entry.PendingRelease &&
                CommonServices.IsValid(entry.Entity) && !IsExternallyProtected(entry.Entity);
        }

        // Factories must not adopt world, player, LSPDFR or other plugin entities.
        // Factories must clean up any partially created objects if they throw.
        internal bool TrySpawn(Func<Entity> createNew, int lifetimeSeconds, out Guid id)
        {
            id = Guid.Empty;
            if (createNew == null || !CanSpawn) return false;
            reservations++;
            try
            {
                Entity entity = createNew();
                if (!CommonServices.IsValid(entity)) return false;
                if (entries.Values.Any(x => CommonServices.IsValid(x.Entity) && x.Entity.Handle == entity.Handle))
                {
                    Game.LogTrivial("[ApexPatrol] Duplicate entity registration rejected.");
                    return false;
                }
                id = Guid.NewGuid();
                var entry = new Entry { Id = id, Entity = entity, Expires = Deadline(lifetimeSeconds) };
                entries.Add(id, entry);
                if (closed)
                {
                    entry.PendingRelease = true;
                    Release(entry, true);
                    id = Guid.Empty;
                    return false;
                }
                return true;
            }
            catch (Exception ex)
            {
                Game.LogTrivial("[ApexPatrol] Entity creation failed: " + ex.Message);
                return false;
            }
            finally { reservations--; }
        }

        // Renew a bounded lease while an incident still needs a suspect/witness.
        internal bool Retain(Guid id, int seconds)
        {
            Entry entry;
            if (closed || !entries.TryGetValue(id, out entry) || entry.PendingRelease ||
                !CommonServices.IsValid(entry.Entity) || IsExternallyProtected(entry.Entity)) return false;
            entry.Expires = Math.Max(entry.Expires, Deadline(seconds));
            return true;
        }

        // Ownership handoff: call BEFORE another plugin or the player takes control.
        // Never dismiss or delete an entity after handing it off.
        internal bool Transfer(Guid id)
        {
            return entries.Remove(id);
        }

        internal bool RequestRelease(Guid id)
        {
            Entry entry;
            if (!entries.TryGetValue(id, out entry)) return false;
            entry.PendingRelease = true;
            return true;
        }

        internal void Sweep(int budget)
        {
            if (closed) return;
            long now = Stopwatch.GetTimestamp();
            Entry[] snapshot = entries.Values.ToArray();
            if (snapshot.Length == 0) { sweepCursor = 0; return; }
            int start = sweepCursor % snapshot.Length;
            int count = Math.Min(Math.Max(0, budget), snapshot.Length);
            for (int i = 0; i < count; i++)
            {
                Entry entry = snapshot[(start + i) % snapshot.Length];
                if (!entries.ContainsKey(entry.Id)) continue;
                try
                {
                    if (!CommonServices.IsValid(entry.Entity) || IsExternallyProtected(entry.Entity)) { entries.Remove(entry.Id); continue; }
                    if (entry.Entity is Ped ped && CommonServices.IsInCustody(ped))
                    { entries.Remove(entry.Id); continue; }
                    if (entry.PendingRelease || now >= entry.Expires)
                    {
                        entry.PendingRelease = true;
                        Release(entry, false);
                    }
                }
                catch (Exception ex)
                {
                    entries.Remove(entry.Id);
                    Game.LogTrivial("[ApexPatrol] Entity ownership uncertain; relinquished: " + ex.Message);
                }
            }
            sweepCursor = (start + count) % snapshot.Length;
        }

        internal void Close()
        {
            if (closed) return;
            closed = true;
            // Bounded by the session cap; no sleeps, no world scans.
            foreach (Entry entry in entries.Values.ToArray())
            {
                entry.PendingRelease = true;
                Release(entry, true);
            }
        }

        private bool IsExternallyProtected(Entity entity)
        {
            return externallyProtected != null && externallyProtected(entity);
        }

        private long Deadline(int seconds)
        {
            int bounded = Math.Max(1, Math.Min(retentionLimitSeconds, seconds));
            return Stopwatch.GetTimestamp() + (long)bounded * Stopwatch.Frequency;
        }

        private void Release(Entry entry, bool shutdown)
        {
            try
            {
                Entity entity = entry.Entity;
                if (CommonServices.IsValid(entity) && !IsExternallyProtected(entity))
                {
                    // Never force-delete. Never release the player or a player-occupied vehicle.
                    Ped player = Game.LocalPlayer.Character;
                    if (player != null && player.Exists())
                    {
                        if (entity.Handle == player.Handle ||
                            (entity is Vehicle && player.IsInAnyVehicle(false) &&
                             player.CurrentVehicle != null && player.CurrentVehicle.Exists() &&
                             player.CurrentVehicle.Handle == entity.Handle))
                        {
                            entries.Remove(entry.Id);
                            return;
                        }
                    }
                    if (entity is Ped ped && CommonServices.IsInCustody(ped))
                    {
                        entries.Remove(entry.Id);
                        return;
                    }
                    entity.Dismiss();
                }
                entries.Remove(entry.Id);
            }
            catch (Exception ex)
            {
                entry.Attempts++;
                if (shutdown || entry.Attempts >= releaseRetries)
                {
                    // Fail open rather than force-delete an uncertain game entity.
                    entries.Remove(entry.Id);
                    Game.LogTrivial("[ApexPatrol] Release abandoned; engine cleanup may be required: " + ex.Message);
                }
                else Game.LogTrivial("[ApexPatrol] Release retry scheduled: " + ex.Message);
            }
        }
    }
}
