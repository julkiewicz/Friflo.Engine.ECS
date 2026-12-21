using System;
using Friflo.Engine.ECS;
using Friflo.Engine.ECS.Serialize;
using NUnit.Framework;
using Tests.ECS.Relations;

// ReSharper disable InconsistentNaming
namespace Tests.ECS.Arch {

/// <summary>
/// Every structural change throws a <see cref="StructuralChangeException"/> while a loop over the store is open:
/// one of Friflo's query loops, or a loop marked with <see cref="EntityStoreBase.OpenQueryLoop"/>.
/// </summary>
public static class Test_StructuralChangeGuard
{
    /// <summary>A store with one entity, so a <c>Query&lt;Position&gt;</c> loop runs exactly once.</summary>
    private static EntityStore CreateStore() {
        var store = new EntityStore();
        store.CreateEntity(new Position());
        return store;
    }

    /// <summary>
    /// <paramref name="change"/> throws inside a Friflo query loop and inside an <see cref="EntityStoreBase.OpenQueryLoop"/>
    /// scope, leaves the entity count unchanged, and succeeds once both are closed.
    /// </summary>
    private static void AssertGuarded(EntityStoreBase store, Action change)
    {
        var count = store.Count;
        int loops = 0;
        foreach (var _ in store.Query<Position>().Chunks) {
            loops++;
            Assert.Throws<StructuralChangeException>(() => change());
        }
        Assert.AreEqual(1, loops);
        Assert.AreEqual(count, store.Count);
        {
            using var loop = store.OpenQueryLoop();
            Assert.Throws<StructuralChangeException>(() => change());
        }
        Assert.AreEqual(count, store.Count);
        change();
    }

    // --- create
    [Test]
    public static void Test_StructuralChangeGuard_CreateEntity() {
        var store = CreateStore();
        AssertGuarded(store, () => store.CreateEntity());
        Assert.AreEqual(2, store.Count);
    }

    [Test]
    public static void Test_StructuralChangeGuard_CreateEntity_id() {
        var store = CreateStore();
        AssertGuarded(store, () => store.CreateEntity(100));
        Assert.IsFalse(store.GetEntityById(100).IsNull);
        Assert.AreEqual(2, store.Count);
    }

    [Test]
    public static void Test_StructuralChangeGuard_CreateEntity_components() {
        var store = CreateStore();
        AssertGuarded(store, () => store.CreateEntity(new Position(), new Rotation()));
        Assert.AreEqual(2, store.Count);
    }

    [Test]
    public static void Test_StructuralChangeGuard_Archetype_CreateEntity() {
        var store       = CreateStore();
        var archetype   = store.GetArchetype(ComponentTypes.Get<Rotation>());
        AssertGuarded(store, () => archetype.CreateEntity());
        Assert.AreEqual(1, archetype.Count);
    }

    [Test]
    public static void Test_StructuralChangeGuard_Archetype_CreateEntities() {
        var store       = CreateStore();
        var archetype   = store.GetArchetype(ComponentTypes.Get<Rotation>());
        AssertGuarded(store, () => archetype.CreateEntities(10));
        Assert.AreEqual(10, archetype.Count);
    }

    [Test]
    public static void Test_StructuralChangeGuard_CreateEntityBatch() {
        var store = CreateStore();
        AssertGuarded(store, () => store.Batch().Add(new Rotation()).CreateEntity());
        Assert.AreEqual(2, store.Count);
    }

    [Test]
    public static void Test_StructuralChangeGuard_CloneEntity() {
        var store   = CreateStore();
        var source  = store.CreateEntity(new Rotation());
        AssertGuarded(store, () => store.CloneEntity(source));
        Assert.AreEqual(3, store.Count);
    }

    // --- delete
    [Test]
    public static void Test_StructuralChangeGuard_DeleteEntity() {
        var store   = CreateStore();
        var entity  = store.CreateEntity(new Rotation());
        AssertGuarded(store, () => entity.DeleteEntity());
        Assert.IsTrue(entity.IsNull);
        Assert.AreEqual(1, store.Count);
    }

    // --- components
    [Test]
    public static void Test_StructuralChangeGuard_AddComponent() {
        var store   = CreateStore();
        var entity  = store.CreateEntity();
        AssertGuarded(store, () => entity.AddComponent(new Rotation()));
        Assert.IsTrue(entity.HasComponent<Rotation>());
    }

