using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bpmn.Semantics;

/// <summary>The escalation payload shape: the required matching <c>code</c> and an optional display <c>name</c>.</summary>
internal sealed record EscalationPayloadShape(string Code, string? Name = null);

/// <summary>
/// Source-generated serialization for <see cref="EscalationPayloadShape"/>, so that building a payload needs no
/// reflection and the interpreter stays usable in trimmed and Native AOT applications.
/// </summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(EscalationPayloadShape))]
internal sealed partial class EscalationPayloadJsonContext : JsonSerializerContext;
