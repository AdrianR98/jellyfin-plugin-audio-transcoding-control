# SPDX-License-Identifier: GPL-3.0-only
"""Small synthetic FFmpeg/ffprobe reproduction; no server, credentials or production media.

This replays the native command mechanism. It does not run an Android player or prove a fix.
"""
import argparse
import json
from pathlib import Path
import subprocess
import uuid


def execute(arguments):
    result = subprocess.run(arguments, capture_output=True, timeout=60,
                            creationflags=getattr(subprocess, 'CREATE_NO_WINDOW', 0))
    if result.returncode:
        raise RuntimeError('Synthetic FFmpeg/ffprobe command failed: ' + str(result.returncode))
    return result


def inspect(ffprobe, path):
    data = json.loads(execute([str(ffprobe), '-v', 'error', '-show_packets', '-show_streams',
        '-show_entries', 'packet=stream_index,pts_time,dts_time,flags:stream=index,codec_name,codec_type,channels',
        '-of', 'json', str(path)]).stdout)
    summary = {}
    for stream in data['streams']:
        packets = [p for p in data['packets'] if p['stream_index'] == stream['index']]
        pts = [float(p['pts_time']) for p in packets if 'pts_time' in p]
        dts = [float(p['dts_time']) for p in packets if 'dts_time' in p]
        summary[stream['codec_type']] = {
            'codec': stream['codec_name'], 'channels': stream.get('channels'),
            'firstPts': pts[0], 'minPts': min(pts), 'lastPts': max(pts), 'firstDts': dts[0],
            'dtsRegressions': sum(b < a for a, b in zip(dts, dts[1:])),
            'firstKeyframe': 'K' in packets[0].get('flags', '')}
    return summary


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--ffmpeg', type=Path, default=Path('.local/server/jellyfin/ffmpeg.exe'))
    parser.add_argument('--ffprobe', type=Path, default=Path('.local/server/jellyfin/ffprobe.exe'))
    parser.add_argument('--output-dir', type=Path)
    args = parser.parse_args()
    folder = args.output_dir or Path('.local') / ('timestamp-repro-' + uuid.uuid4().hex[:8])
    folder.mkdir(parents=True, exist_ok=False)  # Never overwrite an existing run.
    media = folder / 'synthetic.mkv'
    execute([str(args.ffmpeg), '-hide_banner', '-loglevel', 'error', '-n',
        '-f', 'lavfi', '-i', 'testsrc2=size=128x72:rate=24:duration=300',
        '-f', 'lavfi', '-i', 'anullsrc=r=48000:cl=5.1(side)',
        '-map', '0:v', '-map', '1:a', '-c:v', 'libx265', '-preset', 'ultrafast',
        '-pix_fmt', 'yuv420p10le', '-x265-params',
        'log-level=error:keyint=48:min-keyint=48:scenecut=0:bframes=4:pools=1:frame-threads=1',
        '-c:a', 'eac3', '-b:a', '640k', '-t', '300', str(media)])
    cases = [('start', 0, 'ac3', True, False),
             ('native-aac-seek', 108.033, 'libfdk_aac', True, False),
             ('atc-ac3-seek', 108.033, 'ac3', True, False),
             ('no-text-burn-filter', 108.033, 'ac3', False, False),
             ('copyts-experiment-only', 108.033, 'ac3', False, True),
             ('backward', 36.318, 'ac3', True, False)]
    results = []
    for name, offset, codec, filter_enabled, copyts in cases:
        output = folder / (name + '.mkv')
        command = [str(args.ffmpeg), '-hide_banner', '-loglevel', 'warning', '-n']
        if offset:
            command += ['-ss', str(offset)]
        command += ['-t', '8', '-fflags', '+genpts', '-i', str(media),
                    '-map', '0:v:0', '-map', '0:a:0', '-sn', '-codec:v:0', 'copy']
        if copyts:
            command += ['-copyts', '-avoid_negative_ts', 'disabled', '-start_at_zero']
        command += ['-codec:a:0', codec, '-ac', '6', '-ab', '640000']
        if filter_enabled:
            command += ['-af', 'asetpts=PTS-' + str(round(offset)) + '/TB']
        result = execute(command + [str(output)])
        observed = inspect(args.ffprobe, output)
        assert observed['video']['codec'] == 'hevc' and observed['audio']['channels'] == 6
        results.append({'case': name, 'absoluteStartSeconds': offset,
                        'clusterWarnings': result.stderr.count(b'Starting new cluster due to timestamp'),
                        'streams': observed})
    for entry in results[1:3]:
        assert entry['streams']['video']['minPts'] - entry['streams']['audio']['minPts'] > 100
    report = {'ffmpeg': execute([str(args.ffmpeg), '-version']).stdout.decode().splitlines()[0],
              'syntheticOnly': True, 'androidPlayerExecuted': False, 'cases': results}
    (folder / 'observations.json').write_text(json.dumps(report, indent=2) + '\n', encoding='utf-8')
    print(json.dumps(report, indent=2))


if __name__ == '__main__':
    main()