    [Test]
    public static void Test_StructuralChangeGuard_RemoveComponent() {
        var store   = CreateStore();
        var entity  = store.CreateEntity(new Rotation());
        AssertGuarded(store, () => entity.RemoveComponent<Rotation>());
        Assert.IsFalse(entity.HasComponent<Rotation>());
    }

    [Test]
    public static void Test_StructuralChangeGuard_Add_components() {
        var store   = CreateStore();
        var entity  = store.CreateEntity();
        AssertGuarded(store, () => entity.Add(new Rotation(), new Scale3()));
        Assert.IsTrue(entity.HasComponent<Scale3>());
    }

    [Test]
    public static void Test_StructuralChangeGuard_Remove_components() {
        var store   = CreateStore();
        var entity  = store.CreateEntity(new Rotation(), new Scale3());
        AssertGuarded(store, () => entity.Remove<Rotation, Scale3>());
        Assert.IsFalse(entity.HasComponent<Scale3>());
    }

    // --- tags
    [Test]
    public static void Test_StructuralChangeGuard_AddTag() {
        var store   = CreateStore();
        var entity  = store.CreateEntity();
        AssertGuarded(store, () => entity.AddTag<TestTag>());
        Assert.IsTrue(entity.Tags.Has<TestTag>());
    }

    [Test]
    public static void Test_StructuralChangeGuard_RemoveTag() {
        var store   = CreateStore();
        var entity  = store.CreateEntity(Tags.Get<TestTag>());
        AssertGuarded(store, () => entity.RemoveTag<TestTag>());
        Assert.IsFalse(entity.Tags.Has<TestTag>());
    }

    // --- batch, command buffer, copy, data entity
    [Test]
    public static void Test_StructuralChangeGuard_EntityBatch() {
        var store   = CreateStore();
        var entity  = store.CreateEntity();
        AssertGuarded(store, () => new EntityBatch().Add(new Rotation()).ApplyTo(entity));
        Assert.IsTrue(entity.HasComponent<Rotation>());
    }

    [Test]
    public static void Test_StructuralChangeGuard_CommandBuffer_Playback() {
        var store   = CreateStore();
        var buffer  = store.GetCommandBuffer();
        buffer.CreateEntity();
        AssertGuarded(store, () => buffer.Playback());
        Assert.AreEqual(2, store.Count);
    }

    [Test]
    public static void Test_StructuralChangeGuard_CopyEntity() {
        var store   = CreateStore();
        var source  = store.CreateEntity(new Rotation());
        var target  = store.CreateEntity();
        AssertGuarded(store, () => EntityStore.CopyEntity(source, target));
        Assert.IsTrue(target.HasComponent<Rotation>());
    }

    [Test]
    public static void Test_StructuralChangeGuard_DataEntityToEntity() {
        var store       = CreateStore();
        var converter   = EntityConverter.Default;
        AssertGuarded(store, () => converter.DataEntityToEntity(new DataEntity { pid = 100 }, store, out _));
        Assert.AreEqual(2, store.Count);
    }

    // --- relations
    [Test]
    public static void Test_StructuralChangeGuard_AddRelation() {
        var store   = CreateStore();
        var entity  = store.CreateEntity();
        AssertGuarded(store, () => entity.AddRelation(new IntRelation { value = 1 }));
        Assert.AreEqual(1, entity.GetRelations<IntRelation>().Length);
    }

    [Test]
    public static void Test_StructuralChangeGuard_RemoveRelation() {
        var store   = CreateStore();
        var entity  = store.CreateEntity();
        entity.AddRelation(new IntRelation { value = 1 });
        entity.AddRelation(new IntRelation { value = 2 });
        AssertGuarded(store, () => entity.RemoveRelation<IntRelation, int>(1));
        Assert.AreEqual(1, entity.GetRelations<IntRelation>().Length);
        Assert.AreEqual(2, entity.GetRelation<IntRelation, int>(2).value);
    }

    // --- capacity
    [Test]
    public static void Test_StructuralChangeGuard_EnsureCapacity() {
        var store       = CreateStore();
        var archetype   = store.GetArchetype(ComponentTypes.Get<Rotation>());
        var capacity    = archetype.Capacity;
        AssertGuarded(store, () => archetype.EnsureCapacity(capacity + 1));
        Assert.Greater(archetype.Capacity, capacity);

        // not structural: the capacity is already there
        using var loop = store.OpenQueryLoop();
        archetype.EnsureCapacity(1);
    }

