// SPDX-License-Identifier: GPL-3.0-only
using System.Security.Claims;
using System.Text.Json;
using Jellyfin.Api.Constants;
using Jellyfin.Plugin.AudioTranscodingControl.Configuration;
using Jellyfin.Plugin.AudioTranscodingControl.Policy;
using Jellyfin.Plugin.AudioTranscodingControl.Diagnostics;
using MediaBrowser.Model.Dlna;
using MediaBrowser.Model.Entities;
using Microsoft.Extensions.Logging;
using Xunit;
using Microsoft.Extensions.DependencyInjection;
using Jellyfin.Database.Implementations.Enums;
using Jellyfin.Data;
namespace Jellyfin.Plugin.AudioTranscodingControl.Tests;

public sealed class MultiCodecTests
{
    private static TranscodingRule Rule(AudioCodecCapability codec,int? channels=null,int? bitrate=null)=>new(){IsEnabled=true,AllDevices=true,AllUsers=true,TargetCodec=codec.Id,QualityMode=codec.QualityMode,
        MaxAudioChannels=channels??codec.Channels.LastOrDefault(),MaxAudioBitrate=bitrate??codec.Bitrates.LastOrDefault()};
    private static ClaimsPrincipal Identity()=>new(new ClaimsIdentity([new(InternalClaimTypes.UserId,Guid.NewGuid().ToString()),new(InternalClaimTypes.DeviceId,"synthetic-device")],"synthetic"));

