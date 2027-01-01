"""Check the packaged source WAVs for clipping, onset delay, loop seams and format."""
from pathlib import Path
import numpy as np
from scipy.io import wavfile

root = Path(__file__).resolve().parents[2] / "Game" / "Sound"


def load(name):
    rate, samples = wavfile.read(root / (name + '.wav'))
    assert rate == 48000 and samples.dtype == np.int16, name
    x = samples / 32768.
    assert np.max(abs(x)) < .999, name
    return x


for kind in ('cue','ball','rail','jaw','drop','net'):
    clips = []
    for i in range(6):
        clip = load(f'{kind}{i}')
        assert clip.ndim == 1 and len(clip) == 16800, (kind, i)
        assert abs(20*np.log10(np.max(abs(clip))) + 2) < .005, (kind, i)
        assert abs(clip[0]) < .001 and abs(clip[-1]) < .001, (kind, i)
        assert np.max(abs(clip[:192])) > .15, (kind, i)
        assert all(not np.array_equal(other, clip) for other in clips)
        clips.append(clip)
    print(kind, 'six unique one-shots, 48 kHz mono, onset <4 ms')

for name, shape, level in [('roll',(144000,),-18),('slide',(144000,),-19),('draw',(144000,),-19), ('room',(768000,2),-24)]:
    x=load(name)
    assert x.shape == shape
    assert np.max(abs(x[-1]-x[0])) < .002
    rms_db=10*np.log10(np.mean(x**2,axis=0))
    assert np.all(abs(rms_db-level) < .005)
    print(name, shape, 'RMS',rms_db,'dBFS')

for name,count in [('cluster',3),('tip',2),('swish',2)]:
    for i in range(count):
        x=load(f'{name}{i}')
        assert x.shape==(16800,)
        assert abs(20*np.log10(np.max(abs(x))) + 2) < .005
        assert np.max(abs(x[:600])) > .05
        assert abs(x[-1]) < .001
    print(name, count, 'variants')
