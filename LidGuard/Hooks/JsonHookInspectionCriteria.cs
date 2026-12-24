using System.Text.Json.Nodes;

namespace LidGuard.Hooks;

internal sealed class JsonHookInspectionCriteria
{
    public required string ProviderDisplayName { get; init; }

    public required string HookEventName { get; init; }

    /// <summary>Property names that may hold the event, in lookup order. Used only for flat hook definitions.</summary>
    public IEnumerable<string> SupportedHookEventNames { get; init; } = [];

    public required string ExpectedMatcher { get; init; }

    public required Func<JsonObject, bool> IsManagedHookDefinition { get; init; }

    public required Func<JsonObject, bool> HasExpectedCommand { get; init; }

    /// <summary>Checks the shell of a nested hook definition. Flat hook definitions always report an expected shell.</summary>
    public Func<JsonObject, bool> HasExpectedShell { get; init; } = _ => true;
}
