// SPDX-License-Identifier: GPL-3.0-only
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using Jellyfin.Data.Enums;
using MediaBrowser.Controller.MediaEncoding;
using MediaBrowser.Model.Dlna;
using MediaBrowser.Model.Entities;
using Jellyfin.Plugin.AudioTranscodingControl.Configuration;

namespace Jellyfin.Plugin.AudioTranscodingControl.Policy;

internal sealed record AudioCodecCapability(string Id, string Name, string Encoder, int[] Channels, int[] Bitrates, string QualityMode, string[] Paths, string? UnsupportedReason = null);

/// <summary>Version-pinned native video-path capabilities, not a claim of client or receiver support.</summary>
internal static class CodecRegistry
{
    internal static readonly int[] Ac3Bitrates = [32000,40000,48000,56000,64000,80000,96000,112000,128000,160000,192000,224000,256000,320000,384000,448000,512000,576000,640000];
    private static readonly int[] GenericBitrates = [32000,48000,64000,96000,128000,160000,192000,224000,256000,320000,384000,448000,512000,576000,640000];
    internal static readonly AudioCodecCapability[] All = [
        new("original","Original audio / native passthrough","copy",[],[],"original",["native"]),
        new("ac3","Dolby Digital (AC3)","ac3",[1,2,6],Ac3Bitrates,"bitrate",["mkv","hls-ts","hls-fmp4"]),
        new("eac3","Dolby Digital Plus (E-AC3)","eac3",[1,2,6],Ac3Bitrates,"bitrate",["mkv","hls-ts","hls-fmp4"]),
        new("aac","AAC","libfdk_aac",[1,2,6],GenericBitrates,"bitrate",["mkv","hls-ts","hls-fmp4"]),
        new("opus","Opus","libopus",[1,2,6,8],GenericBitrates,"bitrate",["mkv","hls-fmp4"]),
        new("mp3","MP3","libmp3lame",[1,2],[32000,40000,48000,56000,64000,80000,96000,112000,128000,160000,192000,224000,256000],"bitrate",["mkv","hls-ts","hls-fmp4"]),
        new("flac","FLAC (lossless)","flac",[1,2,6,8],[],"lossless",["mkv","hls-fmp4"]),
        new("alac","ALAC (lossless, mono/stereo)","alac",[1,2],[],"lossless",["mkv","hls-fmp4"]),
        new("pcm_s16le","PCM 16-bit","pcm_s16le",[1,2,6,8],[],"uncompressed",["mkv"]),
        new("pcm_s24le","PCM 24-bit","pcm_s24le",[1,2,6,8],[],"uncompressed",["mkv"]),
        new("vorbis","Vorbis","libvorbis",[1,2,6,8],GenericBitrates,"bitrate",["mkv"]),
        new("mp2","MP2 (native fixed bitrate)","mp2",[1,2],[128000,256000],"bitrate",["mkv"]),
        new("dts","DTS","dca",[1,2,6],[],"lossless",[],"native-command-does-not-enable-experimental-dca-encoder"),
        new("truehd","Dolby TrueHD","truehd",[1,2,6],[],"lossless",[],"native-command-does-not-enable-experimental-truehd-encoder")
    ];
    internal static AudioCodecCapability? Find(string? id) => All.FirstOrDefault(c => c.Id == id && c.UnsupportedReason is null);
    internal static readonly string[] InputKeys = ["ac3","eac3","eac3-joc","aac","opus","mp3","mp2","flac","alac","pcm_s16le","pcm_s24le","pcm_s32le","vorbis","truehd","truehd-atmos","dts","dts-hd-ma","dts-hd-hra","dts-x"];
    internal static string NormalizeSource(string? codec) => codec?.ToLowerInvariant() is "dca" ? "dts" : codec?.ToLowerInvariant() ?? "unknown";
    internal static string SourceProfile(MediaStream audio)
    {
        var codec=NormalizeSource(audio.Codec);var profile=audio.Profile??"";
        if(codec=="dts")return profile.Contains("DTS:X",StringComparison.OrdinalIgnoreCase)?"dts-x":profile.Contains("DTS-HD MA",StringComparison.OrdinalIgnoreCase)?"dts-hd-ma":profile.Contains("DTS-HD HRA",StringComparison.OrdinalIgnoreCase)?"dts-hd-hra":codec;
        if(profile.Contains("Dolby Atmos",StringComparison.OrdinalIgnoreCase)||profile.Equals("JOC",StringComparison.OrdinalIgnoreCase))
            return codec=="eac3"?"eac3-joc":codec=="truehd"?"truehd-atmos":codec;
        return codec;
    }
    internal static bool InputMatches(TranscodingRule rule, MediaStream audio) => (rule.TargetCodec=="original" || audio.Channels is >=1 and <=8&&InputKeys.Contains(NormalizeSource(audio.Codec)))&&
        (rule.AllInputCodecs || rule.InputCodecs.Contains(NormalizeSource(audio.Codec)) || rule.InputCodecs.Contains(SourceProfile(audio))) &&
        (rule.AllInputChannels || audio.Channels.HasValue && rule.InputChannels.Contains(audio.Channels.Value));
    internal static string? Validate(TranscodingRule r)
    {
        var codec=Find(r.TargetCodec);if(codec is null)return "unsupported-target-codec";
        if(r.QualityMode!=codec.QualityMode)return "unsupported-quality-mode";
        if(r.TargetCodec=="original") { if(r.MaxAudioChannels!=0||r.MaxAudioBitrate!=0)return "original-must-not-have-audio-limits"; }
        else {
            if(!codec.Channels.Contains(r.MaxAudioChannels))return "unsupported-codec-channels";
            if(codec.QualityMode=="bitrate" ? !AllowedBitrates(codec,r.MaxAudioChannels).Contains(r.MaxAudioBitrate) : r.MaxAudioBitrate!=0)return "unsupported-codec-bitrate";
            if(r.TargetCodec=="mp2"&&r.MaxAudioBitrate!=r.MaxAudioChannels*128000)return "mp2-requires-native-fixed-bitrate";
        }
        if(r.InputCodecs is null||r.InputChannels is null||r.InputCodecs.Length>InputKeys.Length||r.InputChannels.Length>8||r.InputCodecs.Any(c=>!InputKeys.Contains(c))||r.InputChannels.Any(c=>c is <1 or >8))return "invalid-input-filter";
        if(r.IsEnabled&&(!r.AllInputCodecs&&r.InputCodecs.Length==0||!r.AllInputChannels&&r.InputChannels.Length==0))return "empty-explicit-input-filter";
        return null;
    }
    internal static int[] AllowedBitrates(AudioCodecCapability c,int channels) => c.Bitrates.Where(b=>b>=(c.Id is "ac3" or "eac3"&&channels==6?64000:c.Id=="vorbis"?channels switch {1=>32000,2=>48000,6=>96000,8=>256000,_=>int.MaxValue}:0)&&(c.Id!="mp2"||b==channels*128000)).ToArray();
    internal static bool SupportsPath(AudioCodecCapability c, TranscodingProfile path) => c.Paths.Contains(path.Protocol==MediaStreamProtocol.http&&path.Container is "mkv" or "matroska"?"mkv":path.Protocol==MediaStreamProtocol.hls&&path.Container=="ts"?"hls-ts":path.Protocol==MediaStreamProtocol.hls&&path.Container=="mp4"?"hls-fmp4":"unsupported");
    internal static bool Contains(string? list,string codec) => list?.Split(',',StringSplitOptions.TrimEntries|StringSplitOptions.RemoveEmptyEntries).Contains(codec,StringComparer.OrdinalIgnoreCase)==true;
    internal static int EffectiveChannels(AudioCodecCapability codec, params int[] limits) => codec.Channels.Where(n=>n<=limits.Min()).DefaultIfEmpty(0).Max();
    // StreamingHelpers.GetStreamingState excludes lossless and validator-omitted encoders
    // when input/output codecs are identical and audio copy is unavailable. Never trigger its null codec.
    internal static bool SameCodecRequiresNativeCopy(string codec)=>codec is "eac3" or "flac" or "alac" or "vorbis" or "pcm_s16le" or "pcm_s24le" or "mp2";
    internal static VerifiedAudioOffer[] VerifiedMkvOffers(DeviceProfile original)
    {
        var result=new List<VerifiedAudioOffer>();
        foreach(var codec in All.Where(c=>c.UnsupportedReason is null&&c.Paths.Contains("mkv")))
        {
            // AC3 retains the already proven Android-TV HLS-negotiation/MKV-request seam.
            // Other codecs require an explicit original MKV transcoding offer, never a display name.
            var paths=original.TranscodingProfiles.Where(p=>p.Type==DlnaProfileType.Video&&p.Context==EncodingContext.Streaming&&Contains(p.AudioCodec,codec.Id)&&
                (codec.Id=="ac3"&&SupportsPath(codec,p)||p.Protocol==MediaStreamProtocol.http&&p.Container is "mkv" or "matroska")).ToArray();
            if(paths.Length==0)continue;
            var guards=original.CodecProfiles.Where(p=>p.Type==CodecType.VideoAudio&&(string.IsNullOrEmpty(p.Codec)||Contains(p.Codec,codec.Id))).ToArray();
            // Absence is optional; an explicit invalid cap is never converted into permission.
            var limits=guards.SelectMany(g=>g.Conditions).Where(c=>c.Property is ProfileConditionValue.AudioChannels or ProfileConditionValue.AudioBitrate).ToArray();
            static bool Positive(string? value,out int n)=>int.TryParse(value,NumberStyles.None,CultureInfo.InvariantCulture,out n)&&n>0;
            if(paths.Any(p=>p.MaxAudioChannels is not null&&!Positive(p.MaxAudioChannels,out _))||limits.Any(c=>!Positive(c.Value,out _)))continue;
            int Limit(ProfileConditionValue field,int fallback)=>limits.Where(c=>c.Property==field).Select(c=>int.Parse(c.Value,CultureInfo.InvariantCulture)).Append(fallback).Min();
            var channels=paths.Select(p=>p.MaxAudioChannels is null?8:int.Parse(p.MaxAudioChannels,CultureInfo.InvariantCulture)).Append(8).Min();
            var safe=paths.All(p=>p.Conditions.Length==0)&&guards.All(p=>string.IsNullOrEmpty(p.Container)&&string.IsNullOrEmpty(p.SubContainer)&&p.ApplyConditions.Length==0&&p.Conditions.All(c=>c.Property is ProfileConditionValue.AudioChannels or ProfileConditionValue.AudioBitrate&&c.Condition is ProfileConditionType.Equals or ProfileConditionType.LessThanEqual));
            result.Add(new(codec.Id,Math.Min(channels,Limit(ProfileConditionValue.AudioChannels,8)),Limit(ProfileConditionValue.AudioBitrate,int.MaxValue),safe));
        }
        return result.ToArray();
    }
    internal static bool Compatible(TranscodingRule rule, MediaStream audio, int? channelLimit=null, int? bitrateLimit=null) => NormalizeSource(audio.Codec)==rule.TargetCodec && audio.Channels>0 && audio.Channels<= (channelLimit??rule.MaxAudioChannels)
        && (Find(rule.TargetCodec)?.QualityMode!="bitrate" || audio.BitRate is >0 && audio.BitRate<=(bitrateLimit??rule.MaxAudioBitrate));

