using System.Reflection;
using System.Text.RegularExpressions;
using Bpmn.Model;
using Shouldly;
using Xunit;

namespace Bpmn.Interchange.Tests;

/// <summary>
/// Every finding the reader reports carries a stable code. A host translates and filters by it, so the values are
/// pinned here, and each is tied to a document that produces it.
/// </summary>
public sealed partial class ImportIssueCodeTests
{
    private readonly BpmnXmlReader _reader = new();

    /// <summary>
    /// Every code, spelled out. A line that changes or disappears breaks the hosts that match on it; a new kind
    /// of finding adds one.
    /// </summary>
    private static readonly string[] PublishedCodes =
    [
        "bpmn.import.boundary.cancel-duplicate",
        "bpmn.import.boundary.host-cannot-escalate",
        "bpmn.import.boundary.host-missing",
        "bpmn.import.boundary.host-not-activity",
        "bpmn.import.boundary.host-not-transaction",
        "bpmn.import.boundary.host-unknown",
        "bpmn.import.boundary.host-without-work",
        "bpmn.import.call-activity.called-element-missing",
        "bpmn.import.cancel.outside-transaction",
        "bpmn.import.compensation.handler-missing",
        "bpmn.import.compensation.handler-unreferenced",
        "bpmn.import.compensation.target-unknown",
        "bpmn.import.document.multiple-processes",
        "bpmn.import.element.unsupported",
        "bpmn.import.error.catch-all-duplicate",
        "bpmn.import.error.code-duplicate",
        "bpmn.import.error.non-interrupting",
        "bpmn.import.error.ref-undeclared",
        "bpmn.import.escalation.catch-all-duplicate",
        "bpmn.import.escalation.code-duplicate",
        "bpmn.import.escalation.ref-missing",
        "bpmn.import.escalation.ref-undeclared",
        "bpmn.import.event-subprocess.start-count",
        "bpmn.import.event-subprocess.trigger-missing",
        "bpmn.import.event.definition-count",
        "bpmn.import.event.definition-unsupported",
        "bpmn.import.extension.discarded",
        "bpmn.import.extension.retained",
        "bpmn.import.lane.pool-ambiguous",
        "bpmn.import.link.name-missing",
        "bpmn.import.loop.cardinality-invalid",
        "bpmn.import.loop.collection-unknown",
        "bpmn.import.loop.item-variable-reserved",
        "bpmn.import.loop.not-activity",
        "bpmn.import.loop.standard-unsupported",
        "bpmn.import.loop.vendor-namespace-foreign",
        "bpmn.import.message-flow.black-box-endpoint",
        "bpmn.import.message-flow.endpoint-unknown",
        "bpmn.import.message-flow.names-differ",
        "bpmn.import.message-flow.wired",
        "bpmn.import.message.name-unresolved",
        "bpmn.import.participant.process-missing",
        "bpmn.import.participant.process-unknown",
        "bpmn.import.process.not-executable",
        "bpmn.import.script-task.script-duplicate",
        "bpmn.import.sequence-flow.condition-duplicate",
        "bpmn.import.sequence-flow.element-dropped",
        "bpmn.import.sequence-flow.ref-missing",
        "bpmn.import.signal.name-unresolved",
        "bpmn.import.task.implementation-missing",
        "bpmn.import.timer.cycle-fires-once",
        "bpmn.import.timer.repetitions-ignored",
        "bpmn.import.timer.schedule-missing",
    ];

    private static readonly string[] DeclaredCodes = typeof(BpmnImportIssueCodes)
        .GetFields(BindingFlags.Public | BindingFlags.Static)
        .Select(field => (string)field.GetRawConstantValue()!)
        .ToArray();

    private static string Document(string body) => $"""
        <bpmn:definitions xmlns:bpmn="http://www.omg.org/spec/BPMN/20100524/MODEL" xmlns:vw="{BpmnXmlNames.VendorNamespaceName}" xmlns:other="http://example.test/other" id="Defs" targetNamespace="http://example.test/codes">
          <bpmn:error id="E" errorCode="FAILED" />
          <bpmn:escalation id="L" escalationCode="LATE" />
          <bpmn:process id="P" isExecutable="true">
            <bpmn:extensionElements><vw:variable name="items" /></bpmn:extensionElements>
            <bpmn:startEvent id="Start" />
            <bpmn:serviceTask id="Work" />
            <bpmn:task id="Other" />
            <bpmn:sequenceFlow id="F1" sourceRef="Start" targetRef="Work" />
            {body}
          </bpmn:process>
        </bpmn:definitions>
        """;

