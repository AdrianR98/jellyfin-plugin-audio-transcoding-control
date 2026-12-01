// SPDX-License-Identifier: GPL-3.0-only
using Jellyfin.Plugin.AudioTranscodingControl.Diagnostics;
using MediaBrowser.Common.Api;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.AudioTranscodingControl.Controllers;

/// <summary>Receives bounded, allowlisted UI diagnostics through native administrator authentication.</summary>
[ApiController]
[Authorize(Policy = Policies.RequiresElevation)]
[Route("AudioTranscodingControl/UiDiagnostics")]
public sealed class UiDiagnosticsController(ILogger<UiDiagnosticsController> logger) : ControllerBase
{
    private static readonly HashSet<string> Events = ["script-start", "handlers-registered", "handlers-removed", "page-show", "page-hide", "api-available", "api-start", "api-complete", "error", "configuration-processed", "rendered", "control", "changed", "validation", "save-complete", "reload", "initialization-start", "initialization-complete", "initialization-aborted", "duplicate-initialization-suppressed", "selection-restored", "selection-saved", "rule-action"];
    private static readonly HashSet<string> Steps = ["interface", "configuration", "devices", "users", "save", "save-configuration", "rule", "settings", "lifecycle", "diagnostics", "plugin-version", "sessions", "capabilities"];
    private static readonly HashSet<string> Codes = ["none", "script", "pageshow", "reload", "hidden", "disposed", "duplicate", "api-unavailable", "missing-element", "invalid-schema", "invalid-configuration", "invalid-response", "invalid-log-level", "http-error", "network-error", "javascript-error", "invalid", "ready", "loading", "saved", "add", "edit", "duplicate-rule", "delete", "enable", "disable", "move-up", "move-down", "rule-action", "master", "logging", "language", "debug-preset", "copy-report", "view-report", "save", "input", "change", "empty-selection", "unsaved-retained", "rule-id-missing", "rule-id-duplicate", "rule-name-required", "rule-name-too-long", "target-codec-unsupported", "audio-channels-invalid", "audio-bitrate-invalid", "devices-too-many", "users-too-many", "device-id-invalid", "user-id-invalid", "device-selection-required", "user-selection-required", "rules-too-many", "logging-level-invalid", "filter", "tab-rules", "tab-diagnostics", "tab-compatibility", "qualityInvalid", "inputCodecInvalid", "inputChannelsInvalid", "activity-filter", "reassign-replace", "reassign-keep", "reassign-dismiss", "expand", "collapse", "timestamp-preservation"];
    private static readonly HashSet<string> Results = ["none", "requested", "confirmed", "cancelled", "succeeded", "failed", "rejected"];
    private static readonly HashSet<string> Reasons = ["none", "user-cancelled", "stale-action", "confirmation-unavailable", "confirmation-failed", "validation-failed"];
    private static readonly HashSet<string> Fields = ["none", "Id", "Name", "DeviceIds", "UserIds", "TargetCodec", "MaxAudioChannels", "MaxAudioBitrate", "Rules", "Diagnostics.Level", "QualityMode", "InputCodecs", "InputChannels"];
    private static readonly HashSet<string> Kinds = ["none", "Error", "TypeError", "ReferenceError", "SyntaxError", "RangeError", "AbortError", "NetworkError"];
    private static readonly HashSet<string> FrameNames = ["initialize", "load", "request", "save", "normalize", "renderRules", "renderEditor", "collectEditor", "validate", "find", "apiClient", "listen", "external"];
    private static readonly HashSet<string> Elements = ["none", "atcAudioIcon", "atcRulesIcon", "atcDeviceIcon", "ATCForm", "atcLanguage", "atcMaster", "atcMasterState", "atcStatus", "atcDirty", "atcRulesTab", "atcDiagnosticsTab", "atcRulesView", "atcStatRules", "atcStatEnabled", "atcStatDevices", "atcAdd", "atcRules", "atcWarnings", "atcCloseEditor", "atcEditorPanel", "atcEditorTitle", "atcEditor", "atcName", "atcEnabled", "atcAllDevices", "atcSelectedDevices", "atcDeviceCount", "atcDeviceSelection", "atcDeviceSearch", "atcActivityFilter", "atcDevices", "atcReassignments", "atcAllUsers", "atcSelectedUsers", "atcUserCount", "atcUserSelection", "atcUserSearch", "atcUsers", "atcCodec", "atcChannels", "atcBitrate", "atcPreserve", "atcStereo", "atcRuleDiagnostics", "atcRuleReference", "atcDeviceStats", "atcDiagnosticsView", "atcServerVersion", "atcUiVersion", "atcSchema", "atcCompatibility", "atcTimestampPreservation", "atcLogging", "atcLogLevel", "atcDebugPreset", "atcLogMatching", "atcLogProfiles", "atcLogResponse", "atcLogPerformance", "atcCopyReport", "atcReportPanel", "atcReport", "atcReload", "atcSave", "atcSaveTop", "atcCompatibilityTab", "atcDebug", "atcQuality", "atcInputCodecs", "atcInputChannels", "atcViewReport"];

