// SPDX-License-Identifier: GPL-3.0-only
using System.Runtime.CompilerServices;
using Jellyfin.Plugin.AudioTranscodingControl.Policy;

namespace Jellyfin.Plugin.AudioTranscodingControl.Diagnostics;

/// <summary>Observation only: weakly tied to the bounded validated policy cache, never adjusts positions.</summary>
public sealed class PlaybackTimelineDiagnostics
{
    private readonly ConditionalWeakTable<PreparedPolicy, State> _states = new();
    private sealed class State
    {
        internal TimelineObservation Observation = new(null, null, 0);
        internal DateTimeOffset LastProgress;
        internal bool Stopped;
    }

    internal TimelineObservation Stream(PreparedPolicy proof, long? startTicks, long? runtimeTicks)
    {
        var state = _states.GetOrCreateValue(proof);
        lock (state)
        {
            state.Observation = new(startTicks, runtimeTicks, Math.Min(state.Observation.StreamRequests + 1, int.MaxValue - 1));
            state.Stopped = false;
            return state.Observation;
        }
    }

    internal TimelineObservation? Report(PreparedPolicy proof, bool stopped, DateTimeOffset now)
    {
        if (!_states.TryGetValue(proof, out var state)) return null;
        lock (state)
        {
            if (state.Stopped || (!stopped && now - state.LastProgress < TimeSpan.FromSeconds(30))) return null;
            if (stopped) state.Stopped = true; else state.LastProgress = now;
            return state.Observation;
        }
    }
}

internal sealed record TimelineObservation(long? AbsoluteStreamStartTicks, long? OriginalRuntimeTicks, int StreamRequests);
