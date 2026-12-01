#!/usr/bin/env python3
# SPDX-License-Identifier: GPL-3.0-only
"""Synthetic reproduction of Jellyfin progressive MKV input seeking + audio PTS filter.

Requires ffmpeg and ffprobe on PATH. Uses disposable synthetic media only.
Does not contact or modify a Jellyfin server.
"""
import argparse
import shutil
import subprocess
import tempfile
from pathlib import Path


def run(*args):
    subprocess.run(args, check=True, stdout=subprocess.PIPE, stderr=subprocess.PIPE, text=True)


def first_packet_pts(path, stream):
    output = subprocess.check_output(
        ["ffprobe", "-v", "error", "-select_streams", stream, "-show_packets",
         "-show_entries", "packet=pts_time", "-of", "csv=p=0", str(path)], text=True)
    return float(next(line for line in output.splitlines() if line.strip()).split(",")[0])


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--keep", type=Path, metavar="DIR", help="Keep synthetic files in DIR")
    options = parser.parse_args()
    for program in ("ffmpeg", "ffprobe"):
        if shutil.which(program) is None:
            parser.error(f"{program} is required on PATH")
    temporary = None
    if options.keep:
        folder = options.keep.resolve()
        folder.mkdir(parents=True, exist_ok=True)
    else:
        temporary = tempfile.TemporaryDirectory(prefix="atc-seek-")
        folder = Path(temporary.name)
    try:
        source = folder / "synthetic-source.mkv"
        run("ffmpeg", "-hide_banner", "-nostdin", "-loglevel", "error", "-y",
            "-f", "lavfi", "-i", "testsrc2=size=160x90:rate=24:duration=16",
            "-f", "lavfi", "-i", "sine=frequency=440:sample_rate=48000:duration=16",
            "-c:v", "mpeg4", "-g", "48", "-q:v", "6", "-c:a", "eac3", "-b:a", "256k",
            "-shortest", str(source))
        pts = {}
        for name, add_audio_filter in (("native-seek", False), ("seek-plus-asetpts", True)):
            output = folder / f"{name}.mkv"
            command = ["ffmpeg", "-hide_banner", "-nostdin", "-loglevel", "error", "-y",
                       "-ss", "00:00:05.000", "-fflags", "+genpts", "-f", "matroska",
                       "-i", str(source), "-map", "0:v:0", "-map", "0:a:0",
                       "-c:v", "copy", "-c:a", "ac3", "-ac", "2", "-b:a", "192k"]
            if add_audio_filter:
                command += ["-af", "asetpts=PTS-5/TB"]
            run(*command, str(output))
            video = first_packet_pts(output, "v:0")
            audio = first_packet_pts(output, "a:0")
            pts[name] = (video, audio)
            print(f"{name:20} first_video_pts={video:8.3f}s first_audio_pts={audio:8.3f}s gap={video-audio:+8.3f}s")
        ordinary_gap = pts["native-seek"][0] - pts["native-seek"][1]
        filtered_gap = pts["seek-plus-asetpts"][0] - pts["seek-plus-asetpts"][1]
        print(f"Additional A/V start offset from asetpts: {filtered_gap-ordinary_gap:+.3f}s")
        if filtered_gap - ordinary_gap < 2:
            raise SystemExit("Timestamp shift not reproduced on this ffmpeg build")
    finally:
        if temporary:
            temporary.cleanup()


if __name__ == "__main__":
    main()