    /// <summary>What a process has to contain to produce a finding: the code, the severity in that place, the element.</summary>
    public static TheoryData<string, BpmnImportIssueSeverity, string?, string> ProcessFindings { get; } = new()
    {
        { BpmnImportIssueCodes.ElementUnsupported, BpmnImportIssueSeverity.Dropped, "X", """<bpmn:choreographyTask id="X" />""" },
        { BpmnImportIssueCodes.TaskImplementationMissing, BpmnImportIssueSeverity.Info, "X", """<bpmn:serviceTask id="X" />""" },
        { BpmnImportIssueCodes.ScriptTaskScriptDuplicate, BpmnImportIssueSeverity.Dropped, "X", """<bpmn:scriptTask id="X"><bpmn:script>a</bpmn:script><bpmn:script>b</bpmn:script></bpmn:scriptTask>""" },
        { BpmnImportIssueCodes.CallActivityCalledElementMissing, BpmnImportIssueSeverity.Info, "X", """<bpmn:callActivity id="X" />""" },
        { BpmnImportIssueCodes.SequenceFlowRefMissing, BpmnImportIssueSeverity.Dropped, "X", """<bpmn:sequenceFlow id="X" sourceRef="Work" />""" },
        { BpmnImportIssueCodes.SequenceFlowElementDropped, BpmnImportIssueSeverity.Dropped, "X", """<bpmn:sequenceFlow id="X" sourceRef="Work" targetRef="Nowhere" />""" },
        { BpmnImportIssueCodes.SequenceFlowConditionDuplicate, BpmnImportIssueSeverity.Dropped, "X", """<bpmn:sequenceFlow id="X" sourceRef="Work" targetRef="Other"><bpmn:conditionExpression>a</bpmn:conditionExpression><bpmn:conditionExpression>b</bpmn:conditionExpression></bpmn:sequenceFlow>""" },
        { BpmnImportIssueCodes.EventDefinitionCount, BpmnImportIssueSeverity.Degraded, "X", """<bpmn:startEvent id="X"><bpmn:timerEventDefinition /><bpmn:messageEventDefinition /></bpmn:startEvent>""" },
        { BpmnImportIssueCodes.EventDefinitionCount, BpmnImportIssueSeverity.Dropped, "X", """<bpmn:intermediateCatchEvent id="X"></bpmn:intermediateCatchEvent>""" },
        { BpmnImportIssueCodes.EventDefinitionCount, BpmnImportIssueSeverity.Dropped, "X", """<bpmn:intermediateThrowEvent id="X"></bpmn:intermediateThrowEvent>""" },
        { BpmnImportIssueCodes.EventDefinitionCount, BpmnImportIssueSeverity.Dropped, "X", """<bpmn:intermediateThrowEvent id="X"><bpmn:compensateEventDefinition /><bpmn:compensateEventDefinition /></bpmn:intermediateThrowEvent>""" },
        { BpmnImportIssueCodes.EventDefinitionCount, BpmnImportIssueSeverity.Dropped, "X", """<bpmn:boundaryEvent id="X" attachedToRef="Work"></bpmn:boundaryEvent>""" },
        { BpmnImportIssueCodes.EventDefinitionUnsupported, BpmnImportIssueSeverity.Degraded, "X", """<bpmn:startEvent id="X"><bpmn:conditionalEventDefinition /></bpmn:startEvent>""" },
        { BpmnImportIssueCodes.EventDefinitionUnsupported, BpmnImportIssueSeverity.Degraded, "X", """<bpmn:endEvent id="X"><bpmn:conditionalEventDefinition /></bpmn:endEvent>""" },
        { BpmnImportIssueCodes.EventDefinitionUnsupported, BpmnImportIssueSeverity.Dropped, "X", """<bpmn:intermediateCatchEvent id="X"><bpmn:conditionalEventDefinition /></bpmn:intermediateCatchEvent>""" },
        { BpmnImportIssueCodes.EventDefinitionUnsupported, BpmnImportIssueSeverity.Dropped, "X", """<bpmn:intermediateThrowEvent id="X"><bpmn:conditionalEventDefinition /></bpmn:intermediateThrowEvent>""" },
        { BpmnImportIssueCodes.EventDefinitionUnsupported, BpmnImportIssueSeverity.Dropped, "X", """<bpmn:boundaryEvent id="X" attachedToRef="Work"><bpmn:conditionalEventDefinition /></bpmn:boundaryEvent>""" },
        { BpmnImportIssueCodes.MessageNameUnresolved, BpmnImportIssueSeverity.Degraded, "X", """<bpmn:startEvent id="X"><bpmn:messageEventDefinition /></bpmn:startEvent>""" },
        { BpmnImportIssueCodes.MessageNameUnresolved, BpmnImportIssueSeverity.Dropped, "X", """<bpmn:intermediateCatchEvent id="X"><bpmn:messageEventDefinition /></bpmn:intermediateCatchEvent>""" },
        { BpmnImportIssueCodes.MessageNameUnresolved, BpmnImportIssueSeverity.Dropped, "X", """<bpmn:intermediateThrowEvent id="X"><bpmn:messageEventDefinition /></bpmn:intermediateThrowEvent>""" },
        { BpmnImportIssueCodes.MessageNameUnresolved, BpmnImportIssueSeverity.Degraded, "X", """<bpmn:endEvent id="X"><bpmn:messageEventDefinition /></bpmn:endEvent>""" },
        { BpmnImportIssueCodes.MessageNameUnresolved, BpmnImportIssueSeverity.Dropped, "X", """<bpmn:boundaryEvent id="X" attachedToRef="Work"><bpmn:messageEventDefinition /></bpmn:boundaryEvent>""" },
        { BpmnImportIssueCodes.MessageNameUnresolved, BpmnImportIssueSeverity.Degraded, "XStart", """<bpmn:subProcess id="X" triggeredByEvent="true"><bpmn:startEvent id="XStart"><bpmn:messageEventDefinition /></bpmn:startEvent></bpmn:subProcess>""" },
        { BpmnImportIssueCodes.SignalNameUnresolved, BpmnImportIssueSeverity.Degraded, "X", """<bpmn:startEvent id="X"><bpmn:signalEventDefinition /></bpmn:startEvent>""" },
        { BpmnImportIssueCodes.SignalNameUnresolved, BpmnImportIssueSeverity.Dropped, "X", """<bpmn:intermediateCatchEvent id="X"><bpmn:signalEventDefinition /></bpmn:intermediateCatchEvent>""" },
        { BpmnImportIssueCodes.SignalNameUnresolved, BpmnImportIssueSeverity.Dropped, "X", """<bpmn:intermediateThrowEvent id="X"><bpmn:signalEventDefinition /></bpmn:intermediateThrowEvent>""" },
        { BpmnImportIssueCodes.SignalNameUnresolved, BpmnImportIssueSeverity.Degraded, "X", """<bpmn:endEvent id="X"><bpmn:signalEventDefinition /></bpmn:endEvent>""" },
        { BpmnImportIssueCodes.SignalNameUnresolved, BpmnImportIssueSeverity.Dropped, "X", """<bpmn:boundaryEvent id="X" attachedToRef="Work"><bpmn:signalEventDefinition /></bpmn:boundaryEvent>""" },
        { BpmnImportIssueCodes.SignalNameUnresolved, BpmnImportIssueSeverity.Degraded, "XStart", """<bpmn:subProcess id="X" triggeredByEvent="true"><bpmn:startEvent id="XStart"><bpmn:signalEventDefinition /></bpmn:startEvent></bpmn:subProcess>""" },
        { BpmnImportIssueCodes.LinkNameMissing, BpmnImportIssueSeverity.Dropped, "X", """<bpmn:intermediateThrowEvent id="X"><bpmn:linkEventDefinition /></bpmn:intermediateThrowEvent>""" },
        { BpmnImportIssueCodes.LinkNameMissing, BpmnImportIssueSeverity.Dropped, "X", """<bpmn:intermediateCatchEvent id="X"><bpmn:linkEventDefinition /></bpmn:intermediateCatchEvent>""" },
        { BpmnImportIssueCodes.TimerScheduleMissing, BpmnImportIssueSeverity.Degraded, "X", """<bpmn:startEvent id="X"><bpmn:timerEventDefinition /></bpmn:startEvent>""" },
        { BpmnImportIssueCodes.TimerScheduleMissing, BpmnImportIssueSeverity.Dropped, "X", """<bpmn:intermediateCatchEvent id="X"><bpmn:timerEventDefinition /></bpmn:intermediateCatchEvent>""" },
        { BpmnImportIssueCodes.TimerScheduleMissing, BpmnImportIssueSeverity.Dropped, "X", """<bpmn:boundaryEvent id="X" attachedToRef="Work"><bpmn:timerEventDefinition /></bpmn:boundaryEvent>""" },
        { BpmnImportIssueCodes.TimerScheduleMissing, BpmnImportIssueSeverity.Degraded, "XStart", """<bpmn:subProcess id="X" triggeredByEvent="true"><bpmn:startEvent id="XStart"><bpmn:timerEventDefinition /></bpmn:startEvent></bpmn:subProcess>""" },
        { BpmnImportIssueCodes.TimerCycleFiresOnce, BpmnImportIssueSeverity.Degraded, "X", """<bpmn:boundaryEvent id="X" attachedToRef="Work" cancelActivity="false"><bpmn:timerEventDefinition><bpmn:timeCycle>R3/PT1H</bpmn:timeCycle></bpmn:timerEventDefinition></bpmn:boundaryEvent>""" },
        { BpmnImportIssueCodes.TimerRepetitionsIgnored, BpmnImportIssueSeverity.Degraded, "XStart", """<bpmn:subProcess id="X" triggeredByEvent="true"><bpmn:startEvent id="XStart" isInterrupting="false"><bpmn:timerEventDefinition><bpmn:timeCycle>R3/PT1H</bpmn:timeCycle></bpmn:timerEventDefinition></bpmn:startEvent></bpmn:subProcess>""" },
        { BpmnImportIssueCodes.ErrorNonInterrupting, BpmnImportIssueSeverity.Dropped, "X", """<bpmn:boundaryEvent id="X" attachedToRef="Work" cancelActivity="false"><bpmn:errorEventDefinition /></bpmn:boundaryEvent>""" },
        { BpmnImportIssueCodes.ErrorNonInterrupting, BpmnImportIssueSeverity.Dropped, "X", """<bpmn:subProcess id="X" triggeredByEvent="true"><bpmn:startEvent id="XStart" isInterrupting="false"><bpmn:errorEventDefinition /></bpmn:startEvent></bpmn:subProcess>""" },
        { BpmnImportIssueCodes.ErrorCodeDuplicate, BpmnImportIssueSeverity.Dropped, "X", """<bpmn:boundaryEvent id="First" attachedToRef="Work"><bpmn:errorEventDefinition errorRef="E" /></bpmn:boundaryEvent><bpmn:boundaryEvent id="X" attachedToRef="Work"><bpmn:errorEventDefinition errorRef="E" /></bpmn:boundaryEvent>""" },
        { BpmnImportIssueCodes.ErrorCodeDuplicate, BpmnImportIssueSeverity.Dropped, "X", """<bpmn:subProcess id="First" triggeredByEvent="true"><bpmn:startEvent id="FirstStart"><bpmn:errorEventDefinition errorRef="E" /></bpmn:startEvent></bpmn:subProcess><bpmn:subProcess id="X" triggeredByEvent="true"><bpmn:startEvent id="XStart"><bpmn:errorEventDefinition errorRef="E" /></bpmn:startEvent></bpmn:subProcess>""" },
        { BpmnImportIssueCodes.ErrorCatchAllDuplicate, BpmnImportIssueSeverity.Dropped, "X", """<bpmn:boundaryEvent id="First" attachedToRef="Work"><bpmn:errorEventDefinition /></bpmn:boundaryEvent><bpmn:boundaryEvent id="X" attachedToRef="Work"><bpmn:errorEventDefinition /></bpmn:boundaryEvent>""" },
        { BpmnImportIssueCodes.ErrorCatchAllDuplicate, BpmnImportIssueSeverity.Dropped, "X", """<bpmn:subProcess id="First" triggeredByEvent="true"><bpmn:startEvent id="FirstStart"><bpmn:errorEventDefinition /></bpmn:startEvent></bpmn:subProcess><bpmn:subProcess id="X" triggeredByEvent="true"><bpmn:startEvent id="XStart"><bpmn:errorEventDefinition /></bpmn:startEvent></bpmn:subProcess>""" },
        { BpmnImportIssueCodes.EscalationRefMissing, BpmnImportIssueSeverity.Dropped, "X", """<bpmn:intermediateThrowEvent id="X"><bpmn:escalationEventDefinition /></bpmn:intermediateThrowEvent>""" },
        { BpmnImportIssueCodes.EscalationRefMissing, BpmnImportIssueSeverity.Degraded, "X", """<bpmn:endEvent id="X"><bpmn:escalationEventDefinition /></bpmn:endEvent>""" },
        { BpmnImportIssueCodes.EscalationCodeDuplicate, BpmnImportIssueSeverity.Dropped, "X", """<bpmn:subProcess id="Sub" /><bpmn:boundaryEvent id="First" attachedToRef="Sub"><bpmn:escalationEventDefinition escalationRef="L" /></bpmn:boundaryEvent><bpmn:boundaryEvent id="X" attachedToRef="Sub"><bpmn:escalationEventDefinition escalationRef="L" /></bpmn:boundaryEvent>""" },
        { BpmnImportIssueCodes.EscalationCodeDuplicate, BpmnImportIssueSeverity.Dropped, "X", """<bpmn:subProcess id="First" triggeredByEvent="true"><bpmn:startEvent id="FirstStart"><bpmn:escalationEventDefinition escalationRef="L" /></bpmn:startEvent></bpmn:subProcess><bpmn:subProcess id="X" triggeredByEvent="true"><bpmn:startEvent id="XStart"><bpmn:escalationEventDefinition escalationRef="L" /></bpmn:startEvent></bpmn:subProcess>""" },
        { BpmnImportIssueCodes.EscalationCatchAllDuplicate, BpmnImportIssueSeverity.Dropped, "X", """<bpmn:subProcess id="Sub" /><bpmn:boundaryEvent id="First" attachedToRef="Sub"><bpmn:escalationEventDefinition /></bpmn:boundaryEvent><bpmn:boundaryEvent id="X" attachedToRef="Sub"><bpmn:escalationEventDefinition /></bpmn:boundaryEvent>""" },
        { BpmnImportIssueCodes.EscalationCatchAllDuplicate, BpmnImportIssueSeverity.Dropped, "X", """<bpmn:subProcess id="First" triggeredByEvent="true"><bpmn:startEvent id="FirstStart"><bpmn:escalationEventDefinition /></bpmn:startEvent></bpmn:subProcess><bpmn:subProcess id="X" triggeredByEvent="true"><bpmn:startEvent id="XStart"><bpmn:escalationEventDefinition /></bpmn:startEvent></bpmn:subProcess>""" },
        { BpmnImportIssueCodes.ErrorRefUndeclared, BpmnImportIssueSeverity.Info, "X", """<bpmn:endEvent id="X"><bpmn:errorEventDefinition errorRef="Mistyped" /></bpmn:endEvent>""" },
        { BpmnImportIssueCodes.EscalationRefUndeclared, BpmnImportIssueSeverity.Info, "X", """<bpmn:endEvent id="X"><bpmn:escalationEventDefinition escalationRef="Mistyped" /></bpmn:endEvent>""" },
        { BpmnImportIssueCodes.CancelOutsideTransaction, BpmnImportIssueSeverity.Degraded, "X", """<bpmn:endEvent id="X"><bpmn:cancelEventDefinition /></bpmn:endEvent>""" },
        { BpmnImportIssueCodes.CompensationHandlerMissing, BpmnImportIssueSeverity.Dropped, "X", """<bpmn:boundaryEvent id="X" attachedToRef="Work"><bpmn:compensateEventDefinition /></bpmn:boundaryEvent>""" },
        { BpmnImportIssueCodes.CompensationHandlerUnreferenced, BpmnImportIssueSeverity.Dropped, "X", """<bpmn:serviceTask id="X" isForCompensation="true" />""" },
        { BpmnImportIssueCodes.CompensationTargetUnknown, BpmnImportIssueSeverity.Dropped, "X", """<bpmn:intermediateThrowEvent id="X"><bpmn:compensateEventDefinition activityRef="Work" /></bpmn:intermediateThrowEvent>""" },
        { BpmnImportIssueCodes.CompensationTargetUnknown, BpmnImportIssueSeverity.Degraded, "X", """<bpmn:endEvent id="X"><bpmn:compensateEventDefinition activityRef="Work" /></bpmn:endEvent>""" },
        { BpmnImportIssueCodes.BoundaryHostMissing, BpmnImportIssueSeverity.Dropped, "X", """<bpmn:boundaryEvent id="X"><bpmn:errorEventDefinition /></bpmn:boundaryEvent>""" },
        { BpmnImportIssueCodes.BoundaryHostUnknown, BpmnImportIssueSeverity.Dropped, "X", """<bpmn:boundaryEvent id="X" attachedToRef="Nowhere"><bpmn:errorEventDefinition /></bpmn:boundaryEvent>""" },
        { BpmnImportIssueCodes.BoundaryHostNotActivity, BpmnImportIssueSeverity.Dropped, "X", """<bpmn:boundaryEvent id="X" attachedToRef="Start"><bpmn:errorEventDefinition /></bpmn:boundaryEvent>""" },
        { BpmnImportIssueCodes.BoundaryHostCannotEscalate, BpmnImportIssueSeverity.Dropped, "X", """<bpmn:boundaryEvent id="X" attachedToRef="Work"><bpmn:escalationEventDefinition /></bpmn:boundaryEvent>""" },
        { BpmnImportIssueCodes.BoundaryHostNotTransaction, BpmnImportIssueSeverity.Dropped, "X", """<bpmn:boundaryEvent id="X" attachedToRef="Work"><bpmn:cancelEventDefinition /></bpmn:boundaryEvent>""" },
        { BpmnImportIssueCodes.BoundaryCancelDuplicate, BpmnImportIssueSeverity.Dropped, "X", """<bpmn:transaction id="Tx" /><bpmn:boundaryEvent id="First" attachedToRef="Tx"><bpmn:cancelEventDefinition /></bpmn:boundaryEvent><bpmn:boundaryEvent id="X" attachedToRef="Tx"><bpmn:cancelEventDefinition /></bpmn:boundaryEvent>""" },
        { BpmnImportIssueCodes.EventSubprocessStartCount, BpmnImportIssueSeverity.Dropped, "X", """<bpmn:subProcess id="X" triggeredByEvent="true" />""" },
        { BpmnImportIssueCodes.EventSubprocessTriggerMissing, BpmnImportIssueSeverity.Dropped, "X", """<bpmn:subProcess id="X" triggeredByEvent="true"><bpmn:startEvent id="XStart"></bpmn:startEvent></bpmn:subProcess>""" },
        { BpmnImportIssueCodes.LoopStandardUnsupported, BpmnImportIssueSeverity.Degraded, "X", """<bpmn:serviceTask id="X"><bpmn:standardLoopCharacteristics /></bpmn:serviceTask>""" },
        { BpmnImportIssueCodes.LoopNotActivity, BpmnImportIssueSeverity.Degraded, "X", """<bpmn:exclusiveGateway id="X"><bpmn:multiInstanceLoopCharacteristics /></bpmn:exclusiveGateway>""" },
        { BpmnImportIssueCodes.LoopCollectionUnknown, BpmnImportIssueSeverity.Degraded, "X", """<bpmn:serviceTask id="X"><bpmn:multiInstanceLoopCharacteristics vw:collection="missing"></bpmn:multiInstanceLoopCharacteristics></bpmn:serviceTask>""" },
        { BpmnImportIssueCodes.LoopItemVariableReserved, BpmnImportIssueSeverity.Degraded, "X", """<bpmn:serviceTask id="X"><bpmn:multiInstanceLoopCharacteristics vw:collection="items" vw:itemVariable="loopIndex"></bpmn:multiInstanceLoopCharacteristics></bpmn:serviceTask>""" },
        { BpmnImportIssueCodes.LoopVendorNamespaceForeign, BpmnImportIssueSeverity.Degraded, "X", """<bpmn:serviceTask id="X"><bpmn:multiInstanceLoopCharacteristics other:collection="items"></bpmn:multiInstanceLoopCharacteristics></bpmn:serviceTask>""" },
        { BpmnImportIssueCodes.LoopCardinalityInvalid, BpmnImportIssueSeverity.Degraded, "X", """<bpmn:serviceTask id="X"><bpmn:multiInstanceLoopCharacteristics ><bpmn:loopCardinality>count</bpmn:loopCardinality></bpmn:multiInstanceLoopCharacteristics></bpmn:serviceTask>""" },
        { BpmnImportIssueCodes.ExtensionRetained, BpmnImportIssueSeverity.Info, null, """<bpmn:task id="X" other:note="kept" />""" },
    };