    /// <summary>Writes only validated scalar codes; arbitrary client messages, payloads and URLs are never logged.</summary>
    /// <param name="batch">A bounded diagnostic batch.</param>
    /// <returns>No content, or a payload validation error.</returns>
    [HttpPost]
    [RequestSizeLimit(16384)]
    public IActionResult Post([FromBody] UiDiagnosticBatch batch)
    {
        if (batch.SessionId == Guid.Empty || (batch.UiVersion is not null && batch.UiVersion is not ("0.2.1.0" or "0.2.2.0" or "0.2.3.0" or "0.2.4.0" or "0.2.5.0" or "0.2.6.0" or "0.3.0.0" or "0.4.0"))
            || batch.Events is null || batch.Events.Length is < 1 or > 32
            || batch.Events.Any(e => e is null || !Events.Contains(e.Event) || !Steps.Contains(e.Step) || !Codes.Contains(e.Code)
                || !Kinds.Contains(e.Kind) || !Elements.Contains(e.Element) || e.Sequence is < 1 or > 1000000 || e.Status is < 100 or > 599
                || !Results.Contains(e.Result) || !Reasons.Contains(e.Reason) || e.RulesBefore is < 0 or > 64 || e.RulesAfter is < 0 or > 64
                || !Fields.Contains(e.Field) || e.RulePosition is < 0 or > 64 || e.EnabledRules is < 0 or > 64
                || e.SelectedDevices is < 0 or > 100000 || e.SelectedUsers is < 0 or > 100000
                || e.DurationMs is < 0 or > 3600000 || e.Count is < 0 or > 100000 || e.Schema is < 0 or > 1000
                || e.Frames is null || e.Frames.Length > 6 || e.Frames.Any(f => !ValidFrame(f))))
            return BadRequest();

        // Independent of persisted config: bootstrap errors must be visible before configuration can load.
        var debug=false;
        try{debug=Plugin.Instance?.GetConfigurationSnapshot().EnableDebugLogging==true;}
        catch(Exception){logger.LogError("ATC critical UI bootstrap error; reason=configuration-unavailable; details-redacted=true");}
        var diagnostics = new PluginDiagnostics(logger,Configuration.DiagnosticOptions.FromSwitch(debug),batch.SessionId.ToString("N"));
        foreach (var entry in batch.Events)
        {
            var critical=entry.Event=="error"&&entry.Step is "interface" or "configuration";
            if(!debug&&!critical)continue;
            diagnostics.Write(critical ? LogLevel.Error : entry.Event == "error" ? LogLevel.Warning : LogLevel.Information, entry.Event == "error" ? 3101 : 3100,
                "[ATC:UI] event={UiEvent}; step={Step}; code={Code}; sequence={Sequence}; status={HttpStatus}; durationMs={DurationMs}; count={Count}; schema={Schema}; clientUiVersion={ClientUiVersion}; serverPluginVersion={ServerPluginVersion}; rulePosition={RulePosition}; ruleId={RuleId}; field={Field}; selectedDevices={SelectedDevices}; selectedUsers={SelectedUsers}; enabledRules={EnabledRules}; allDevices={AllDevices}; allUsers={AllUsers}; ruleEnabled={RuleEnabled}; rulesBefore={RulesBefore}; rulesAfter={RulesAfter}; dirty={Dirty}; result={Result}; reason={Reason}; errorKind={ErrorKind}; missingElement={MissingElement}; safeStack={SafeStack}",
                entry.Event, entry.Step, entry.Code, entry.Sequence, entry.Status.HasValue ? (object)entry.Status.Value : "unknown", entry.DurationMs, entry.Count, entry.Schema, batch.UiVersion ?? "unknown", typeof(Plugin).Assembly.GetName().Version?.ToString() ?? "unknown", entry.RulePosition, entry.RuleId, entry.Field, entry.SelectedDevices, entry.SelectedUsers, entry.EnabledRules, entry.AllDevices, entry.AllUsers, entry.RuleEnabled, entry.RulesBefore, entry.RulesAfter, entry.Dirty, entry.Result, entry.Reason, entry.Kind, entry.Element, string.Join(" <- ", entry.Frames));
        }
        return NoContent();
    }

