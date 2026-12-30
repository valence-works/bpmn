using System.Text.Json.Serialization;

namespace Bpmn.Model;

/// <summary>
/// Source-generated serialization for the values <see cref="BpmnValue"/> builds itself. The reflection-based
/// serializer works on the JIT, but it is switched off by default in trimmed and Native AOT applications,
/// where the call would throw.
/// </summary>
[JsonSerializable(typeof(int))]
internal sealed partial class BpmnValueJsonContext : JsonSerializerContext;
