namespace Bpmn.Interchange;

/// <summary>
/// The values of <see cref="BpmnImportIssue.Code"/> that <see cref="BpmnXmlReader"/> reports: one per kind of
/// finding, so a host can translate a finding, link it to its own help, or accept one kind and refuse another
/// without reading the sentence.
/// <para>
/// A code says what was found, not what the reader did about it. The same finding can cost more in one place than
/// in another: an unresolved message name drops a throw event but only degrades an end event. That is the
/// <see cref="BpmnImportIssue.Severity"/>. Changing a code is a breaking change; rewording a message is not.
/// </para>
/// </summary>
public static class BpmnImportIssueCodes
{
    /// <summary>The document declares more than one process.</summary>
    public const string DocumentMultipleProcesses = "bpmn.import.document.multiple-processes";

    /// <summary>A process is not executable and was read as documentation only.</summary>
    public const string ProcessNotExecutable = "bpmn.import.process.not-executable";

    /// <summary>A participant declares no <c>processRef</c>.</summary>
    public const string ParticipantProcessMissing = "bpmn.import.participant.process-missing";

    /// <summary>A participant references a process this document does not declare.</summary>
    public const string ParticipantProcessUnknown = "bpmn.import.participant.process-unknown";

    /// <summary>Several participants reference one process, so its lanes belong to no single pool.</summary>
    public const string LanePoolAmbiguous = "bpmn.import.lane.pool-ambiguous";

    /// <summary>A message flow references something that is neither an element nor a pool of this document.</summary>
    public const string MessageFlowEndpointUnknown = "bpmn.import.message-flow.endpoint-unknown";

    /// <summary>A message flow starts or ends at a black-box pool.</summary>
    public const string MessageFlowBlackBoxEndpoint = "bpmn.import.message-flow.black-box-endpoint";

    /// <summary>A message flow connects a send and a receive of the same message.</summary>
    public const string MessageFlowWired = "bpmn.import.message-flow.wired";

    /// <summary>A message flow connects two elements that do not name the same message.</summary>
    public const string MessageFlowNamesDiffer = "bpmn.import.message-flow.names-differ";

    /// <summary>A sequence flow declares no <c>sourceRef</c> or no <c>targetRef</c>.</summary>
    public const string SequenceFlowRefMissing = "bpmn.import.sequence-flow.ref-missing";

    /// <summary>A sequence flow references an element that was not read.</summary>
    public const string SequenceFlowElementDropped = "bpmn.import.sequence-flow.element-dropped";

    /// <summary>A sequence flow declares more than one <c>conditionExpression</c>.</summary>
    public const string SequenceFlowConditionDuplicate = "bpmn.import.sequence-flow.condition-duplicate";

    /// <summary>A BPMN element is not part of the model this reader builds.</summary>
    public const string ElementUnsupported = "bpmn.import.element.unsupported";

    /// <summary>A task declares no implementation, so the host must supply its work.</summary>
    public const string TaskImplementationMissing = "bpmn.import.task.implementation-missing";

    /// <summary>A script task declares more than one <c>script</c>.</summary>
    public const string ScriptTaskScriptDuplicate = "bpmn.import.script-task.script-duplicate";

    /// <summary>A call activity names no <c>calledElement</c>.</summary>
    public const string CallActivityCalledElementMissing = "bpmn.import.call-activity.called-element-missing";

    /// <summary>An event declares none or several event definitions where exactly one is required.</summary>
    public const string EventDefinitionCount = "bpmn.import.event.definition-count";

    /// <summary>An event declares an event definition that is not supported in its place.</summary>
    public const string EventDefinitionUnsupported = "bpmn.import.event.definition-unsupported";

    /// <summary>A <c>messageRef</c> is missing or resolves to no message name.</summary>
    public const string MessageNameUnresolved = "bpmn.import.message.name-unresolved";

    /// <summary>A <c>signalRef</c> is missing or resolves to no signal name.</summary>
    public const string SignalNameUnresolved = "bpmn.import.signal.name-unresolved";

    /// <summary>A link event names no link.</summary>
    public const string LinkNameMissing = "bpmn.import.link.name-missing";

    /// <summary>A timer declares no schedule that is usable in its place.</summary>
    public const string TimerScheduleMissing = "bpmn.import.timer.schedule-missing";

    /// <summary>A timer cycle on a non-interrupting boundary fires only at its first occurrence.</summary>
    public const string TimerCycleFiresOnce = "bpmn.import.timer.cycle-fires-once";

    /// <summary>A counted timer cycle re-arms without end, because its repetition count is not honoured.</summary>
    public const string TimerRepetitionsIgnored = "bpmn.import.timer.repetitions-ignored";

    /// <summary>An <c>errorRef</c> names no error this document declares, so the ref was read as the code.</summary>
    public const string ErrorRefUndeclared = "bpmn.import.error.ref-undeclared";

