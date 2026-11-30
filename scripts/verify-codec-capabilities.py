"""Short synthetic FFmpeg 7.1.4-Jellyfin codec/mux tests, not client compatibility evidence."""
from pathlib import Path
import concurrent.futures,hashlib,json,subprocess,uuid
ROOT=Path(__file__).resolve().parents[1];FF=ROOT/'.local/server/jellyfin/ffmpeg.exe';FP=FF.with_name('ffprobe.exe')
OUT=ROOT/'.local'/('m3-codecs-'+uuid.uuid4().hex[:8]);OUT.mkdir(parents=True)
def run(args,cwd=None):return subprocess.run([str(x) for x in args],cwd=cwd,capture_output=True,timeout=45,creationflags=getattr(subprocess,'CREATE_NO_WINDOW',0))
version=run([FF,'-version']).stdout.decode().splitlines()[0];assert '7.1.4-Jellyfin' in version
source=OUT/'synthetic.mkv'
signal='|'.join(f'0.05*sin(2*PI*{110+n*73}*t)' for n in range(8))
made=run([FF,'-v','error','-f','lavfi','-i','testsrc2=size=128x72:rate=24:duration=3','-f','lavfi','-i',f'aevalsrc={signal}:s=48000:d=3:c=7.1','-c:v','libx265','-preset','ultrafast','-x265-params','pools=1:frame-threads=1:log-level=error','-pix_fmt','yuv420p10le','-c:a','pcm_s24le',source]);assert made.returncode==0
encoders={'ac3':('ac3',640000),'eac3':('eac3',640000),'aac':('libfdk_aac',640000),'opus':('libopus',512000),'mp3':('libmp3lame',256000),'dts':('dca',768000),'flac':('flac',0),'alac':('alac',0),'truehd':('truehd',0),'pcm_s16le':('pcm_s16le',0),'pcm_s24le':('pcm_s24le',0),'vorbis':('libvorbis',384000),'mp2':('mp2',384000)}
def trial(job):
 codec,channels,mux=job;encoder,bitrate=encoders[codec];folder=OUT/f'{codec}-{channels}-{mux}';folder.mkdir();target=folder/('stream.mkv' if mux=='mkv' else 'master.m3u8')
 args=[FF,'-hide_banner','-v','warning','-i',source,'-t','1','-map','0:v','-map','0:a','-c:v','copy','-c:a',encoder,'-ac',channels]
 if bitrate:args+=['-b:a',min(bitrate,channels*128000) if codec!='dts' else min(bitrate,channels*136000)]
 if mux!='mkv':args+=['-f','hls','-hls_time','1','-hls_list_size','0','-hls_segment_type','fmp4' if mux=='hls-fmp4' else 'mpegts']
 args+=[target];result=run(args,cwd=folder);(folder/'ffmpeg.log').write_bytes(result.stderr)
 streams=[]
 if result.returncode==0:
  probe=run([FP,'-v','error','-show_streams','-show_format','-of','json',target]);
  if probe.returncode==0:
   data=json.loads(probe.stdout);streams=[{k:s.get(k) for k in ['codec_type','codec_name','channels','channel_layout','sample_rate','bits_per_raw_sample','bit_rate']} for s in data['streams']]
 return {'codec':codec,'encoder':encoder,'channels':channels,'mux':mux,'ffmpegExit':result.returncode,'streams':streams,'reason':next((x for x in result.stderr.decode('utf-8','replace').splitlines() if any(w in x.lower() for w in ['experimental','not supported','not implemented','unsupported','invalid','could not'])),None)}
jobs=[(codec,n,mux) for codec in encoders for n in [1,2,6,8] for mux in ['mkv','hls-ts','hls-fmp4']]
with concurrent.futures.ThreadPoolExecutor(max_workers=4) as pool:results=list(pool.map(trial,jobs))
report={'ffmpeg':version,'syntheticOnly':True,'noClientCompatibilityClaim':True,'trials':results}
(OUT/'capabilities.json').write_text(json.dumps(report,indent=2)+'\n');(ROOT/'work/m3-capability-run.private.json').write_text(json.dumps({'run':str(OUT),'source':str(source)}))
for codec in encoders:
 print(json.dumps({'codec':codec,'valid':[str(x['channels'])+'/'+x['mux'] for x in results if x['codec']==codec and x['ffmpegExit']==0 and any(s['codec_name']==codec or codec=='dts' and s['codec_name']=='dts' for s in x['streams'])],'reasons':sorted(set(x['reason'] for x in results if x['codec']==codec and x['reason']))}),flush=True)
