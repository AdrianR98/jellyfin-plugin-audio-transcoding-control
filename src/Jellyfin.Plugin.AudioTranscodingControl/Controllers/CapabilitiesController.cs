// SPDX-License-Identifier: GPL-3.0-only
using System.Text.Json;
using Jellyfin.Plugin.AudioTranscodingControl.Configuration;
using Jellyfin.Plugin.AudioTranscodingControl.Policy;
using MediaBrowser.Common.Api;
using MediaBrowser.Controller.MediaEncoding;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace Jellyfin.Plugin.AudioTranscodingControl.Controllers;

/// <summary>Shares the authoritative codec registry with authenticated administrators.</summary>
/// <param name="encoder">Native configured encoder capabilities.</param>
[ApiController,Authorize(Policy=Policies.RequiresElevation),Route("AudioTranscodingControl/Capabilities")]
public sealed class CapabilitiesController(IMediaEncoder encoder):ControllerBase
{
    /// <summary>Returns codec limits, supported native paths and encoder availability.</summary>
    /// <returns>A sanitized registry snapshot without playback or identity data.</returns>
    [HttpGet]
    public IActionResult Get()=>new JsonResult(new { Schema=ConfigurationMigration.CurrentSchema, Codecs=CodecRegistry.All.Select(c=>new { Capability=c, BitratesByChannel=c.Channels.ToDictionary(n=>n.ToString(System.Globalization.CultureInfo.InvariantCulture),n=>CodecRegistry.AllowedBitrates(c,n)), Available=c.UnsupportedReason is null&&CodecRegistry.EncoderAvailable(c,encoder),SameCodecRequiresNativeCopy=CodecRegistry.SameCodecRequiresNativeCopy(c.Id) }).ToArray(),InputCodecs=CodecRegistry.InputKeys },new JsonSerializerOptions(JsonSerializerDefaults.Web));
}
