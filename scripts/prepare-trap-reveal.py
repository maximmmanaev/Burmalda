"""Rebuild the trap preview from the owner's MP3. Requires ffmpeg."""
import math
import struct
import subprocess
import sys
from pathlib import Path


def prepare(source):
    raw = subprocess.check_output([
        'ffmpeg', '-v', 'error', '-i', source, '-map', '0:a:0',
        '-ac', '1', '-ar', '44100', '-f', 's16le', '-',
    ])
    # The source is bass-heavy. Boost the upper band to match the step's
    # loudest A-weighted 45 ms window without clipping the low end.
    alpha = 1 - math.exp(-2 * math.pi * 1000 / 44100)
    low = 0.0
    output = bytearray()
    for (sample,) in struct.iter_unpack('<h', raw):
        low += alpha * (sample - low)
        mixed = round(1.5 * sample + 12 * (sample - low))
        if abs(mixed) > 0.62 * 32768:
            raise ValueError('Insufficient headroom. Check the source and gain.')
        output.extend(struct.pack('<h', mixed))
    return output


if __name__ == '__main__':
    target = Path(__file__).resolve().parents[1] / 'Assets/Resources/Ember/TrapRevealScrape.bytes'
    target.write_bytes(prepare(sys.argv[1]))
