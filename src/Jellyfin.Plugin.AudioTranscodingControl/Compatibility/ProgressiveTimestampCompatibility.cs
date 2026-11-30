// SPDX-License-Identifier: GPL-3.0-only
using Microsoft.AspNetCore.Mvc.Filters;
namespace Jellyfin.Plugin.AudioTranscodingControl.Compatibility;

/// <summary>Independent native timestamp option; caller must first validate the complete playback scope.</summary>
internal static class ProgressiveTimestampCompatibility
{
    internal static bool Apply(ActionExecutingContext context,bool enabled,bool copyingAudio,long? runtime)
    {
        var eligible=enabled&&!copyingAudio&&runtime is >0;
        if(eligible)context.ActionArguments["copyTimestamps"]=true;
        return eligible;
    }
}
