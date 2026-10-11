# WebGL size reduction

Validated on Unity 6000.3.6f1, WebGL, 2026-10-11.

| Measurement | Before | After |
| --- | ---: | ---: |
| Complete build | 58.48 MiB | 38.48 MiB |
| Skybox, packed uncompressed | 18.00 MiB | 192.2 KiB |
| Music, packed uncompressed | 19.78 MiB (10 tracks) | 1.35 MiB (1 track) |
| Windmill, packed uncompressed | 1018.6 KiB | 67.1 KiB |

Complete build reduction: 20.00 MiB, 34.2%.

## Changes

- Skybox: WebGL override at 256 pixels per cubemap face, automatic compressed format, high compression quality. Existing source PNG, material, GUID and default importer settings retained.
- AudioManager prefab: retain only 01 - Jam Toast. The existing playlist repeats it. Other source tracks remain available in the project and are excluded by having no build dependencies.
- Remaining music: compressed in memory, quality 0.2, 32000 Hz sample-rate override.
- Windmill: replace the 42.4-second stereo MP3 with a 4-second mono WAV loop derived from a stationary part of the original recording, low-pass downsampled to 22050 Hz, with a 250 ms equal-power crossfade. Move the asset through Unity to preserve its GUID and all clip references.
- WAV includes 1024 leading silent samples and a smpl chunk that loops over the audio after this padding, following [Unity Web audio loop guidance](https://docs.unity3d.com/6000.3/Documentation/Manual/webgl-audio.html#loop-issues).
- Move TMP example Resources into Demo Assets so unused samples are excluded from builds. Keep LiberationSans, LilitaOne and gameplay font references.

## Validation

- Final incremental WebGL build succeeded, 0 errors. Unity reported 851 warnings (baseline 856); existing warnings were outside this asset-size task.
- Identical gzip-compressed WASM and framework sizes before/after; reduction comes from game data/assets.
- Unity verified one music entry, windmill reference resolving to the replacement WAV, and no enabled-scene dependencies on other tracks or TMP samples.
- Verified 64 moved demo files/metadata against Git blob hashes: byte-for-byte unchanged, including GUIDs.
- User-modified skybox material and Level01 scene have unchanged SHA-256 hashes.
- WAV validation: no clipping; seam delta 36 PCM units versus RMS 396.7; correct RIFF size and smpl loop bounds.
- Browser runtime was unavailable. Gameplay rendering and audible looping in a browser were not executed.

## Artifacts

- Build: tmp/webgl-size-build/index.html (serve over HTTP with Content-Encoding: gzip for .gz files).
- Original build report: tmp/webgl-size-before-build.txt.
- Final build report: tmp/webgl-size-after-build.txt.
- WAV generation and validation: tmp/make-windmill-loop.py and tmp/webgl-size-windmill-loop.json.
- Temporary Unity editor helper removed after validation. No runtime scripts or project settings changed for this task. No commits or pushes.
