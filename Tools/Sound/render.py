"""Build the practice room cue-sports sound library from the CC0 takes in input/.
Dependencies: Python 3.9+, NumPy, scipy, ffmpeg. See SOURCES.md for sources.
"""
import os
import subprocess
from pathlib import Path

import numpy as np
from scipy.io import wavfile
from scipy import signal

HERE = Path(__file__).resolve().parent
DEST = HERE.parents[1] / "Game" / "Sound"
DEST.mkdir(parents=True, exist_ok=True)
FS = 48000
rng = np.random.default_rng(151042)
uniform = rng.uniform


def decode(num):
    result = subprocess.check_output([
        os.environ.get('FFMPEG','ffmpeg'), '-loglevel', 'error',
        '-i', str(HERE / 'input' / f'{num}.mp3'), '-ac','1','-ar',str(FS),
        '-f','s16le','-'])
    return np.frombuffer(result, dtype='<i2') / 32768.


def bp(x, lo, hi, order=2):
    sos = signal.butter(order, [lo, hi], fs=FS,btype='bandpass',output='sos')
    return signal.sosfilt(sos,x)


def peak(x):
    return x/max(abs(x))


def rms(x):
    return x/np.sqrt(np.mean(x*x))


def write(name,x):
    assert np.isfinite(x).all() and np.max(np.abs(x)) < 1.
    if name in ('room','roll','slide','draw'):
        # Rotate periodic sequence to a low-amplitude, low-slope seam.
        score=np.abs(x)+14*np.abs(x-np.roll(x,1,axis=0))
        if x.ndim==2: score=score.sum(axis=1)
        x=np.roll(x,-np.argmin(score),axis=0)
    wavfile.write(DEST / f'{name}.wav', FS,np.rint(x*32767.).astype('<i2'))


# Keep several milliseconds of lead-in at the edit point, fade in quietly,
# and damp the original room sound so our spatial mixer owns the ambience.
recordings={num:decode(num) for num in (350918,443067,443066,42364)}
t = np.arange(16800)/FS


