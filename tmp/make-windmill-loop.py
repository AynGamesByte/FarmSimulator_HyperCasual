import array
import json
import math
import pathlib
import struct
import wave

root = pathlib.Path(__file__).parent
with wave.open(str(root / 'webgl-size-windmill-original.wav'), 'rb') as source:
    assert source.getframerate() == 44100 and source.getnchannels() == 2
    original = array.array('h', source.readframes(source.getnframes()))

rate = 22050
overlap = rate // 4
length = rate * 4
first_frame = 5 * 44100
# Downmix and low-pass before halving the sample rate.
mono = []
for i in range(length + overlap):
    frame = first_frame + i * 2
    value = sum(weight * (original[(frame + offset) * 2] + original[(frame + offset) * 2 + 1]) / 2
                for offset, weight in zip(range(-2, 3), (1, 4, 6, 4, 1))) / 16
    mono.append(value)

loop = []
for i in range(overlap):
    phase = i / (overlap - 1) * math.pi / 2
    loop.append(round(mono[length + i] * math.cos(phase) + mono[i] * math.sin(phase)))
loop.extend(round(value) for value in mono[overlap:length])
assert len(loop) == length

# Unity's recommended WAV loop metadata keeps AAC encoder priming outside the loop.
padding = 1024
samples = array.array('h', [0] * padding + loop)
pcm = samples.tobytes()
fmt = struct.pack('<HHIIHH', 1, 1, rate, rate * 2, 2, 16)
smpl = struct.pack('<9I', 0, 0, round(1e9 / rate), 60, 0, 0, 0, 1, 0)
smpl += struct.pack('<6I', 0, 0, padding, padding + length - 1, 0, 0)
chunks = b'fmt ' + struct.pack('<I', len(fmt)) + fmt
chunks += b'data' + struct.pack('<I', len(pcm)) + pcm
chunks += b'smpl' + struct.pack('<I', len(smpl)) + smpl
output = root / 'webgl-size-windmill-loop.wav'
output.write_bytes(b'RIFF' + struct.pack('<I', len(chunks) + 4) + b'WAVE' + chunks)
rms = math.sqrt(sum(value * value for value in loop) / length)
report = dict(seconds=length / rate, sample_rate=rate, channels=1, bytes=output.stat().st_size,
              peak=max(abs(value) for value in loop), rms=rms,
              seam_delta=abs(loop[0] - loop[-1]), loop_start=padding, loop_end=padding + length - 1)
assert report['seam_delta'] < rms * 0.2 and report['peak'] < 32767
(root / 'webgl-size-windmill-loop.json').write_text(json.dumps(report, indent=2))
print(json.dumps(report))
