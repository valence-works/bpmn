using System.Reflection;
using Shouldly;
using Xunit;

namespace Bpmn.Architecture.Tests;

/// <summary>
/// The packages a host builds on declare that they can be trimmed and compiled ahead of time. The declaration
/// also turns on the analyzers that check it at build time, so losing it would lose the check without a sound.
/// <c>Bpmn.Runtime.InMemory</c> is not in the list: it wraps arbitrary host values with the reflection-based
/// serializer, which is what a reference host for simulation and tests is meant to make easy.
/// </summary>
public sealed class AotCompatibilityTests
{
    [Theory]
    [InlineData("Bpmn.Model")]
    [InlineData("Bpmn.Interchange")]
    [InlineData("Bpmn.Semantics")]
    public void Assembly_declares_that_it_can_be_trimmed(string assemblyName) =>
        Assembly.Load(assemblyName)
            .GetCustomAttributes<AssemblyMetadataAttribute>()
            .ShouldContain(metadata => metadata.Key == "IsTrimmable" && metadata.Value == "True");
}