    /// <summary>The findings about how the processes and pools of a document relate.</summary>
    private const string Collaboration = """
        <bpmn:definitions xmlns:bpmn="http://www.omg.org/spec/BPMN/20100524/MODEL" id="Defs" targetNamespace="http://example.test/codes">
          <bpmn:message id="Order" name="order" />
          <bpmn:message id="Invoice" name="invoice" />
          <bpmn:collaboration id="C">
            <bpmn:participant id="Sales" processRef="Selling" />
            <bpmn:participant id="Resale" processRef="Selling" />
            <bpmn:participant id="Shop" processRef="Buying" />
            <bpmn:participant id="Bank" />
            <bpmn:participant id="Ghost" processRef="Nowhere" />
            <bpmn:messageFlow id="Wired" sourceRef="SendOrder" targetRef="AwaitOrder" />
            <bpmn:messageFlow id="Differing" sourceRef="SendOrder" targetRef="AwaitInvoice" />
            <bpmn:messageFlow id="ToBank" sourceRef="SendOrder" targetRef="Bank" />
            <bpmn:messageFlow id="Dangling" sourceRef="SendOrder" targetRef="Nobody" />
          </bpmn:collaboration>
          <bpmn:process id="Selling" isExecutable="true">
            <bpmn:laneSet id="Lanes"><bpmn:lane id="Desk"><bpmn:flowNodeRef>AwaitOrder</bpmn:flowNodeRef></bpmn:lane></bpmn:laneSet>
            <bpmn:receiveTask id="AwaitOrder" messageRef="Order" />
            <bpmn:receiveTask id="AwaitInvoice" messageRef="Invoice" />
          </bpmn:process>
          <bpmn:process id="Buying" isExecutable="false"><bpmn:sendTask id="SendOrder" messageRef="Order" /></bpmn:process>
        </bpmn:definitions>
        """;

