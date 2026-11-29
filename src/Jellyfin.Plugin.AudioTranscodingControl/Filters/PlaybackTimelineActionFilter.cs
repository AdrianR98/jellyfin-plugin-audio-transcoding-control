// SPDX-License-Identifier: GPL-3.0-only
using Jellyfin.Api.Controllers;
using Jellyfin.Plugin.AudioTranscodingControl.Configuration;
using Jellyfin.Plugin.AudioTranscodingControl.Diagnostics;
using Jellyfin.Plugin.AudioTranscodingControl.Policy;
using MediaBrowser.Controller.Devices;
using MediaBrowser.Model.Session;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Jellyfin.Plugin.AudioTranscodingControl.Filters;

/// <summary>Observes native progress/stop reports without altering DTOs, results or persisted resume positions.</summary>
public sealed class PlaybackTimelineActionFilter(
    IOptionsSnapshot<PluginConfiguration> options, PlaybackPolicySessions sessions,
    PlaybackTimelineDiagnostics timeline, IDeviceManager devices, ILogger<PlaybackTimelineActionFilter> logger) : IAsyncActionFilter
{
    /// <inheritdoc />
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        if (!HttpMethods.IsPost(context.HttpContext.Request.Method)
            || context.ActionDescriptor is not ControllerActionDescriptor descriptor
            || descriptor.ControllerTypeInfo.AsType() != typeof(PlaystateController)
            || descriptor.MethodInfo.Name is not (nameof(PlaystateController.ReportPlaybackProgress) or nameof(PlaystateController.ReportPlaybackStopped)))
        { await next().ConfigureAwait(false); return; }

        // Native authentication, persistence and exception handling run exactly once and remain authoritative.
        var reportedMethod = context.ActionArguments.Values.OfType<PlaybackProgressInfo>().FirstOrDefault()?.PlayMethod;
        var result = await next().ConfigureAwait(false);
        if (result.Exception is not null || result.Result is not StatusCodeResult { StatusCode: StatusCodes.Status204NoContent }) return;
        var log = new PluginDiagnostics(logger, new(), Guid.NewGuid().ToString("N"));
        try
        {
            var config = ConfigurationMigration.Normalize(options.Value);
            if (!PlaybackInfoActionFilter.IsHostCompatible || !config.Diagnostics.PlaybackResponseAnalysis) return;
            log = new(logger, config.Diagnostics, Guid.NewGuid().ToString("N"));
            var values = context.ActionArguments.Values;
            var progress = values.OfType<PlaybackProgressInfo>().SingleOrDefault();
            var stop = values.OfType<PlaybackStopInfo>().SingleOrDefault();
            if ((progress is null) == (stop is null)) return;
            var session = progress is not null ? progress.PlaySessionId : stop!.PlaySessionId;
            if (!RuleEvaluator.Identity(context.HttpContext.User, out var device, out var user)) return;
            var credential = PlaybackCredential.Resolve(context.HttpContext.User, devices, out _);
            var proof = credential is null ? null : sessions.Find(user, credential.Key, session);
            if (proof is null || proof.Ambiguous || proof.CredentialDevice != credential!.Device
                || (device != proof.Device && device != credential.Device)
                || proof.Item != (progress?.ItemId ?? stop!.ItemId)
                || !string.Equals(proof.Source, progress is not null ? progress.MediaSourceId : stop!.MediaSourceId, StringComparison.OrdinalIgnoreCase)
                || RuleEvaluator.SelectVerified(user, proof.Device, config) is null) return;
            var observation = timeline.Report(proof, stop is not null, DateTimeOffset.UtcNow);
            if (observation is null) return;
            log.Write(LogLevel.Debug, stop is null ? 3230 : 3231,
                "Playback timeline report; kind={Kind}; negotiationRef={NegotiationRef}; reportedPositionTicks={PositionTicks}; absoluteStreamStartTicks={StartTicks}; originalRuntimeTicks={RuntimeTicks}; streamRequests={StreamRequests}; failed={Failed}; reportedPlayMethod={ReportedMethod}; nativeEffectivePlayMethod={EffectiveMethod}; positionBasis=client-reported-unverified; playerRelativePosition=unknown; absolutePlaybackPosition=unknown; reportAndResumeUnchanged=true",
                stop is null ? "progress" : "stopped", PlaybackPolicySessions.SessionReference(session), progress is not null ? progress.PositionTicks : stop!.PositionTicks,
                observation.AbsoluteStreamStartTicks, observation.OriginalRuntimeTicks, observation.StreamRequests, stop?.Failed, reportedMethod?.ToString(), progress?.PlayMethod.ToString());
        }
        catch (Exception error) { log.Failure(3239, "timeline-observation-failed-native-report-unchanged", error); }
    }
}
