using Bpmn.Model;
using Shouldly;
using Xunit;

namespace Bpmn.Interchange.Tests;

/// <summary>
/// An <c>errorRef</c> or <c>escalationRef</c> that names no declaration is read as its own code (ADR 0012).
/// The read says so, because a mistyped ref looks the same and otherwise shows only at run time, as an error or
/// escalation that nothing catches.
/// </summary>
public sealed class UndeclaredEventReferenceTests
{
    private readonly BpmnXmlReader _reader = new();
    private readonly BpmnXmlWriter _writer = new();

    private static string Definition(string kind, string? reference) =>
        reference is null ? $"<bpmn:{kind}EventDefinition />" : $"""<bpmn:{kind}EventDefinition {kind}Ref="{reference}" />""";

    private static string Document(string body) => $"""
        <bpmn:definitions xmlns:bpmn="http://www.omg.org/spec/BPMN/20100524/MODEL" id="Defs" targetNamespace="http://example.test/refs">
          <bpmn:error id="Error_Credit" errorCode="CREDIT" />
          <bpmn:escalation id="Escalation_Late" escalationCode="LATE" />
          <bpmn:process id="P" isExecutable="true">
            <bpmn:startEvent id="Start" />
            <bpmn:subProcess id="Charge">
              <bpmn:startEvent id="ChargeStart" />
              <bpmn:endEvent id="ChargeEnd" />
              <bpmn:sequenceFlow id="C1" sourceRef="ChargeStart" targetRef="ChargeEnd" />
            </bpmn:subProcess>
            <bpmn:sequenceFlow id="F1" sourceRef="Start" targetRef="Charge" />
            {body}
          </bpmn:process>
        </bpmn:definitions>
        """;

    /// <summary>One event, under the id <c>Subject</c>, for each place a ref is resolved.</summary>
    private static string Event(string place, string definition) => place switch
    {
        "boundary" => $"""
            <bpmn:boundaryEvent id="Subject" attachedToRef="Charge">{definition}</bpmn:boundaryEvent>
            <bpmn:endEvent id="Recovered" />
            <bpmn:sequenceFlow id="S1" sourceRef="Subject" targetRef="Recovered" />
            """,
        "start" => $"""
            <bpmn:subProcess id="Handler" triggeredByEvent="true">
              <bpmn:startEvent id="Subject">{definition}</bpmn:startEvent>
              <bpmn:endEvent id="Handled" />
              <bpmn:sequenceFlow id="S1" sourceRef="Subject" targetRef="Handled" />
            </bpmn:subProcess>
            """,
        "throw" => $"""
            <bpmn:intermediateThrowEvent id="Subject">{definition}</bpmn:intermediateThrowEvent>
            <bpmn:sequenceFlow id="S1" sourceRef="Charge" targetRef="Subject" />
            """,
        "end" => $"""
            <bpmn:endEvent id="Subject">{definition}</bpmn:endEvent>
            <bpmn:sequenceFlow id="S1" sourceRef="Charge" targetRef="Subject" />
            """,
        _ => throw new ArgumentOutOfRangeException(nameof(place), place, null)
    };

    private static BpmnElement Subject(BpmnImportResult read) =>
        read.Definitions.Processes.SelectMany(process => process.Elements)
            .Concat(read.Bindings.OfType<BpmnWorkBinding.NestedProcess>().SelectMany(binding => binding.Definition.Elements))
            .Single(element => element.ElementId == "Subject");

    [Theory]
    [InlineData("error", "boundary", "Error boundary event")]
    [InlineData("error", "start", "Error start event")]
    [InlineData("error", "end", "Error end event")]
    [InlineData("escalation", "boundary", "Escalation boundary event")]
    [InlineData("escalation", "start", "Escalation start event")]
    [InlineData("escalation", "throw", "Escalation throw event")]
    [InlineData("escalation", "end", "Escalation end event")]
    public void A_ref_that_names_no_declaration_is_read_as_its_own_code_with_a_note(string kind, string place, string subject)
    {
        var read = _reader.Read(Document(Event(place, Definition(kind, "Mistyped"))));

        Subject(read).EventDefinitions.Single().Properties[BpmnEventDefinitionProperties.Code].ShouldBe("Mistyped");
        var issue = read.Analysis.Issues.Single(issue => issue.ElementId == "Subject");
        issue.Severity.ShouldBe(BpmnImportIssueSeverity.Info);
        issue.Code.ShouldBe($"bpmn.import.{kind}.ref-undeclared");
        issue.Message.ShouldBe($"{subject} 'Subject' references {kind} 'Mistyped', which this document does not declare; the reference itself was read as the {kind} code.");
    }

    [Theory]
    [InlineData("error", "boundary", "Error_Credit")]
    [InlineData("error", "start", "Error_Credit")]
    [InlineData("error", "end", "Error_Credit")]
    [InlineData("error", "boundary", null)]
    [InlineData("error", "start", null)]
    [InlineData("error", "end", null)]
    [InlineData("escalation", "boundary", "Escalation_Late")]
    [InlineData("escalation", "start", "Escalation_Late")]
    [InlineData("escalation", "throw", "Escalation_Late")]
    [InlineData("escalation", "end", "Escalation_Late")]
    [InlineData("escalation", "boundary", null)]
    [InlineData("escalation", "start", null)]
    public void A_declared_ref_or_an_absent_one_reads_without_a_note(string kind, string place, string? reference)
    {
        var read = _reader.Read(Document(Event(place, Definition(kind, reference))));

        Subject(read).EventDefinitions.Single().Type.ShouldBe(kind);
        read.Analysis.Issues.ShouldNotContain(issue => issue.ElementId == "Subject");
    }

    [Theory]
    [InlineData("error")]
    [InlineData("escalation")]
    public void A_dropped_event_has_only_the_finding_that_it_was_dropped(string kind)
    {
        var first = $"""<bpmn:boundaryEvent id="First" attachedToRef="Charge">{Definition(kind, "Mistyped")}</bpmn:boundaryEvent>""";

        var read = _reader.Read(Document(first + Event("boundary", Definition(kind, "Mistyped"))));

        read.Analysis.Issues.Single(issue => issue.ElementId == "First").Severity.ShouldBe(BpmnImportIssueSeverity.Info);
        read.Analysis.Issues.Single(issue => issue.ElementId == "Subject").Severity.ShouldBe(BpmnImportIssueSeverity.Dropped);
    }

    [Theory]
    [InlineData("error")]
    [InlineData("escalation")]
    public void A_written_document_declares_the_ref_so_the_note_does_not_return(string kind)
    {
        var first = _reader.Read(Document(Event("boundary", Definition(kind, "Mistyped"))));

        var second = _reader.Read(_writer.Write(first));

        Subject(second).EventDefinitions.Single().Properties[BpmnEventDefinitionProperties.Code].ShouldBe("Mistyped");
        second.Analysis.Issues.ShouldNotContain(issue => issue.ElementId == "Subject");
    }
}