def take(num, start, length, ratio=1., decay=.10, lo=90, hi=15200):
    rec=recordings[num]
    start = int(start*FS)
    length = int(length*FS)
    x=bp(rec[start:start+length],lo,hi)
    x[:18]*=np.linspace(0.,1.,18)
    x[-length//5:]*=np.linspace(1.,0.,len(x[-length//5:]))**2
    x=signal.resample(x,round(len(x)/ratio))
    out=np.pad(x,(0,len(t)-len(x)))
    return peak(out*np.exp(-t/decay))


def modes(freqs, delay, decay):
    """Short, inharmonic stick/slate response, with no synthesized room tail."""
    z=np.maximum(t-delay,0.)
    tail=0.
    for i,f in enumerate(freqs):
        factor=uniform(.98,1.02)
        tail+=np.sin(2*np.pi*f*factor*z)*np.exp(-z*(1.+i*.22)/decay)*uniform(.6,1.)
    return peak(tail)


def brush(delay, attack, decay, lo, hi):
    noise=bp(rng.normal(size=len(t)),lo,hi)
    z=np.maximum(t-delay,0.)
    return peak(noise*np.exp(-z/decay)*(-np.expm1(-z/attack)))


def finish(name, x, strength, cutoff):
    # Normalize only after mixing. Playback uses a continuous impulse curve.
    x=bp(x,54,cutoff)
    x=peak(x)
    x=np.tanh((1.06+.14*strength)*x)
    x[-2300:]*=np.linspace(1.,0.,2300)**2
    write(name,peak(x)*10**(-2/20))


def render(i):
    level=i//2
    f=level/2
    rate=[1.021,.976,.994,1.034,1.014,.98][i]
    # Woody cue strikes. The tip contact remains centered on the attack.
    cue_starts=[(350918,7.0954,.19),(350918,3.9326,.18),
                (350918,9.8058,.19),(350918,7.0954,.19),
                (350918,13.3458,.074),(350918,9.8058,.18)]
    cue=take(*cue_starts[i],rate,.055,125)
    tip=take(350918,.26155,.127,rate*.90,.020,960)
    cue+=tip*(.27+.43*f)
    cue+=modes([275,417,684,1161],.00145,.008)*.16
    cue+=brush(.0011,.0001,.0026,980,7250)*(.075+.10*f)
    finish(f'cue{i}',cue,f,7800+8500*f)

    # Ball on ball. Use several clean, isolated takes.
    balls=[(350918,3.7521,.142),(350918,7.5989,.166),
           (350918,.4116,.175),(443067,5.0678,.142),
           (350918,.2616,.126),(350918,.4116,.161)]
    ball=take(*balls[i],rate,.124,310)
    ball+=modes([1620,2330,2820,3530],.00124,.0022)*(.095+.09*f)
    ball+=brush(.00131,.00007,.00092,3970,10100)*(.037+.102*f)
    # Low-level transmission to the frame adds body on loud contacts.
    ball+=modes([243,516,910],.0029,.012)*(.015+.021*f)
    finish(f'ball{i}',ball,f,8150+9000*f)

    # Direct rubber impact. A short dry rebound with a softer slate response.
    rail=take(42364,.3782,.159,rate*(.93+.115*f),.095,82,6300)
    body=take(443067,5.2290,.151,.99*rate,.080,85,2950)
    rail+=body*(.155 if i%2==0 else .255)
    rail+=modes([163,311,613],.0021,.0153)*.12
    rail+=brush(.0016,.00022,.0034,1120,5350)*(.047+.063*f)
    finish(f'rail{i}',rail,f,3620+3100*f)

    # Jaw impacts use the rubber take and a slightly brighter leather contact.
    jaw=take(42364,.3782,.156,rate*(1.09+.09*f),.069,130,7700)
    jaw+=take(443066,4.15255,.106,rate,.044,261)*(.22+.23*f)
    jaw+=brush(.0024,.00032,.0062,915,6590)*(.053+.088*f)
    jaw+=modes([490,835,1060,1350],.00213,.0065)*.14
    finish(f'jaw{i}',jaw,f,5820+4150*f)

    # A pocket lip thump and leather tick. The separate net contact is timed
    # by the game's simulation rather than printed onto the same sound.
    drop=take(443066,4.2781,.102,rate*(.86+.12*f),.126,96)
    drop+=take(443066,4.15255,.104,rate*.997,.068,190)*(.21+.23*f)
    drop+=brush(.0030,.00043,.010,1040,5400)*.13
    drop+=modes([173,251,483,945],.003,.025)*.19
    drop+=brush(.012,.007,.029,185,652)*.085
    # A sliding leather/facing rasp and a short muted pocket cavity.
    drop+=brush(.007,.002,.024,640,2750)*(.11+.10*f)
    drop+=np.roll(take(443066,4.431,.093,rate*1.05,.046,132,1850),int(FS*uniform(.021,.038)))*(.071+.125*f)
    finish(f'drop{i}',drop,f,5800+4200*f)

    # Cotton mesh sways and leather settles, with a smaller secondary knock.
    net=take(443066,6.83162,.193,rate*(.84+.08*f),.043,99,1750)*.59
    net+=brush(.0019,.006,.026,434,3600)*.33
    net+=brush(.0008,.002,.020,83,613)*.24
    net+=brush(uniform(.046,.062),.004,.034,210,960)*.21
    net+=brush(uniform(.063,.077),.009,.043,660,3190)*.067
    net+=modes([193,305,427],uniform(.048,.071),.014)*(.060+.027*f)
    finish(f'net{i}',net,f,3730+850*f)


def cyc(n,lo,hi):
    """Periodic band-limited noise. Use FFT bins to eliminate boundary jumps."""
    hz=np.fft.rfftfreq(n,1/FS)
    spec=np.fft.rfft(rng.normal(size=n))
    spec*=np.minimum((hz/lo)**2,1.)/(1.+(hz/hi)**4)
    return rms(np.fft.irfft(spec,n))


def loops():
    n=FS*3
    # Warm, very close felt friction and faint wheel-like resonance.
    low=cyc(n,66,204)
    felt=cyc(n,141,565)
    nap=cyc(n,608,2180)
    motion=cyc(n,3.,14.)
    roll=low*.91+felt*(.45+.07*motion)+nap*(.081+.012*cyc(n,6.,42.))
    roll*=1.+.053*cyc(n,3.,11.)
    write('roll',rms(roll)*10**(-18/20))

    # Glide and spin-induced slip. Knuckle/bridge sounds use a quieter,
    # finer fabric texture. Loop lengths accommodate arbitrary charge holds.
    slide=cyc(n,342,971)*(.55+.14*cyc(n,8,35))+cyc(n,1190,3810)*(.21+.062*cyc(n,6,40))
    slide+=.51*cyc(n,112,351)
    write('slide',rms(slide)*10**(-19/20))
    draw=cyc(n,386,1490)*(.45+.14*cyc(n,3,12))+cyc(n,1260,7030)*(.27+.043*cyc(n,2,28))
    draw+=.34*cyc(n,208,620)
    write('draw',rms(draw)*10**(-19/20))
    n=FS*16
    # No chatter, no music. A diffuse air bed over a shared building rumble.
    t=np.arange(n)/FS
    common=cyc(n,41.,116.)+.17*cyc(n,108,376)
    common+=.074*np.sin(2*np.pi*100*t+.14*np.sin(t*np.pi*.25))
    stereo=[]
    for ch in range(2):
        x=common+.33*cyc(n,62.,188.)+.19*cyc(n,150,552)+.069*cyc(n,500,2840)
        x+=.017*cyc(n,1600,8360)
        x*=1+.030*cyc(n,.31,.81)
        stereo.append(rms(x)*10**(-24/20))
    write('room',np.stack(stereo,axis=1))


def accents():
    # Ball-contact grains: one burst only when several collisions occur
    # in a single physics step. Scatter attacks instead of summing peaks.
    for i in range(3):
        cloud=np.zeros_like(t)
        for j in range(3+3*i):
            offset=round((.0016+.0025*j+uniform(-.00045,.00045))*FS)
            num,at=[(350918,.262),(443067,5.0682),(350918,.412),(350918,7.5993)][(j+i)%4]
            click=take(num,at,.076,uniform(.938,1.068),.031,302,12400)
            cloud+=np.roll(click,offset)*uniform(.76,1.04)*(.91**j)
        finish(f'cluster{i}',cloud,i*.5,14000)
    # Voices triggered by cue acceleration and offset cue-tip strikes.
    for i in range(2):
        swish=brush(.00035,.013,.027,313,1430)+.37*brush(.003,.007,.018,1240,4850)
        finish(f'swish{i}',swish,.5,6700)
        tip=brush(.00048,.00017,.0041,850,6500)+.26*brush(.001,.0004,.0081,260,1800)
        finish(f'tip{i}',tip,.5,10300)


if __name__=='__main__':
    for i in range(6):
        render(i)
    loops()
    accents()
