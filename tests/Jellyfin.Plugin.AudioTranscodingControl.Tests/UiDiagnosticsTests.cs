// SPDX-License-Identifier: GPL-3.0-only
using Jellyfin.Plugin.AudioTranscodingControl.Controllers;
using MediaBrowser.Common.Api;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Jellyfin.Plugin.AudioTranscodingControl.Tests;

public sealed class UiDiagnosticsTests
{
    [Fact]
    public void BridgeRequiresNativeAdminPolicyAndRejectsArbitraryClientText()
    {
        var policy = Assert.Single(typeof(UiDiagnosticsController).GetCustomAttributes(typeof(AuthorizeAttribute), true).Cast<AuthorizeAttribute>());
        Assert.Equal(Policies.RequiresElevation, policy.Policy);
        var controller = new UiDiagnosticsController(NullLogger<UiDiagnosticsController>.Instance);
        var entry = new UiDiagnosticEvent { Event = "error", Step = "configuration", Code = "invalid-schema", Kind = "TypeError", Sequence = 1, Frames = ["normalize:123:4"] };
        var batch = new UiDiagnosticBatch { SessionId = Guid.NewGuid(), Events = [entry] };
        Assert.IsType<NoContentResult>(controller.Post(batch));
        batch.UiVersion = "0.2.3.0"; Assert.IsType<NoContentResult>(controller.Post(batch));
        batch.UiVersion = "arbitrary-private-text"; Assert.IsType<BadRequestResult>(controller.Post(batch));
        batch.UiVersion = null; // Cached older clients omit this field; the server must call it unknown.
        entry.Status = 204; Assert.IsType<NoContentResult>(controller.Post(batch));
        entry.Status = 0; Assert.IsType<BadRequestResult>(controller.Post(batch));
        entry.Status = null;
        entry.Frames = ["https://sentinel.invalid/private"];
        Assert.IsType<BadRequestResult>(controller.Post(batch));
        entry.Frames = []; entry.Element = "arbitrary-client-text";
        Assert.IsType<BadRequestResult>(controller.Post(batch));
        entry.Element = "none"; entry.Event = "arbitrary-client-text";
        Assert.IsType<BadRequestResult>(controller.Post(batch));
        entry.Event = "rule-action"; entry.Code = "delete"; entry.Result = "succeeded";
        entry.RuleId = Guid.NewGuid(); entry.RulePosition = 3; entry.RulesBefore = 3; entry.RulesAfter = 2; entry.Dirty = true;
        batch.UiVersion = "0.2.5.0"; Assert.IsType<NoContentResult>(controller.Post(batch));
        entry.Reason = "arbitrary-private-text"; Assert.IsType<BadRequestResult>(controller.Post(batch));
        entry.Reason = "none";
        entry.Event = "error"; batch.Events = Enumerable.Repeat(entry, 33).ToArray();
        Assert.IsType<BadRequestResult>(controller.Post(batch));
    }
    [Fact]
    public void CriticalUiDiagnosticReportsActualInstalledAssemblyVersion()
    {
        var logger = new VersionLogger();
        var controller = new UiDiagnosticsController(logger);
        controller.Post(new UiDiagnosticBatch { SessionId = Guid.NewGuid(), UiVersion = "0.4.0", Events = [new UiDiagnosticEvent { Event = "error", Step = "configuration", Code = "invalid-schema", Sequence = 1 }] });
        Assert.Contains("serverPluginVersion=" + typeof(Plugin).Assembly.GetName().Version + ";", logger.Text);
        Assert.Contains("clientUiVersion=0.4.0;", logger.Text);
    }

    private sealed class VersionLogger : Microsoft.Extensions.Logging.ILogger<UiDiagnosticsController>
    {
        public string Text = "";
        public bool IsEnabled(Microsoft.Extensions.Logging.LogLevel level) => true;
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public void Log<TState>(Microsoft.Extensions.Logging.LogLevel level, Microsoft.Extensions.Logging.EventId id, TState state, Exception? error, Func<TState, Exception?, string> formatter) => Text += formatter(state, error);
    }
}