    public static TheoryData<string, BpmnImportIssueSeverity, string?, string?> CollaborationFindings { get; } = new()
    {
        { BpmnImportIssueCodes.DocumentMultipleProcesses, BpmnImportIssueSeverity.Info, null, null },
        { BpmnImportIssueCodes.ProcessNotExecutable, BpmnImportIssueSeverity.Info, null, "Buying" },
        { BpmnImportIssueCodes.LanePoolAmbiguous, BpmnImportIssueSeverity.Info, null, "Selling" },
        { BpmnImportIssueCodes.ParticipantProcessMissing, BpmnImportIssueSeverity.Info, "Bank", null },
        { BpmnImportIssueCodes.ParticipantProcessUnknown, BpmnImportIssueSeverity.Degraded, "Ghost", null },
        { BpmnImportIssueCodes.MessageFlowWired, BpmnImportIssueSeverity.Info, "Wired", null },
        { BpmnImportIssueCodes.MessageFlowNamesDiffer, BpmnImportIssueSeverity.Degraded, "Differing", null },
        { BpmnImportIssueCodes.MessageFlowBlackBoxEndpoint, BpmnImportIssueSeverity.Info, "ToBank", null },
        { BpmnImportIssueCodes.MessageFlowEndpointUnknown, BpmnImportIssueSeverity.Degraded, "Dangling", null },
    };