    /// <summary>An error catcher is non-interrupting, which BPMN does not allow.</summary>
    public const string ErrorNonInterrupting = "bpmn.import.error.non-interrupting";

    /// <summary>Another catcher in the same place already claims this error code.</summary>
    public const string ErrorCodeDuplicate = "bpmn.import.error.code-duplicate";

    /// <summary>A second error catcher without a code stands in the same place.</summary>
    public const string ErrorCatchAllDuplicate = "bpmn.import.error.catch-all-duplicate";

    /// <summary>An escalation throw or end event declares no <c>escalationRef</c>.</summary>
    public const string EscalationRefMissing = "bpmn.import.escalation.ref-missing";

    /// <summary>An <c>escalationRef</c> names no escalation this document declares, so the ref was read as the code.</summary>
    public const string EscalationRefUndeclared = "bpmn.import.escalation.ref-undeclared";

    /// <summary>Another catcher in the same place already claims this escalation code.</summary>
    public const string EscalationCodeDuplicate = "bpmn.import.escalation.code-duplicate";

    /// <summary>A second escalation catcher without a code stands in the same place.</summary>
    public const string EscalationCatchAllDuplicate = "bpmn.import.escalation.catch-all-duplicate";

    /// <summary>A cancel end event is not inside a transaction.</summary>
    public const string CancelOutsideTransaction = "bpmn.import.cancel.outside-transaction";

    /// <summary>A compensation boundary is associated with no usable handler activity.</summary>
    public const string CompensationHandlerMissing = "bpmn.import.compensation.handler-missing";

    /// <summary>An activity is marked <c>isForCompensation</c>, but no compensation boundary references it.</summary>
    public const string CompensationHandlerUnreferenced = "bpmn.import.compensation.handler-unreferenced";

    /// <summary>A compensate event targets an activity without a compensation boundary.</summary>
    public const string CompensationTargetUnknown = "bpmn.import.compensation.target-unknown";

    /// <summary>A boundary event declares no <c>attachedToRef</c>.</summary>
    public const string BoundaryHostMissing = "bpmn.import.boundary.host-missing";

    /// <summary>A boundary event is attached to something that is not an element of its process.</summary>
    public const string BoundaryHostUnknown = "bpmn.import.boundary.host-unknown";

    /// <summary>A boundary event is attached to an element that is not an activity.</summary>
    public const string BoundaryHostNotActivity = "bpmn.import.boundary.host-not-activity";

    /// <summary>A boundary event is attached to an activity that binds no work to interrupt.</summary>
    public const string BoundaryHostWithoutWork = "bpmn.import.boundary.host-without-work";

    /// <summary>An escalation boundary is attached to an activity that contains no process.</summary>
    public const string BoundaryHostCannotEscalate = "bpmn.import.boundary.host-cannot-escalate";

    /// <summary>A cancel boundary is attached to something that is not a transaction.</summary>
    public const string BoundaryHostNotTransaction = "bpmn.import.boundary.host-not-transaction";

    /// <summary>A transaction carries a second cancel boundary.</summary>
    public const string BoundaryCancelDuplicate = "bpmn.import.boundary.cancel-duplicate";

    /// <summary>The body of an event subprocess declares none or several start events.</summary>
    public const string EventSubprocessStartCount = "bpmn.import.event-subprocess.start-count";

    /// <summary>The start event of an event subprocess has no usable trigger.</summary>
    public const string EventSubprocessTriggerMissing = "bpmn.import.event-subprocess.trigger-missing";

    /// <summary>An element declares <c>standardLoopCharacteristics</c>, which the model does not represent.</summary>
    public const string LoopStandardUnsupported = "bpmn.import.loop.standard-unsupported";

    /// <summary>An element that is not an activity declares multi-instance loop characteristics.</summary>
    public const string LoopNotActivity = "bpmn.import.loop.not-activity";

    /// <summary>A multi-instance names a collection that is not a declared variable of its container.</summary>
    public const string LoopCollectionUnknown = "bpmn.import.loop.collection-unknown";

    /// <summary>A multi-instance names a reserved key as its item variable.</summary>
    public const string LoopItemVariableReserved = "bpmn.import.loop.item-variable-reserved";

    /// <summary>A multi-instance names its collection in a vendor namespace this read does not interpret.</summary>
    public const string LoopVendorNamespaceForeign = "bpmn.import.loop.vendor-namespace-foreign";

    /// <summary>A multi-instance declares no positive integer <c>loopCardinality</c>.</summary>
    public const string LoopCardinalityInvalid = "bpmn.import.loop.cardinality-invalid";

    /// <summary>Content of a foreign namespace was retained.</summary>
    public const string ExtensionRetained = "bpmn.import.extension.retained";

    /// <summary>Content of a foreign namespace was discarded, because the read requested semantic fidelity.</summary>
    public const string ExtensionDiscarded = "bpmn.import.extension.discarded";
}
