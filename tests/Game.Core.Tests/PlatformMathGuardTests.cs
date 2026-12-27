using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Metadata;
using Xunit;

namespace Game.Core.Tests;

/// <summary>
/// The simulation must give the same bits on every platform, so Core may call only the maths that IEEE 754 fixes. This reads the list of
/// outside members the compiled assembly refers to: a call cannot hide behind a <c>using static</c> or an alias, and a comment cannot set
/// it off. What is allowed is listed, not what is banned, so a function nobody thought of is refused until someone adds it here.
/// </summary>
public class PlatformMathGuardTests
{
    /// <summary>Exact on every platform: rounding, comparisons, signs, square root and the exact remainder.</summary>
    static readonly string[] ExactMaths = ["Abs", "Ceiling", "Clamp", "CopySign", "Floor", "IEEERemainder", "Max", "Min", "Round", "Sign", "Sqrt", "Truncate"];

    /// <summary>The number types carry functions of their own (float.Sin and the like); these are the exact ones.</summary>
    static readonly string[] ExactOnNumbers = ["CompareTo", "Equals", "GetHashCode", "IsFinite", "IsInfinity", "IsNaN", "IsNegative", "Parse", "ToString", "TryParse"];

    static readonly Dictionary<string, string[]> Restricted = new()
    {
        [typeof(Math).FullName!] = ExactMaths,
        [typeof(MathF).FullName!] = ExactMaths,
        [typeof(float).FullName!] = ExactOnNumbers,
        [typeof(double).FullName!] = ExactOnNumbers,
        [typeof(Half).FullName!] = ExactOnNumbers,
    };

    /// <summary>Vectors, matrices and hardware instructions, whose results depend on the processor or call the C library.</summary>
    static readonly string[] BannedNamespaces = ["System.Numerics", "System.Runtime.Intrinsics", "Microsoft.Xna.Framework"];

    /// <summary>The calls in <paramref name="assembly"/> that the rule above refuses, each as "Type.Member".</summary>
    static unsafe List<string> RefusedCallsIn(Assembly assembly)
    {
        Assert.True(assembly.TryGetRawMetadata(out byte* start, out int length), $"no metadata for {assembly.GetName().Name}");
        var reader = new MetadataReader(start, length);
        var refused = new List<string>();
        foreach (var handle in reader.MemberReferences)
        {
            var member = reader.GetMemberReference(handle);
            if (member.Parent.Kind != HandleKind.TypeReference) continue; // a generic type's member: none of the types above is generic
            var type = reader.GetTypeReference((TypeReferenceHandle)member.Parent);
            string space = reader.GetString(type.Namespace), name = reader.GetString(member.Name);
            string fullName = $"{space}.{reader.GetString(type.Name)}";
            bool banned = BannedNamespaces.Any(space.StartsWith) || (Restricted.TryGetValue(fullName, out var exact) && !exact.Contains(name));
            if (banned) refused.Add($"{fullName}.{name}");
        }
        return refused;
    }

    // Breaks if Core calls a function whose result may differ between platforms; the message names it. Use DeterministicMath, or write
    // the function there. A call that is exact everywhere goes in the list above, with the reason.
    [Fact]
    public void Core_calls_no_maths_that_differs_between_platforms()
    {
        var refused = RefusedCallsIn(typeof(World).Assembly);
        Assert.True(refused.Count == 0, $"Game.Core calls {string.Join(", ", refused)}: not the same on every platform (see DeterministicMath)");
    }

    // Breaks if the guard stops seeing calls, so that it would pass whatever Core did. These tests call the C library on purpose.
    [Fact]
    public void The_guard_sees_a_call_to_the_C_library()
    {
        var refused = RefusedCallsIn(typeof(PlatformMathGuardTests).Assembly);
        Assert.Contains($"{typeof(Math).FullName}.{nameof(Math.Atan2)}", refused);
    }
}