    /// <summary>Codes whose finding guards a state that no document can reach today.</summary>
    private static readonly string[] CodesWithoutADocument = [BpmnImportIssueCodes.BoundaryHostWithoutWork];

    [Theory]
    [MemberData(nameof(ProcessFindings))]
    public void A_finding_in_a_process_carries_its_code(string code, BpmnImportIssueSeverity severity, string? elementId, string body)
    {
        var issues = _reader.Analyze(Document(body)).Issues;

        issues.ShouldContain(issue => issue.Code == code && issue.Severity == severity && issue.ElementId == elementId,
            string.Join(Environment.NewLine, issues));
        issues.ShouldAllBe(issue => DeclaredCodes.Contains(issue.Code));
    }

    [Theory]
    [MemberData(nameof(CollaborationFindings))]
    public void A_finding_in_a_collaboration_carries_its_code(string code, BpmnImportIssueSeverity severity, string? elementId, string? processId)
    {
        var issues = _reader.Analyze(Collaboration).Issues;

        issues.ShouldContain(issue => issue.Code == code && issue.Severity == severity && issue.ElementId == elementId && issue.ProcessId == processId,
            string.Join(Environment.NewLine, issues));
    }

    [Fact]
    public void Content_discarded_by_a_semantic_read_carries_its_code() =>
        _reader.Analyze(Document("""<bpmn:task id="X" other:note="gone" />"""), new BpmnImportOptions { Fidelity = BpmnFidelity.Semantic })
            .Issues.ShouldContain(issue => issue.Code == BpmnImportIssueCodes.ExtensionDiscarded && issue.Severity == BpmnImportIssueSeverity.Degraded);