    private static bool ValidFrame(string? frame)
    {
        if (frame is null || frame.Length > 60) return false;
        var parts = frame.Split(':');
        return parts.Length == 3 && FrameNames.Contains(parts[0])
            && int.TryParse(parts[1], out var line) && line is >= 0 and <= 999999
            && int.TryParse(parts[2], out var column) && column is >= 0 and <= 999999;
    }
}

/// <summary>A bounded diagnostics envelope. Contains no identity, credentials or arbitrary text.</summary>
public sealed class UiDiagnosticBatch
{
    /// <summary>Gets or sets the random page correlation UUID.</summary>
    public Guid SessionId { get; set; }
    /// <summary>Gets or sets the allowlisted executed UI build, or null for older cached clients.</summary>
    public string? UiVersion { get; set; }
    /// <summary>Gets or sets at most 32 events.</summary>
    public UiDiagnosticEvent[] Events { get; set; } = [];
}

/// <summary>Controlled event codes and numeric metadata; no raw exception or HTTP payload fields.</summary>
public sealed class UiDiagnosticEvent
{
    /// <summary>Gets or sets the allowlisted event.</summary>
    public string Event { get; set; } = "";
    /// <summary>Gets or sets the allowlisted step.</summary>
    public string Step { get; set; } = "interface";
    /// <summary>Gets or sets the allowlisted reason/control code.</summary>
    public string Code { get; set; } = "none";
    /// <summary>Gets or sets the controlled exception kind.</summary>
    public string Kind { get; set; } = "none";
    /// <summary>Gets or sets an allowlisted missing DOM ID, or none.</summary>
    public string Element { get; set; } = "none";
    /// <summary>Gets or sets the page sequence.</summary>
    public int Sequence { get; set; }
    /// <summary>Gets or sets a status, or null when unavailable.</summary>
    public int? Status { get; set; }
    /// <summary>Gets or sets a one-based rule position, or zero outside rule events.</summary>
    public int RulePosition { get; set; }
    /// <summary>Gets or sets an internal rule UUID, never a device or user identity.</summary>
    public Guid? RuleId { get; set; }
    /// <summary>Gets or sets an allowlisted configuration field.</summary>
    public string Field { get; set; } = "none";
    /// <summary>Gets or sets the selected device count without identities.</summary>
    public int SelectedDevices { get; set; }
    /// <summary>Gets or sets the selected user count without identities.</summary>
    public int SelectedUsers { get; set; }
    /// <summary>Gets or sets the enabled rule count.</summary>
    public int EnabledRules { get; set; }
    /// <summary>Gets or sets whether explicit all-devices selection is enabled.</summary>
    public bool AllDevices { get; set; }
    /// <summary>Gets or sets whether explicit all-users selection is enabled.</summary>
    public bool AllUsers { get; set; }
    /// <summary>Gets or sets the affected rule's activation state, or null outside rule actions.</summary>
    public bool? RuleEnabled { get; set; }
    /// <summary>Gets or sets the rule count before an action.</summary>
    public int RulesBefore { get; set; }
    /// <summary>Gets or sets the rule count after an action.</summary>
    public int RulesAfter { get; set; }
    /// <summary>Gets or sets whether unsaved configuration edits exist.</summary>
    public bool Dirty { get; set; }
    /// <summary>Gets or sets the allowlisted action result.</summary>
    public string Result { get; set; } = "none";
    /// <summary>Gets or sets the allowlisted action rejection reason.</summary>
    public string Reason { get; set; } = "none";
    /// <summary>Gets or sets the elapsed request time.</summary>
    public int DurationMs { get; set; }
    /// <summary>Gets or sets a scalar item count.</summary>
    public int Count { get; set; }
    /// <summary>Gets or sets the configuration schema.</summary>
    public int Schema { get; set; }
    /// <summary>Gets or sets allowlisted function names with numeric line/column positions.</summary>
    public string[] Frames { get; set; } = [];
}
