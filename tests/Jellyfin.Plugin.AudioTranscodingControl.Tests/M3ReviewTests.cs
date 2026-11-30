// SPDX-License-Identifier: GPL-3.0-only
using System.Reflection;
using System.Text.Json;
using Jellyfin.Plugin.AudioTranscodingControl.Configuration;
using Jellyfin.Plugin.AudioTranscodingControl.Diagnostics;
using Jellyfin.Plugin.AudioTranscodingControl.Filters;
using Jellyfin.Plugin.AudioTranscodingControl.Policy;
using MediaBrowser.Common.Configuration;
using MediaBrowser.Model.Serialization;
using MediaBrowser.Model.Dlna;
using MediaBrowser.Model.Entities;
using MediaBrowser.Model.MediaInfo;
using MediaBrowser.Model.Dto;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Logging;
using Xunit;

namespace Jellyfin.Plugin.AudioTranscodingControl.Tests;

public sealed class M3ReviewTests
{
    [Fact]public void PinnedHostIdentityIsRecognized()=>Assert.True(PlaybackInfoActionFilter.IsHostCompatible,
        typeof(MediaBrowser.Controller.Library.IUserManager).Assembly.GetName().Version+" / "+typeof(Jellyfin.Api.Models.MediaInfoDtos.PlaybackInfoDto).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion);
    [Theory]
    [InlineData(0, "bad")][InlineData(0, "0")][InlineData(0, "-1")][InlineData(0, "")]
    [InlineData(1, "bad")][InlineData(1, "0")][InlineData(1, "-1")][InlineData(1, "2147483648")]
    [InlineData(2, "bad")][InlineData(2, "0")][InlineData(2, "-1")][InlineData(2, "")]
    public void ExplicitInvalidClientCapsNeverBecomeFallbackPermission(int field,string value)
    {
        var profile=HostFixture.Profile();
        if(field==0)profile.TranscodingProfiles[0].MaxAudioChannels=value;
        else profile.CodecProfiles=[new(){Type=CodecType.VideoAudio,Codec="ac3",Conditions=[new(ProfileConditionType.LessThanEqual,field==1?ProfileConditionValue.AudioChannels:ProfileConditionValue.AudioBitrate,value,true)]}];
        Assert.DoesNotContain(CodecRegistry.VerifiedMkvOffers(profile),p=>p.Codec=="ac3"&&p.ProgressiveAllowed);
    }

    [Fact]public void MissingOptionalCapsRetainAc3AndroidSeamAndPositiveCapsStayTight()
    {
        var profile=HostFixture.Profile();var offer=Assert.Single(CodecRegistry.VerifiedMkvOffers(profile),p=>p.Codec=="ac3");
        Assert.True(offer.ProgressiveAllowed);Assert.Equal(8,offer.MaxChannels);Assert.Equal(int.MaxValue,offer.MaxBitrate);
        profile.TranscodingProfiles[0].MaxAudioChannels="2";
        profile.CodecProfiles=[new(){Type=CodecType.VideoAudio,Codec="ac3",Conditions=[new(ProfileConditionType.LessThanEqual,ProfileConditionValue.AudioBitrate,"192000",true)]}];
        offer=Assert.Single(CodecRegistry.VerifiedMkvOffers(profile),p=>p.Codec=="ac3");Assert.Equal(2,offer.MaxChannels);Assert.Equal(192000,offer.MaxBitrate);
    }