    private static readonly ConcurrentDictionary<string,Lazy<HashSet<string>>> Probes=new(StringComparer.OrdinalIgnoreCase);
    internal static bool EncoderAvailable(AudioCodecCapability c,IMediaEncoder encoder)
    {
        if(c.Id=="original")return true;
        if(c.UnsupportedReason is not null)return false;
        if(c.Id is "ac3" or "aac" or "mp3" or "opus" or "flac" or "alac")return encoder.CanEncodeToAudioCodec(c.Id);
        if(c.Id=="vorbis")return encoder.SupportsEncoder("libvorbis");
        // Jellyfin 10.11.11's video helper accepts exact codecs that its audio-only validator omits.
        // Probe the native configured executable once, with fixed read-only arguments and bounded IO.
        try{return encoder.SupportsEncoder(c.Encoder)||Probes.GetOrAdd(encoder.EncoderPath,p=>new(()=>Probe(p))).Value.Contains(c.Encoder);}catch(Exception){return false;}
    }
    private static HashSet<string> Probe(string path)
    {
        using var process=new Process { StartInfo=new(path){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true} };
        process.StartInfo.ArgumentList.Add("-hide_banner");process.StartInfo.ArgumentList.Add("-encoders");
        process.Start();using var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(5));
        try {
            var output=ReadBounded(process.StandardOutput,timeout.Token);var error=ReadBounded(process.StandardError,timeout.Token);
            Task.WhenAll(output,error,process.WaitForExitAsync(timeout.Token)).GetAwaiter().GetResult();
            return process.ExitCode==0?output.Result.Split('\n').Select(l=>l.Split(' ',StringSplitOptions.RemoveEmptyEntries)).Where(parts=>parts.Length>1&&parts[0].Length==6&&parts[0][0]=='A').Select(parts=>parts[1]).ToHashSet(StringComparer.Ordinal):[];
        }catch(Exception){if(!process.HasExited)process.Kill();return [];}
    }
    private static async Task<string> ReadBounded(StreamReader reader,CancellationToken token)
    {
        var result=new System.Text.StringBuilder();var buffer=new char[2048];int count;
        while((count=await reader.ReadAsync(buffer.AsMemory(),token).ConfigureAwait(false))>0){if(result.Length+count>262144)throw new IOException("encoder-list-too-large");result.Append(buffer,0,count);}return result.ToString();
    }
}
