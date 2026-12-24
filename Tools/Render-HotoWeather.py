"""Render seamless stereo weather effects and short storm responses with NumPy."""
from pathlib import Path
import sys
import wave

sys.path.insert(0, str(Path(__file__).parent / '.sprite-deps'))
import numpy as np

folder = Path(__file__).resolve().parents[1] / 'Assets/Hoto/Resources/HotoWeather'
folder.mkdir(exist_ok=True)
rate = 24000
rng = np.random.default_rng(93051)
tau = np.pi * 2


def band(n, center, width, source=rng):
    bins = np.fft.rfftfreq(n, 1/rate)
    mask = np.exp(-.5*((bins-center)/width)**2)
    mask[bins < 32] = 0
    a = np.fft.irfft(np.fft.rfft(source.normal(size=n))*mask, n=n)
    return a / a.std()


def write(name, channels):
    a = np.stack(channels, axis=1)
    a = .86*np.tanh(a)
    with wave.open(str(folder / (name + '.wav')), 'wb') as f:
        f.setparams((2, 2, rate, 0, 'NONE', ''))
        f.writeframes(np.int16(32767*a).tobytes())


def breeze():
    n = 16*rate
    phase = np.arange(n)*tau/n
    air = band(n, 174, 95)
    channels = []
    for side in [0, .38]:
        gust = (.5 + .27*np.sin(phase*3 + side) + .14*np.sin(phase*5+2) + .08*np.sin(phase*13))
        low = .085*air + .064*band(n, 280, 135)
        leaves = .082*band(n, 2470, 1890) + .047*band(n, 573, 43)
        channels.append(low*(.63+gust) + leaves*gust**2)
    write('Wind', channels)


def shower():
    # A shared distant shower with slow swells and individual, softly panned impacts.
    drops = np.random.default_rng(4822)
    n = 18*rate
    phase = tau*np.arange(n)/n
    swell = .94 + .11*np.sin(phase*3) + .07*np.sin(phase*7+1) + .045*np.sin(phase*19)
    distant = .031*band(n, 720, 335, drops) + .026*band(n, 2050, 940, drops)
    channels = []
    for _ in range(2):
        mist = .027*band(n, 1160, 470, drops) + .038*band(n, 3340, 1450, drops)
        channels.append((distant + mist)*swell)

    # Most drops hit leaves or ground. A few nearer ones fall into water.
    for _ in range(1350):
        start = drops.integers(n)
        pan = drops.uniform(.06, .94)
        puddle = drops.random() < .085
        decay = drops.uniform(.009, .032)
        t = np.arange(int(rate*decay*6))/rate
        attack = 1 - np.exp(-t/drops.uniform(.0008, .0026))
        env = attack*np.exp(-t/decay)
        k = drops.uniform(610, 1510) if puddle else drops.uniform(900, 3350)
        spray = band(len(t), k*1.25, k*.41, drops)
        if puddle:
            spray = .52*spray + 1.25*np.sin(tau*k*t*(1 + 2.6*t))*np.exp(-t*44)
        hit = spray*env*drops.uniform(.075, .215)*swell[start]
        # Wrap the decay across the loop boundary.
        samples = (start + np.arange(len(t))) % n
        channels[0][samples] += hit*np.sqrt(1-pan)
        channels[1][samples] += hit*np.sqrt(pan)
    write('Rain', channels)


def thunder(take):
    n = 5*rate
    t = np.arange(n)/rate
    bass = band(n, 78 + 13*take, 47)
    channels = []
    for side in [0, .057]:
        crack = (.29*band(n, 302, 230) + .13*band(n, 1700, 1040))*np.exp(-t*6)
        a = (.30*bass + .14*band(n, 132, 78)) * np.exp(-t*.7)
        for delay in [.22, .63, 1.18, 2.2, 3.05]:
            u = (t-delay-side) / (.12+.12*delay)
            a += band(n, 97, 59)*np.exp(-u*u)*.39*np.exp(-delay*.53)
        channels.append((a + crack)*np.clip(t*56,0,1)*np.clip((5-t)*2,0,1))
    write('Thunder'+str(take),channels)


def clearing():
    t = np.arange(rate*2)/rate
    channels = []
    for side in [-1,1]:
        a = np.zeros(len(t))
        for i, f in enumerate([587.33,880,1174.66]):
            u = np.maximum(0,t-i*.135)
            phase = tau*f*u
            a += (.17 + (i-1)*side*.05)*np.minimum(1,u*80)*np.exp(-u*4.1)*(np.sin(phase)+.21*np.sin(2.014*phase))
        channels.append(a*np.minimum(1, (2-t)*4))
    write('Clear',channels)


if __name__ == '__main__':
    breeze()
    shower()
    thunder(0)
    thunder(1)
    clearing()