    [Fact]public void RegistryIsAuthoritativeForEverySupportedChannelAndBitrate()
    {
        foreach(var codec in CodecRegistry.All.Where(c=>c.UnsupportedReason is null))
        {
            foreach(var ch in codec.Channels.DefaultIfEmpty(0))foreach(var rate in codec.Bitrates.DefaultIfEmpty(0))
            {
                var r=Rule(codec,ch,rate);var error=ConfigurationMigration.RuleError(r);
                if(!CodecRegistry.AllowedBitrates(codec,ch).Contains(rate)&&codec.QualityMode=="bitrate")Assert.NotNull(error);else Assert.Null(error);
            }
            var invalid=Rule(codec);invalid.MaxAudioChannels=99;Assert.NotNull(ConfigurationMigration.RuleError(invalid));
            invalid=Rule(codec);invalid.QualityMode="automatic";Assert.NotNull(ConfigurationMigration.RuleError(invalid));
        }
        Assert.Null(CodecRegistry.Find("dts"));Assert.Null(CodecRegistry.Find("truehd"));Assert.Null(CodecRegistry.Find("invented"));
    }
    [Fact]public void InputProfilesUseOnlyTrustedCodecProfileMetadataAndUnknownsDoNotMatch()
    {
        var audio=new MediaStream{Codec="dts",Channels=6,Title="Atmos DTS:X filename is not evidence",Profile="DTS-HD MA"};
        Assert.Equal("dts-hd-ma",CodecRegistry.SourceProfile(audio));audio.Profile="DTS-HD MA + DTS:X";Assert.Equal("dts-x",CodecRegistry.SourceProfile(audio));
        audio.Codec="eac3";audio.Profile="Dolby Digital Plus + Dolby Atmos";Assert.Equal("eac3-joc",CodecRegistry.SourceProfile(audio));
        var r=Rule(CodecRegistry.Find("ac3")!);r.AllInputCodecs=false;r.InputCodecs=["eac3-joc"];Assert.True(CodecRegistry.InputMatches(r,audio));
        audio.Profile=null!;Assert.False(CodecRegistry.InputMatches(r,audio));r.AllInputCodecs=true;audio.Codec="unknown";Assert.False(CodecRegistry.InputMatches(r,audio));audio.Codec="aac";audio.Channels=null;Assert.False(CodecRegistry.InputMatches(r,audio));
    }
    [Fact]public void InputsParticipateInFirstMatchButLegacyStereoExceptionDoesNotFallThrough()
    {
        var a=Rule(CodecRegistry.Find("ac3")!);var b=Rule(CodecRegistry.Find("aac")!);a.AllInputChannels=false;a.InputChannels=[6,8];
        var config=new PluginConfiguration{SchemaVersion=3,IsEnabled=true,Rules=[a,b]};var audio=new MediaStream{Codec="eac3",Channels=2};
        Assert.Same(b,RuleEvaluator.Select(Identity(),config,audio:audio));a.AllInputChannels=true;a.LegacyPreserveMonoStereo=true;
        Assert.Same(a,RuleEvaluator.Select(Identity(),config,audio:audio));
    }
    [Fact]public void MigrationIsIdempotentPreservesIdentityScopesTimestampsAndDetailDiagnostics()
    {
        var old=new PluginConfiguration{SchemaVersion=2,IsEnabled=true,ExperimentalProgressiveMkvTimestampPreservation=true,Rules=[new(){IsEnabled=true,DeviceIds=["synthetic"],AllUsers=true,PreserveStereo=true,PreserveCompatibleAudio=false}],Diagnostics=new(){DeviceProfileChanges=true,Level="Information"}};
        var next=ConfigurationMigration.Normalize(old,out var changed);Assert.True(changed);Assert.Equal(3,next.SchemaVersion);Assert.True(next.ExperimentalProgressiveMkvTimestampPreservation);Assert.True(next.EnableDebugLogging);
        Assert.Equal(old.Rules[0].Id,next.Rules[0].Id);Assert.Equal(old.Rules[0].DeviceIds,next.Rules[0].DeviceIds);Assert.True(next.Rules[0].AllUsers);Assert.True(next.Rules[0].LegacyPreserveMonoStereo);Assert.True(next.Rules[0].PreserveCompatibleAudio);
        var again=ConfigurationMigration.Normalize(next,out var repeated);Assert.False(repeated);Assert.Equal(JsonSerializer.Serialize(next),JsonSerializer.Serialize(again));
        var future=new PluginConfiguration{SchemaVersion=77,IsEnabled=true};Assert.False(ConfigurationMigration.Normalize(future).IsEnabled);Assert.Equal(77,future.SchemaVersion);
        Assert.False(ConfigurationMigration.Normalize(new()).EnableDebugLogging);
    }
    [Fact]public void OriginalAudioNeverAddsAnyAtcCodecChannelOrBitrateRestriction()
    {
        var original=HostFixture.Profile();var before=JsonSerializer.Serialize(original);var copy=AudioProfileTransformer.Transform(original,Rule(CodecRegistry.Find("original")!));
        Assert.NotNull(copy);Assert.Equal(before,JsonSerializer.Serialize(copy));Assert.Equal(before,JsonSerializer.Serialize(original));
    }
    [Fact]public void PathsAreNarrowedWithoutAddingUnofferedCodecsAndLosslessHasNoBitrateGuard()
    {
        var profile=HostFixture.Profile();var before=JsonSerializer.Serialize(profile);var r=Rule(CodecRegistry.Find("flac")!,6);
        var changed=AudioProfileTransformer.Transform(profile,r);Assert.NotNull(changed);
        Assert.DoesNotContain(changed.TranscodingProfiles,p=>p.Type==DlnaProfileType.Video&&p.Container=="ts");
        Assert.All(changed.TranscodingProfiles.Where(p=>p.Type==DlnaProfileType.Video),p=>{Assert.Equal("flac",p.AudioCodec);Assert.False(p.EnableAudioVbrEncoding);});
        Assert.DoesNotContain(changed.CodecProfiles.Where(p=>p.Codec=="flac").SelectMany(p=>p.Conditions),c=>c.Property==ProfileConditionValue.AudioBitrate);
        Assert.Equal(before,JsonSerializer.Serialize(profile));r.TargetCodec="vorbis";r.QualityMode="bitrate";r.MaxAudioBitrate=384000;Assert.Null(AudioProfileTransformer.Transform(profile,r));
    }
    [Theory][InlineData("ac3",8,6)][InlineData("aac",8,6)][InlineData("opus",7,6)][InlineData("flac",5,2)][InlineData("pcm_s24le",3,2)][InlineData("mp3",6,2)]
    public void OutputChannelsNeverUpmixOrTriggerNativeHlsLayoutUpsizing(string codec,int source,int expected)=>Assert.Equal(expected,CodecRegistry.EffectiveChannels(CodecRegistry.Find(codec)!,source,8));
    [Theory][InlineData("eac3")][InlineData("aac")][InlineData("opus")][InlineData("mp3")][InlineData("flac")][InlineData("alac")]
    public async Task NativePlaybackInfoUsesManuallyChosenOfferedTarget(string codec)
    {
        var fixture=new HostFixture("dts",8);var rule=Rule(CodecRegistry.Find(codec)!,codec is "mp3" or "alac"?2:6);
        using var server=PlaybackInfoIntegrationTests.CreateServer(fixture,c=>{c.Ac3Rule=new();c.SchemaVersion=3;c.Rules=[rule];});
        var request=PlaybackInfoIntegrationTests.Request(fixture);request.DeviceProfile!.TranscodingProfiles[1].AudioCodec+=",alac";
        var response=await PlaybackInfoIntegrationTests.Playback(server,fixture,request);Assert.Contains("AudioCodec="+codec,response.MediaSources[0].TranscodingUrl);
    }
    [Fact]public async Task MigratedMonoStereoPolicyBlocksLaterRulesInTheActualFilter()
    {
        var fixture=new HostFixture("aac",2);var first=new TranscodingRule{AllDevices=true,AllUsers=true,IsEnabled=true,PreserveStereo=true};var second=new TranscodingRule{AllDevices=true,AllUsers=true,IsEnabled=true,PreserveStereo=false};
        using var server=PlaybackInfoIntegrationTests.CreateServer(fixture,c=>{c.Ac3Rule=new();c.SchemaVersion=2;c.Rules=[first,second];});
        var result=await PlaybackInfoIntegrationTests.Playback(server,fixture,PlaybackInfoIntegrationTests.Request(fixture));Assert.True(result.MediaSources[0].SupportsDirectPlay);
    }
    [Fact]public void DebugOffSuppressesOptionalLevelsButKeepsRealErrorsAndTraceFallback()
    {
        var logger=new Recorder();var off=new PluginDiagnostics(logger,DiagnosticOptions.FromSwitch(false),"synthetic");off.Write(LogLevel.Information,1,"optional");off.Write(LogLevel.Trace,2,"optional");Assert.Empty(logger.Messages);off.Failure(3,"real-failure",new InvalidOperationException("never-log-this-secret"));Assert.Single(logger.Messages);Assert.DoesNotContain("never-log-this-secret",logger.Messages[0]);
        var on=new PluginDiagnostics(logger,DiagnosticOptions.FromSwitch(true),"synthetic");on.Write(LogLevel.Trace,4,"trace-detail");Assert.Contains("Trace",logger.Messages.Last());
    }
    private static void AddMkvOffer(DeviceProfile profile,string codecs)=>profile.TranscodingProfiles=[..profile.TranscodingProfiles,new(){Type=DlnaProfileType.Video,Context=EncodingContext.Streaming,Protocol=Jellyfin.Data.Enums.MediaStreamProtocol.http,Container="mkv",VideoCodec="hevc",AudioCodec=codecs,MaxAudioChannels="8"}];
    private static Dictionary<string,object?> Args(HostFixture f,string session,int index=1)=>new(){["itemId"]=f.Video.Id,["mediaSourceId"]=f.Source.Id,["container"]="mkv",["playSessionId"]=session,["audioStreamIndex"]=index,["audioCodec"]="aac",["audioBitRate"]=768000,["audioChannels"]=8,["allowVideoStreamCopy"]=true,["allowAudioStreamCopy"]=true,["videoCodec"]="hevc"};
    [Theory][InlineData(true)][InlineData(false)]
    public async Task TrackChangesCanSelectAnotherExplicitlyVerifiedCodecButNeverAnUnofferedOne(bool offered)
    {
        var fixture=new HostFixture();fixture.User.SetPermission(PermissionKind.EnableVideoPlaybackTranscoding,false);fixture.User.SetPermission(PermissionKind.EnablePlaybackRemuxing,false);
        fixture.Source.MediaStreams=[..fixture.Source.MediaStreams,new(){Index=2,Type=MediaStreamType.Audio,Codec="truehd",Channels=6,BitRate=1000000}];
        var first=Rule(CodecRegistry.Find("original")!);first.AllInputCodecs=false;first.InputCodecs=["eac3"];
        var next=Rule(CodecRegistry.Find("opus")!,6);next.AllInputCodecs=false;next.InputCodecs=["truehd"];
        using var server=PlaybackInfoIntegrationTests.CreateServer(fixture,c=>{c.Ac3Rule=new();c.SchemaVersion=3;c.Rules=[first,next];});
        var request=PlaybackInfoIntegrationTests.Request(fixture);if(offered)AddMkvOffer(request.DeviceProfile!,"ac3,opus");
        var info=await PlaybackInfoIntegrationTests.Playback(server,fixture,request);using var scope=server.Services.CreateScope();
        var args=Args(fixture,info.PlaySessionId!,2);await RealDevicePolicyTests.Run(scope.ServiceProvider,fixture,args);
        Assert.Equal(offered?"opus":"aac",args["audioCodec"]);Assert.Equal("hevc",args["videoCodec"]);
    }
    [Theory][InlineData("eac3")][InlineData("flac")][InlineData("alac")][InlineData("vorbis")][InlineData("pcm_s24le")][InlineData("mp2")]
    public async Task NativeSameCodecReencodeBugSafelyRetainsOriginalProgressiveRequest(string codec)
    {
        var fixture=new HostFixture(codec,codec is "mp2" or "alac"?2:6);fixture.User.SetPermission(PermissionKind.EnableVideoPlaybackTranscoding,false);fixture.User.SetPermission(PermissionKind.EnablePlaybackRemuxing,false);
        var rule=Rule(CodecRegistry.Find(codec)!,codec is "mp2" or "alac"?2:6);
        using var server=PlaybackInfoIntegrationTests.CreateServer(fixture,c=>{c.Ac3Rule=new();c.SchemaVersion=3;c.Rules=[rule];});
        var request=PlaybackInfoIntegrationTests.Request(fixture);AddMkvOffer(request.DeviceProfile!,codec);
        var info=await PlaybackInfoIntegrationTests.Playback(server,fixture,request);using var scope=server.Services.CreateScope();var args=Args(fixture,info.PlaySessionId!);
        await RealDevicePolicyTests.Run(scope.ServiceProvider,fixture,args);Assert.Equal("aac",args["audioCodec"]);Assert.Equal(768000,args["audioBitRate"]);
    }
    [Fact]public async Task CompatibleSevenChannelBitstreamIsNotNeedlesslyDownmixedForAnEncoderLayout()
    {
        var fixture=new HostFixture("flac",7);fixture.User.SetPermission(PermissionKind.EnableVideoPlaybackTranscoding,false);
        var rule=Rule(CodecRegistry.Find("flac")!,8);
        using var server=PlaybackInfoIntegrationTests.CreateServer(fixture,c=>{c.Ac3Rule=new();c.SchemaVersion=3;c.Rules=[rule];});
        var request=PlaybackInfoIntegrationTests.Request(fixture);AddMkvOffer(request.DeviceProfile!,"flac");
        var info=await PlaybackInfoIntegrationTests.Playback(server,fixture,request);using var scope=server.Services.CreateScope();var args=Args(fixture,info.PlaySessionId!);
        await RealDevicePolicyTests.Run(scope.ServiceProvider,fixture,args);Assert.Equal("flac",args["audioCodec"]);Assert.Equal(7,args["audioChannels"]);Assert.Equal(true,args["allowAudioStreamCopy"]);
    }
    private sealed class Recorder:ILogger
    {internal List<string> Messages=[];public IDisposable? BeginScope<TState>(TState state)where TState:notnull=>null;public bool IsEnabled(LogLevel level)=>level>=LogLevel.Information;public void Log<TState>(LogLevel level,EventId id,TState state,Exception? exception,Func<TState,Exception?,string> formatter)=>Messages.Add(formatter(state,exception));}
}

