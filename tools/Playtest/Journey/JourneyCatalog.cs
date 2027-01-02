using System;
using System.Collections.Generic;
using System.Linq;

namespace Playtest.Journey;

/// <summary>Every journey there is: each class of this tool that implements <see cref="IJourney"/>, so that none is listed by hand.</summary>
public static class JourneyCatalog
{
    /// <summary>A new one of each, as one serves one run, in the order of their ids.</summary>
    public static IReadOnlyList<IJourney> All() => typeof(IJourney).Assembly.GetTypes()
        .Where(type => type.IsClass && !type.IsAbstract && type.IsAssignableTo(typeof(IJourney)))
        .Select(type => (IJourney)Activator.CreateInstance(type)!)
        .OrderBy(journey => journey.Id, StringComparer.Ordinal)
        .ToArray();
}