    // --- RawEntityStore
    [Test]
    public static void Test_StructuralChangeGuard_RawEntityStore() {
        var store       = new RawEntityStore();
        var archetype   = store.GetArchetype(ComponentTypes.Get<Position>());
        var id          = store.CreateEntity(archetype);
        AssertGuarded(store, () => store.CreateEntity(archetype));
        AssertGuarded(store, () => store.DeleteEntity(id));
        Assert.AreEqual(1, store.Count);
    }

    // --- scope behaviour
    [Test]
    public static void Test_StructuralChangeGuard_scope_closed() {
        var store = CreateStore();
        {
            using var loop = store.OpenQueryLoop();
        }
        store.CreateEntity().AddComponent(new Rotation());
        Assert.AreEqual(2, store.Count);
    }

    [Test]
    public static void Test_StructuralChangeGuard_nested_scopes() {
        var store = CreateStore();
        using (store.OpenQueryLoop()) {
            using (store.OpenQueryLoop()) {
                Assert.Throws<StructuralChangeException>(() => store.CreateEntity());
            }
            // outer scope still open
            Assert.Throws<StructuralChangeException>(() => store.CreateEntity());

            // a Friflo loop nested in the scope, and a scope nested in the loop
            foreach (var _ in store.Query<Position>().Chunks) {
                using var inner = store.OpenQueryLoop();
                Assert.Throws<StructuralChangeException>(() => store.CreateEntity());
            }
            Assert.Throws<StructuralChangeException>(() => store.CreateEntity());
        }
        store.CreateEntity();
        Assert.AreEqual(2, store.Count);
    }

    [Test]
    public static void Test_StructuralChangeGuard_method_pair() {
        var store = CreateStore();
        store.EnterQueryLoop();
        store.EnterQueryLoop();
        Assert.Throws<StructuralChangeException>(() => store.CreateEntity());
        store.ExitQueryLoop();
        Assert.Throws<StructuralChangeException>(() => store.CreateEntity());
        store.ExitQueryLoop();
        store.CreateEntity();

        var e = Assert.Throws<InvalidOperationException>(() => store.ExitQueryLoop());
        Assert.AreEqual("ExitQueryLoop() without an open query loop", e!.Message);
        // the failed exit left the counter at zero
        store.CreateEntity();
        Assert.AreEqual(3, store.Count);
    }

    [Test]
    public static void Test_StructuralChangeGuard_exception_in_scope() {
        var store = CreateStore();
        Assert.Throws<ArgumentException>(() => {
            using var loop = store.OpenQueryLoop();
            throw new ArgumentException("in scope");
        });
        // the scope closed on the way out: the counter is balanced
        store.CreateEntity();
        Assert.Throws<InvalidOperationException>(() => store.ExitQueryLoop());
    }

    [Test]
    public static void Test_StructuralChangeGuard_dispose_twice() {
        var store   = CreateStore();
        var loop    = store.OpenQueryLoop();
        loop.Dispose();
        loop.Dispose();
        default(QueryLoopScope).Dispose();
        store.CreateEntity();
        Assert.Throws<InvalidOperationException>(() => store.ExitQueryLoop());
    }

    /// <summary>A query with <see cref="ArchetypeQuery.ThrowOnStructuralChange"/> = false opts its own loops out, not a scope.</summary>
    [Test]
    public static void Test_StructuralChangeGuard_ThrowOnStructuralChange_false() {
        var store = CreateStore();
        var query = store.Query<Position>();
        query.ThrowOnStructuralChange = false;
        foreach (var _ in query.Chunks) {
            store.CreateEntity().DeleteEntity();
            using var loop = store.OpenQueryLoop();
            Assert.Throws<StructuralChangeException>(() => store.CreateEntity());
        }
        Assert.AreEqual(1, store.Count);
    }

    /// <summary>Reads, component writes and recording into a command buffer are not structural.</summary>
    [Test]
    public static void Test_StructuralChangeGuard_not_structural() {
        var store   = CreateStore();
        var entity  = store.CreateEntity(new Position());
        var buffer  = store.GetCommandBuffer();
        using var loop = store.OpenQueryLoop();
        entity.GetComponent<Position>().x = 42;
        Assert.AreEqual(42, entity.GetComponent<Position>().x);
        buffer.CreateEntity();
        buffer.DeleteEntity(entity.Id);
        Assert.AreEqual(2, store.Count);
    }
}

}
