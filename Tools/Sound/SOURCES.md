# Practice room audio

## Source recordings

These four pool recordings were marked [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) on the individual Freesound pages at the time of retrieval. The reproducible source files in `input/` are Freesound's high-quality MP3 previews. The output WAVs are processed game assets derived from those previews. The recording locations, balls and microphones differ across takes.

| File | Author and source | Use |
|---|---|---|
| [350918.mp3](https://cdn.freesound.org/previews/350/350918_1147184-hq.mp3) | csaszi — [BILLIARD pool shots- CsG.wav](https://freesound.org/people/csaszi/sounds/350918/) | Cue strike, tip and ball transient layers |
| [443067.mp3](https://cdn.freesound.org/previews/443/443067_8282799-hq.mp3) | AmberdeMeillon — [Pool_Table_Ball_Hit.WAV](https://freesound.org/people/AmberdeMeillon/sounds/443067/) | Ball click and low table response |
| [443066.mp3](https://cdn.freesound.org/previews/443/443066_8282799-hq.mp3) | AmberdeMeillon — [Pool_Table_Ball_Hit_Sink.WAV](https://freesound.org/people/AmberdeMeillon/sounds/443066/) | Selected knocks and resonances for pocket impacts, jaw and net |
| [42364.mp3](https://cdn.freesound.org/previews/42/42364_450724-hq.mp3) | mccarthy@bedmas.com — [pool-ball-bounce-off-rail.wav](https://freesound.org/people/mccarthy%40bedmas.com/sounds/42364/) | Direct rubber contact for rail and pocket jaw |

The jaw and net are designed effects combining sampled impacts with filtered noise and damped resonances. The rolling, sliding, room, bridge friction and cue air layers are synthesized in the script. The three break accents scatter very short excerpts of ball contacts from the first two recordings.

## Rebuild

With Python 3.9+, NumPy, SciPy and FFmpeg installed, run these commands from the project root. Set the FFMPEG environment variable if the executable is outside PATH. The generator replaces the 47 WAVs in Game/Sound, and the checks work independently of the generator. Neither tool is needed to play the game.

```sh
python3 Tools/Sound/render.py
python3 Tools/Sound/check.py
```

All sounds are 48 kHz PCM16. The 36 primary mono impact variants are peak-normalized to −2 dBFS after filtering and dynamic shaping. Within each event category, variants 0 and 1 are light, 2 and 3 medium, 4 and 5 strong. Each pair uses alternate takes, playback-rate changes, or different noise and body layers. The engine determines actual event gain and position.

The three-second mono roll loop has −18 dBFS RMS at unity gain. The sixteen-second stereo room loop has −24 dBFS RMS per channel. The three-second mono bridge draw and cloth slip loops each have −19 dBFS RMS. All four loops cover the complete file and use exact periodic spectra. The room and surface layers are intended for quiet playback.

## In-game layers

The cue stroke starts with quiet friction under the bridge hand while the player holds the power control. Release adds a brief air sound. Off-centre shots bring out a separate tip texture, triggered by the simulation's cue event.

Ball speed controls the rolling bed. The sliding layer follows the contact point velocity on the cloth, so a strong draw shot and a freely rolling ball have different timbres even at the same linear speed. Short attack and release envelopes smooth the transition into pure rolling and silence. The listener remains at table level as the camera changes views.

For a packed break the mixer keeps one distinct leading contact, then adds a lower-level scattered sample burst. It reduces gain on dense successive frames. In quieter pairs, both collisions sound independently. The pocket lip responds to entrance speed and the net comes later at the simulated catch time.
