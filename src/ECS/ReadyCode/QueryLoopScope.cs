namespace Friflo.Engine.ECS;

/// <summary>
/// A loop over an <see cref="EntityStoreBase"/> opened with <see cref="EntityStoreBase.OpenQueryLoop"/>.
/// Structural changes to the store throw a <see cref="StructuralChangeException"/> until it is disposed.
/// </summary>
public ref struct QueryLoopScope
{
    private EntityStoreBase store;

    internal QueryLoopScope(EntityStoreBase store) {
        this.store = store;
    }

    /// <summary>Close the loop. A second call, or a call on a default scope, does nothing.</summary>
    public void Dispose() {
        var localStore = store;
        if (localStore == null) {
            return;
        }
        store = null;
        localStore.ExitQueryLoop();
    }
}
