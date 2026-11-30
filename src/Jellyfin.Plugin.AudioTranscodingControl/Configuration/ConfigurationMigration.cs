// SPDX-License-Identifier: GPL-3.0-only
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Jellyfin.Plugin.AudioTranscodingControl.Policy;

namespace Jellyfin.Plugin.AudioTranscodingControl.Configuration;

internal static class ConfigurationMigration
{
    internal const int CurrentSchema = 3;
    private static readonly Guid LegacyRuleId = new("a566031e-ce6c-49f7-b2d8-715d709b8d7b");
    internal static readonly int[] Bitrates = CodecRegistry.Ac3Bitrates; // Legacy AC3 fixture compatibility only.

    internal static PluginConfiguration Normalize(PluginConfiguration original) => Normalize(original, out _);

    internal static PluginConfiguration Normalize(PluginConfiguration original, out bool migrated)
    {
        var copy = JsonSerializer.Deserialize<PluginConfiguration>(JsonSerializer.SerializeToUtf8Bytes(original))!;
        migrated = copy.SchemaVersion < CurrentSchema;
        copy.Rules ??= [];
        copy.Diagnostics ??= new();
        if (copy.SchemaVersion > CurrentSchema)
        {
            copy.IsEnabled = false;
            return copy; // Caller must never persist this downgraded view over a future configuration.
        }

        if (copy.SchemaVersion < 2)
        {
            var legacy = copy.Ac3Rule;
            if (legacy is not null && (legacy.IsEnabled || !string.IsNullOrEmpty(legacy.DeviceId) || legacy.UserId != Guid.Empty))
            {
                copy.Rules = [.. copy.Rules, new()
                {
                    Id = LegacyRuleId, Name = "Migrated AC3 rule", IsEnabled = legacy.IsEnabled,
                    DeviceIds = string.IsNullOrEmpty(legacy.DeviceId) ? [] : [legacy.DeviceId],
                    UserIds = legacy.UserId == Guid.Empty ? [] : [legacy.UserId],
                    EnableDiagnostics = copy.EnableDebugLogging,
                }];
            }

            if (copy.EnableDebugLogging)
            {
                copy.Diagnostics = new() { Level = "Debug", DetailedRuleMatching = true, DeviceProfileChanges = true, PlaybackResponseAnalysis = true, PerformanceMeasurements = true };
            }
            copy.Ac3Rule = new();
        }
        if (migrated)
        {
            copy.EnableDebugLogging = copy.EnableDebugLogging || copy.Diagnostics.Level is "Debug" or "Trace" ||
                copy.Diagnostics.DetailedRuleMatching || copy.Diagnostics.DeviceProfileChanges || copy.Diagnostics.PlaybackResponseAnalysis || copy.Diagnostics.PerformanceMeasurements;
            foreach (var rule in copy.Rules.Where(r=>r is not null))
            {
                rule.LegacyPreserveMonoStereo=rule.PreserveStereo;
                rule.AllInputCodecs=true;rule.InputCodecs=[];rule.AllInputChannels=true;rule.InputChannels=[];rule.QualityMode="bitrate";
            }
            copy.SchemaVersion=CurrentSchema;
        }
        copy.Diagnostics=DiagnosticOptions.FromSwitch(copy.EnableDebugLogging);
        foreach(var rule in copy.Rules.Where(r=>r is not null))
        {rule.PreserveCompatibleAudio=true;rule.EnableDiagnostics=copy.EnableDebugLogging;}
        return copy;
    }

    internal static void CopyInto(PluginConfiguration source, PluginConfiguration destination)
    {
        destination.SchemaVersion = source.SchemaVersion;
        destination.IsEnabled = source.IsEnabled;
        destination.ExperimentalProgressiveMkvTimestampPreservation = source.ExperimentalProgressiveMkvTimestampPreservation;
        destination.Rules = source.Rules;
        destination.Diagnostics = source.Diagnostics;
        destination.UiLanguage = source.UiLanguage;
        destination.Ac3Rule = source.Ac3Rule;
        destination.EnableDebugLogging = source.EnableDebugLogging;
    }

    internal static string? RuleError(TranscodingRule? rule)
    {
        if (rule is null || rule.Id == Guid.Empty) return "missing-rule-id";
        if (string.IsNullOrWhiteSpace(rule.Name) || rule.Name.Length > 80) return "invalid-rule-name";
        var codecError=CodecRegistry.Validate(rule);if(codecError is not null)return codecError;
        if (rule.DeviceIds is null || rule.UserIds is null || rule.DeviceIds.Length > 256 || rule.UserIds.Length > 256) return "invalid-selection-list";
        if (rule.DeviceIds.Any(id => string.IsNullOrWhiteSpace(id) || id.Length > 512 || id.Any(char.IsControl)) || rule.UserIds.Contains(Guid.Empty)) return "invalid-selection-identity";
        if (rule.IsEnabled && ((!rule.AllDevices && rule.DeviceIds.Length == 0) || (!rule.AllUsers && rule.UserIds.Length == 0))) return "empty-explicit-selection";
        return null;
    }

    internal static string[] Errors(PluginConfiguration config)
    {
        var errors = new List<string>();
        if (config.SchemaVersion != CurrentSchema) errors.Add("unsupported-schema");
        if (config.Rules is null || config.Rules.Length > 64) errors.Add("too-many-or-missing-rules");
        else
        {
            errors.AddRange(config.Rules.Select(RuleError).OfType<string>());
            if (config.Rules.Where(r => r is not null).GroupBy(r => r.Id).Any(g => g.Count() > 1)) errors.Add("duplicate-rule-id");
        }
        if (config.UiLanguage is not ("en" or "de")) errors.Add("invalid-ui-language");
        return errors.Distinct().ToArray();
    }
}