    [Fact]public void OriginalDecisionsAreUnboundedOnlyWhereInputScopesExplicitlyAllowIt()
    {
        var f=new HostFixture("unrecognized",12);var original=new TranscodingRule{TargetCodec="original",QualityMode="original",MaxAudioChannels=0,MaxAudioBitrate=0,IsEnabled=true,AllDevices=true,AllUsers=true};
        var config=new PluginConfiguration{SchemaVersion=3,IsEnabled=true,Rules=[original]};
        Assert.Same(original,RuleEvaluator.Select(f.Principal(),config,audio:f.Source.MediaStreams[1]));
        Assert.NotNull(SourceSelection.Audio(f.Source,1,out _,allowUnrestrictedMetadata:true));Assert.Null(SourceSelection.Audio(f.Source,1,out _));
        original.AllInputCodecs=false;original.InputCodecs=["aac"];Assert.Null(RuleEvaluator.Select(f.Principal(),config,audio:f.Source.MediaStreams[1]));
        original.AllInputCodecs=true;original.AllInputChannels=false;original.InputChannels=[6];Assert.Null(RuleEvaluator.Select(f.Principal(),config,audio:f.Source.MediaStreams[1]));
        original.AllInputChannels=true;original.TargetCodec="ac3";original.QualityMode="bitrate";original.MaxAudioChannels=6;original.MaxAudioBitrate=640000;Assert.Null(RuleEvaluator.Select(f.Principal(),config,audio:f.Source.MediaStreams[1]));
    }

    [Fact]public void StoredFutureSchemaRejectsOlderUpdateWithoutMutatingOrSaving()
    {
        // Exercise the real update method without publishing a process-wide Plugin.Instance.
        var plugin=(Plugin)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(Plugin));
        typeof(Plugin).GetField("_configurationGate",BindingFlags.NonPublic|BindingFlags.Instance)!.SetValue(plugin,new object());
        typeof(Plugin).GetField("_logger",BindingFlags.NonPublic|BindingFlags.Instance)!.SetValue(plugin,Microsoft.Extensions.Logging.Abstractions.NullLogger<Plugin>.Instance);
        var future=new PluginConfiguration{SchemaVersion=99,IsEnabled=true,UiLanguage="de"};
        typeof(Plugin).GetProperty("Configuration")!.GetSetMethod(true)!.Invoke(plugin,[future]);var before=JsonSerializer.Serialize(future);
        var error=Assert.Throws<ArgumentException>(()=>plugin.UpdateConfiguration(new PluginConfiguration{SchemaVersion=3}));
        Assert.Contains("Stored configuration uses a future schema",error.Message);
        Assert.Equal(before,JsonSerializer.Serialize(plugin.Configuration));Assert.Same(future,plugin.Configuration);
    }

    [Theory][InlineData(false)][InlineData(true)]
    public void OfferMismatchIsProvisionalAndDebugOffDoesNotAnalyzeOutput(bool debug)
    {
        var logger=new Recorder();var diagnostics=new PluginDiagnostics(logger,DiagnosticOptions.FromSwitch(debug),"review");
        var context=new ActionExecutedContext(new ActionContext(new DefaultHttpContext(),new RouteData(),new ActionDescriptor()),[],new object())
        {Result=new ObjectResult(new PlaybackInfoResponse{MediaSources=[new MediaSourceInfo{TranscodingUrl="/Videos/synthetic/stream.mkv?AudioCodec=aac&AudioBitrate=768000"}]})};
        typeof(PlaybackInfoActionFilter).GetMethod("AnalyzeResponse",BindingFlags.NonPublic|BindingFlags.Static)!.Invoke(null,[context,new TranscodingRule(),true,diagnostics]);
        if(!debug)Assert.Empty(logger.Entries);
        else {var entry=Assert.Single(logger.Entries,x=>x.Id==2503);Assert.Equal(LogLevel.Debug,entry.Level);Assert.Contains("Provisional",entry.Text);Assert.Contains("ffmpeg-output-not-observed=true",entry.Text);Assert.Contains("playback-failure-not-established=true",entry.Text);}
    }
    private sealed class Recorder:ILogger
    {
        internal List<(int Id,LogLevel Level,string Text)> Entries=[];
        public IDisposable? BeginScope<TState>(TState state)where TState:notnull=>null;
        public bool IsEnabled(LogLevel level)=>true;
        public void Log<TState>(LogLevel level,EventId id,TState state,Exception? exception,Func<TState,Exception?,string> formatter)=>Entries.Add((id.Id,level,formatter(state,exception)));
    }
}
