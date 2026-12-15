// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using System.Text;

#if NETCOREAPP3_0_OR_GREATER
    using System.Runtime.Intrinsics;
#endif

// ReSharper disable ConvertToAutoProperty
namespace Friflo.Engine.ECS.Utils;

/// <summary>
/// A set of <see cref="BitCount"/> bits: one per component type, or per tag, by its index.
/// </summary>
/// <remarks>
/// Two 256-bit halves and not one 512-bit vector: every x64 CPU has the former, and where AVX-512 is missing a
/// 512-bit vector falls back to software.
/// </remarks>
[StructLayout(LayoutKind.Explicit)]
public partial struct BitSet
{
    /// <summary> The number of bits. Index 0 names no type, so a schema holds <see cref="MaxIndex"/> component types and as many tags. </summary>
    public const int BitCount = 512;

    /// <summary> The highest index a bit can have. </summary>
    public const int MaxIndex = BitCount - 1;

#if NETCOREAPP3_0_OR_GREATER
    [FieldOffset(00)] internal  Vector256<long> lower;      // 32   bits   0 .. 255
    [FieldOffset(32)] internal  Vector256<long> upper;      // 32   bits 256 .. 511
#endif
    [FieldOffset(00)] internal  long            l0;         // (8)
    [FieldOffset(08)] internal  long            l1;         // (8)
    [FieldOffset(16)] internal  long            l2;         // (8)
    [FieldOffset(24)] internal  long            l3;         // (8)
    [FieldOffset(32)] internal  long            l4;         // (8)
    [FieldOffset(40)] internal  long            l5;         // (8)
    [FieldOffset(48)] internal  long            l6;         // (8)
    [FieldOffset(56)] internal  long            l7;         // (8)

    public readonly          BitSetEnumerator    GetEnumerator() => new BitSetEnumerator(this);
    public readonly override string              ToString()      => AppendString(new StringBuilder()).ToString();

    public BitSet(int[] indices) {
        foreach (var index in indices) {
            SetBit(index);
        }
    }

    // hash distribution is probably not good. But executes fast. Leave it for now.
    public readonly int HashCode()
    {
        var l = l0 ^ l1 ^ l2 ^ l3 ^ l4 ^ l5 ^ l6 ^ l7;
        return unchecked((int)l) ^ (int)(l >> 32);
    }

    public void SetBit(int index)
    {
        switch (index >> 6) {
            case 0:     l0 |= 1L << (index & 63);     return;
            case 1:     l1 |= 1L << (index & 63);     return;
            case 2:     l2 |= 1L << (index & 63);     return;
            case 3:     l3 |= 1L << (index & 63);     return;
            case 4:     l4 |= 1L << (index & 63);     return;
            case 5:     l5 |= 1L << (index & 63);     return;
            case 6:     l6 |= 1L << (index & 63);     return;
            case 7:     l7 |= 1L << (index & 63);     return;
            default:    throw IndexOutOfRange(index);
        }
    }

    public void ClearBit(int index)
    {
        switch (index >> 6) {
            case 0:     l0 &= ~(1L << (index & 63));  return;
            case 1:     l1 &= ~(1L << (index & 63));  return;
            case 2:     l2 &= ~(1L << (index & 63));  return;
            case 3:     l3 &= ~(1L << (index & 63));  return;
            case 4:     l4 &= ~(1L << (index & 63));  return;
            case 5:     l5 &= ~(1L << (index & 63));  return;
            case 6:     l6 &= ~(1L << (index & 63));  return;
            case 7:     l7 &= ~(1L << (index & 63));  return;
            default:    throw IndexOutOfRange(index);
        }
    }

    public readonly bool Has(int index)
    {
        switch (index >> 6) {
            case 0:     return (l0 & (1L << (index & 63))) != 0;
            case 1:     return (l1 & (1L << (index & 63))) != 0;
            case 2:     return (l2 & (1L << (index & 63))) != 0;
            case 3:     return (l3 & (1L << (index & 63))) != 0;
            case 4:     return (l4 & (1L << (index & 63))) != 0;
            case 5:     return (l5 & (1L << (index & 63))) != 0;
            case 6:     return (l6 & (1L << (index & 63))) != 0;
            case 7:     return (l7 & (1L << (index & 63))) != 0;
            default:    return false;
        }
    }

    // A bit past the end used to land in the last word and name some other type. It is an error.
    private static System.ArgumentOutOfRangeException IndexOutOfRange(int index) {
        return new System.ArgumentOutOfRangeException(nameof(index), index, $"A bit set holds indexes 0 to {MaxIndex}.");
    }

    // The words up to the highest one that has a bit, the lowest first.
    private readonly StringBuilder AppendString(StringBuilder sb) {
        int last = l7 != 0 ? 7 : l6 != 0 ? 6 : l5 != 0 ? 5 : l4 != 0 ? 4 : l3 != 0 ? 3 : l2 != 0 ? 2 : l1 != 0 ? 1 : 0;
        sb.Append($"{l0:x16}");
        if (last >= 1) sb.Append($" {l1:x16}");
        if (last >= 2) sb.Append($" {l2:x16}");
        if (last >= 3) sb.Append($" {l3:x16}");
        if (last >= 4) sb.Append($" {l4:x16}");
        if (last >= 5) sb.Append($" {l5:x16}");
        if (last >= 6) sb.Append($" {l6:x16}");
        if (last >= 7) sb.Append($" {l7:x16}");
        return sb;
    }
}