    [Fact]
    public void Every_code_is_tied_to_a_document_that_produces_it()
    {
        var covered = ProcessFindings.Concat(CollaborationFindings)
            .Select(row => (string)row[0]!)
            .Append(BpmnImportIssueCodes.ExtensionDiscarded)
            .Concat(CodesWithoutADocument)
            .Distinct();

        covered.ShouldBe(DeclaredCodes, ignoreOrder: true);
    }

    [Fact]
    public void The_published_codes_do_not_change()
    {
        DeclaredCodes.ShouldBe(PublishedCodes, ignoreOrder: true);
        DeclaredCodes.ShouldAllBe(code => CodeScheme().IsMatch(code));
    }

    [Fact]
    public void Every_finding_in_the_corpus_carries_a_declared_code()
    {
        foreach (var file in Directory.EnumerateFiles(TestPaths.CorpusDirectory, "*.bpmn", SearchOption.AllDirectories))
            _reader.Analyze(File.ReadAllText(file)).Issues.ShouldAllBe(issue => DeclaredCodes.Contains(issue.Code), file);
    }

    /// <summary>
    /// The guard for findings to come: each call that reports one names a code, and nothing in the reader builds
    /// an issue around <c>Report</c> without one.
    /// </summary>
    [Fact]
    public void Every_call_that_reports_a_finding_passes_a_code()
    {
        var source = string.Concat(Directory
            .EnumerateFiles(Path.Combine(TestPaths.RepositoryRoot, "src", "Bpmn.Interchange"), "*.cs")
            .Select(File.ReadAllText));

        var calls = ReportCall().Matches(source);
        calls.Count.ShouldBeGreaterThan(0);
        calls.Select(call => call.Groups["code"].Value)
            .ShouldAllBe(code => code.StartsWith("BpmnImportIssueCodes.") || code.StartsWith("NameUnresolvedCode("));

        CodeInitializer().Count(source).ShouldBe(IssueConstruction().Count(source));
    }

    [GeneratedRegex(@"^bpmn\.import(\.[a-z]+(-[a-z]+)*){2}$")]
    private static partial Regex CodeScheme();

    [GeneratedRegex(@"\.Report\(\s*[\w.]+,\s*(?<code>[^,]+),")]
    private static partial Regex ReportCall();

    [GeneratedRegex(@"new BpmnImportIssue\(")]
    private static partial Regex IssueConstruction();

    [GeneratedRegex(@"\{ Code = ")]
    private static partial Regex CodeInitializer();
}
