// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

#if NETCOREAPP3_0_OR_GREATER
    using System.Numerics;
#endif

// ReSharper disable ConvertToAutoProperty
namespace Friflo.Engine.ECS.Utils;

public partial struct BitSet
{
    // ------------------------------ IsDefault() - Equals() ------------------------------
#if NETCOREAPP3_0_OR_GREATER
    internal bool IsDefault() {
        return lower.Equals(default) && upper.Equals(default);
    }

    internal bool Equals(in BitSet other) {
        return lower.Equals(other.lower) && upper.Equals(other.upper);
    }

    public readonly int GetBitCount() {
        return
            BitOperations.PopCount((ulong)l0) +
            BitOperations.PopCount((ulong)l1) +
            BitOperations.PopCount((ulong)l2) +
            BitOperations.PopCount((ulong)l3) +
            BitOperations.PopCount((ulong)l4) +
            BitOperations.PopCount((ulong)l5) +
            BitOperations.PopCount((ulong)l6) +
            BitOperations.PopCount((ulong)l7);
    }
#endif

    // ------------------------------------ bit operations ------------------------------------
#if NET7_0_OR_GREATER
    public readonly bool HasAll(in BitSet bitSet)
    {
        return (lower & bitSet.lower) == bitSet.lower && (upper & bitSet.upper) == bitSet.upper;
    }

    public readonly bool HasAny(in BitSet bitSet)
    {
        return !(lower & bitSet.lower).Equals(default) || !(upper & bitSet.upper).Equals(default);
    }

    internal void Add (in BitSet right) {
        lower |= right.lower;
        upper |= right.upper;
    }

    internal void Remove (in BitSet right) {
        lower &= ~right.lower;
        upper &= ~right.upper;
    }

    internal static BitSet Add (in BitSet left, in BitSet right) {
        return new BitSet {
            lower = left.lower | right.lower,
            upper = left.upper | right.upper
        };
    }

    internal static BitSet Remove (in BitSet left, in BitSet right) {
        return new BitSet {
            lower = left.lower & ~right.lower,
            upper = left.upper & ~right.upper
        };
    }

    internal static BitSet Added (in BitSet left, in BitSet right) {
        return new BitSet {
            lower = ~left.lower & right.lower,
            upper = ~left.upper & right.upper
        };
    }

    internal static BitSet Removed (in BitSet left, in BitSet right) {
        return new BitSet {
            lower = left.lower & ~right.lower,
            upper = left.upper & ~right.upper
        };
    }

    internal static BitSet Changed (in BitSet left, in BitSet right) {
        return new BitSet {
            lower = left.lower ^ right.lower,
            upper = left.upper ^ right.upper
        };
    }

    internal static BitSet Intersect (in BitSet left, in BitSet right) {
        return new BitSet {
            lower = left.lower & right.lower,
            upper = left.upper & right.upper
        };
    }
#endif
}
