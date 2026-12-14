// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using System;
using Friflo.Engine.ECS.Utils;

// ReSharper disable once CheckNamespace
namespace Friflo.Engine.ECS;

/// <summary>
/// For one entity: which indexes and relations hold it, and which link components point at it. One bit per component
/// type, by struct index, so every component type the schema can hold has a bit.
/// </summary>
/// <remarks>
/// Kept beside <see cref="EntityNode"/> and not in it: a node is read on almost every access to an entity, these
/// masks only when an indexed component, a link or a relation changes and when an entity is deleted.<br/>
/// They spare a delete from asking every index and every relation whether it holds the entity.
/// </remarks>
internal struct EntityNodeMasks
{
    /// <summary> A bit is set if the entity is in that <see cref="AbstractComponentIndex"/> or owns relations in that <see cref="AbstractEntityRelations"/>. </summary>
    internal BitSet isOwner;    // 32
    /// <summary> A bit is set if the entity is the target of that <see cref="ILinkComponent"/> or <see cref="ILinkRelation"/>. </summary>
    internal BitSet isLinked;   // 32
}

public partial class EntityStore
{
    /// <summary>
    /// Indexed by entity id. Empty until an entity is first put in an index, and grown to the node array's length when
    /// an id beyond it gets a bit. An entity has an entry worth reading only while its node carries
    /// <see cref="HasEventFlags.IsOwner"/> or <see cref="HasEventFlags.IsLinked"/>.
    /// </summary>
    private EntityNodeMasks[] nodeMasks = Array.Empty<EntityNodeMasks>();

    internal void SetOwner(int id, int structIndex)
    {
        MasksOf(id).isOwner.SetBit(structIndex);
        nodes[id].hasEvent |= HasEventFlags.IsOwner;
    }

    internal void ClearOwner(int id, int structIndex)
    {
        ref var node = ref nodes[id];
        if ((node.hasEvent & HasEventFlags.IsOwner) == 0) {
            return;
        }
        ref var mask = ref nodeMasks[id].isOwner;
        mask.ClearBit(structIndex);
        if (mask.IsDefault()) {
            node.hasEvent &= ~HasEventFlags.IsOwner;
        }
    }

    internal void SetLinked(int id, int structIndex)
    {
        MasksOf(id).isLinked.SetBit(structIndex);
        nodes[id].hasEvent |= HasEventFlags.IsLinked;
    }

    internal void ClearLinked(int id, int structIndex)
    {
        ref var node = ref nodes[id];
        if ((node.hasEvent & HasEventFlags.IsLinked) == 0) {
            return;
        }
        ref var mask = ref nodeMasks[id].isLinked;
        mask.ClearBit(structIndex);
        if (mask.IsDefault()) {
            node.hasEvent &= ~HasEventFlags.IsLinked;
        }
    }

    /// <summary> The indexes and relations holding the entity. Empty for an entity in none. </summary>
    internal BitSet OwnerMask(int id)
    {
        return (nodes[id].hasEvent & HasEventFlags.IsOwner) != 0 ? nodeMasks[id].isOwner : default;
    }

    /// <summary> The link components and link relations pointing at the entity. Empty for an entity nothing links to. </summary>
    internal BitSet LinkedMask(int id)
    {
        return (nodes[id].hasEvent & HasEventFlags.IsLinked) != 0 ? nodeMasks[id].isLinked : default;
    }

    /// <summary> Called when a node is reset, so a recycled id starts with no bits. </summary>
    private void ClearNodeMasks(int id, HasEventFlags flags)
    {
        if ((flags & (HasEventFlags.IsOwner | HasEventFlags.IsLinked)) != 0) {
            nodeMasks[id] = default;
        }
    }

    private ref EntityNodeMasks MasksOf(int id)
    {
        if (id >= nodeMasks.Length) {
            Array.Resize(ref nodeMasks, nodes.Length);
        }
        return ref nodeMasks[id];
    }
}
