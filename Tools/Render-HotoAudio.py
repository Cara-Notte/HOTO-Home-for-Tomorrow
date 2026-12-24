"""Render the original stereo scores and short mono wildlife cues with NumPy."""
from pathlib import Path
import sys
import wave
import numpy as np

RATE = 24000
TAU = 2 * np.pi
ROOT = Path(__file__).resolve().parents[1] / 'Assets/Hoto/Resources'
rng = np.random.default_rng(7107)


def save(folder, name, audio):
    path = ROOT / folder / (name + '.wav')
    path.parent.mkdir(exist_ok=True)
    with wave.open(str(path), 'wb') as out:
        out.setparams((1 if audio.ndim == 1 else 2, 2, RATE, 0, 'NONE', ''))
        out.writeframes(np.round(audio * 32767).astype('<i2').tobytes())


def pitch(note):
    return 12 * (int(note[-1]) + 1) + dict(C=0, D=2, E=4, F=5, G=7, A=9, B=11)[note[0]] + note.count('#') - note.count('b')


def noise(n, width=4):
    return np.convolve(rng.normal(size=n), np.ones(width) / np.sqrt(width), 'same')


def ramp(t):
    return np.clip(t, 0, 1)


# Plucked voices have an initial pick/hammer transient and faster decay of upper partials.
# Values give strike time, damping, and (frequency ratio, amplitude) partials.
PLUCKS = {
    'felt': (.008, 1.18, [(1, 1), (2.001, .43), (3.004, .23), (4.01, .10), (5.018, .068)]),
    'box': (.003, 1.9, [(1, 1), (2.003, .19), (4.13, .26), (6.87, .07)]),
    'nylon': (.003, 2.25, [(1, 1), (2, .54), (3, .19), (4, .055), (5, .14), (6, .062)]),
    'harp': (.006, 1.06, [(1, 1), (2, .32), (3, .16), (5, .13), (7, .035)]),
    'marimba': (.002, 4.2, [(1, 1), (4, .45), (9.22, .18)]),
    'pizz': (.004, 5.3, [(1, 1), (2, .69), (3, .32), (5, .27), (6, .2), (7, .08)]),
    'bass': (.009, 2.6, [(1, 1), (2, .58), (3, .35), (4, .1)]),
    'spinet': (.002, 3.2, [(1, .95), (2, .52), (3, .41), (4, .31), (5, .20), (7, .12), (9, .08)])
}
WINDS = {
    'flute': (.081, [1, .18, .06, .018]),
    'reed': (.028, [1, .09, .48, .065, .17, .04, .075]),
    'accordion': (.035, [.86, .56, .31, .18, .15, .073, .047]),
    'strings': (.36, [.77, .44, .26, .14, .07, .039, .025])
}


def instrument(voice, key, length):
    t = np.arange(round(length * RATE)) / RATE
    f = 440 * 2 ** ((key - 69 + rng.uniform(-.025, .025)) / 12)
    phase = TAU * f * t
    if voice in PLUCKS:
        attack, damp, partials = PLUCKS[voice]
        decay = damp * t * (f / 300) ** .28
        tone = sum(g * np.sin(phase * k) * np.exp(-decay * (1 + .65 * (k-1)))
                   for k, g in partials if k*f < 10500)
        if voice == 'felt':
            tone = tone * .65 + .35 * np.sin(phase * 1.002) * np.exp(-decay)
        tone += noise(len(t), 10) * .047 * np.exp(-t * 95)
        return tone * ramp(t / attack) * ramp((length-t) / min(length / 3, .18))
    attack, spectrum = WINDS[voice]
    phase += .27 * np.sin(TAU * rng.uniform(4.3, 5.2) * t) * ramp(t * 3) - .45 * ramp(t * 22)
    spread = .006 if voice == 'strings' else .003
    tone = 0
    for k, gain in enumerate(spectrum, 1):
        p = phase * k
        partial = np.sin(p)
        if voice in ('strings', 'accordion'):
            partial = .55*partial + .27*np.sin(p*(1-spread)) + .18*np.sin(p*(1+spread))
        tone += gain * partial
    if voice == 'flute':
        tone += noise(len(t), 8) * (.019 + .11*np.exp(-t*18))
    return tone * ramp(t/attack) * ramp((length-t)/min(length*.35, attack+.08)) * (.87 + .13*np.cos(t*5))


class Score:
    def __init__(self, name, bpm, beats, changes):
        self.name = name
        self.beat = 60 / bpm
        self.beats = beats
        self.chords = [[pitch(x) for x in chord.split()] for chord in changes]
        self.mix = np.zeros((round(RATE*self.beat*beats*len(changes)), 2))

    def place(self, bar, pos, wavelet, gain, pan):
        at = round(((bar*self.beats + pos)*self.beat + rng.uniform(-.011, .011))*RATE) % len(self.mix)
        stereo = wavelet[:, None] * np.sqrt([1-pan, 1+pan]) * gain * rng.uniform(.91, 1.05)
        n = min(len(stereo), len(self.mix)-at)
        self.mix[at:at+n] += stereo[:n]
        self.mix[:len(stereo)-n] += stereo[n:]

    def note(self, bar, pos, voice, key, dur, gain, pan=0):
        self.place(bar, pos, instrument(voice, key, dur*self.beat), gain, pan)

    def tune(self, voice, gain, pan, phrase, start=0, swing=0):
        # Each | spans a bar. Dashes tie the previous note and dots leave space.
        for bar, measure in enumerate(phrase.split('|'), start):
            tokens = measure.split()
            def timing(i):
                return self.beats * (i + swing*(i % 2)) / len(tokens)
            for i, token in enumerate(tokens):
                if token in ('.', '-'):
                    continue
                end = i+1
                while end < len(tokens) and tokens[end] == '-':
                    end += 1
                self.note(bar, timing(i), voice, pitch(token), timing(end)-timing(i), gain, pan)

    def brush(self, bar, pos, gain, pan):
        t = np.arange(2700)/RATE
        hiss = np.diff(rng.normal(size=len(t)+1))
        self.place(bar, pos, hiss*ramp(t/.012)*np.exp(-t*43)*ramp((.11-t)/.02), gain, pan)

    def finish(self):
        # Short stereo room response. Circular convolution keeps late reflections across the seam.
        for side in range(2):
            t = np.arange(RATE*2)/RATE
            ir = noise(len(t), 7)*np.exp(-t*3.7)*ramp((t-.025)/.06)
            ir *= .185 / np.linalg.norm(ir)
            dry = self.mix[:, side]
            dry += np.fft.irfft(np.fft.rfft(dry)*np.fft.rfft(ir, n=len(dry)), n=len(dry))
        audio = .78*np.tanh(self.mix * (.122 / np.sqrt(np.mean(self.mix**2))))
        # Join at a shared zero crossing without silencing tails.
        i = np.argmin(np.max(abs(audio[:RATE//8]), axis=1))
        audio = np.roll(audio, -i, 0)
        print(self.name, round(len(audio)/RATE, 2), 's, peak', round(abs(audio).max(), 3))
        save('HotoMusic', self.name, audio)


def diary():
    s = Score('Diary', 74, 4, [
        'C3 G3 B3 E4','B2 G3 C4 E4','A2 E3 G3 C4','E3 G3 B3 D4',
        'F2 C3 A3 E4','E2 C3 G3 E4','D3 A3 C4 F4','G2 D3 A3 B3',
        'A2 E3 B3 C4','G2 E3 G3 B3','F2 C3 G3 A3','C3 G3 B3 E4',
        'D3 A3 C4 F4','E3 G3 B3 E4','F2 C3 A3 D4','G2 D3 A3 B3'])
    for b, c in enumerate(s.chords):
        for j, key in enumerate(c):
            s.note(b, .08*j, 'strings', key, 4.65, .22, (-1)**j*.36)
        for pos, j in [(0,0), (1,1), (1.5,2), (2.5,3), (3,1)]:
            s.note(b, pos, 'felt', c[j], 2.8, .39 if j==0 else .24, -.23)
    s.tune('box', .34, .24, 'E5 - G5 A5 | G5 - - E5 | C5 - D5 E5 | B4 - - . | A4 - C5 E5 | G5 - - C5 | D5 - F5 E5 | D5 - - .')
    s.tune('flute', .45, .16, 'C5 - E5 G5 | B4 - - A4 | G4 A4 C5 - | E5 - - . | F5 - E5 C5 | B4 - G4 - | A4 C5 D5 - | B4 - - .', 8)
    s.tune('box', .21, -.21, '. . A5 E5 | . . G5 D5 | . . C5 A4 | . G5 E5 . | . . A5 - | . . E5 - | . . F5 A5 | G5 - D5 -', 8)
    s.finish()


def cottage():
    # A piano lullaby in 3/4. The upper voice steps aside for the left hand in the bridge.
    s = Score('Cottage', 76, 3, [
        'F2 C3 A3 C4','E2 C3 G3 C4','D2 A2 F3 C4','C3 A3 D4 F4',
        'Bb2 F3 A3 D4','A2 F3 C4 E4','G2 D3 Bb3 F4','C3 G3 Bb3 E4',
        'D3 A3 C4 F4','A2 E3 C4 E4','Bb2 F3 A3 D4','F2 C3 A3 C4',
        'G2 D3 Bb3 D4','A2 E3 G3 C4','Bb2 F3 D4 F4','C3 G3 Bb3 E4',
        'F2 C3 A3 C4','E2 C3 G3 C4','D2 A2 C4 F4','A2 E3 C4 E4',
        'Bb2 F3 A3 D4','A2 F3 C4 F4','C3 G3 Bb3 E4','F2 C3 A3 C4'])
    for b, c in enumerate(s.chords):
        pattern = (0,1,2,3,2,1) if 8<=b<16 else (0,1,2,3) if b%2==0 else (0,1,3)
        for i, j in enumerate(pattern):
            s.note(b, .5*i, 'felt', c[j], 3-i*.25, .37 if not i else .205, -.28+.095*j)
        if b in (3,7,11,15,19,23):
            s.note(b, 2.06, 'felt', c[2]+12, 1.58, .16, .36)
    s.tune('felt', .55, .17, 'A4 - - G4 F4 - | G4 - C5 | F4 - - A4 C5 D5 | C5 - . | Bb4 - A4 | G4 - F4 | D4 - F4 G4 A4 - | G4 - .')
    s.tune('felt', .42, .26, '. F4 A4 | C5 - - | . D5 C5 | A4 - . | Bb4 - - | C5 - - | D5 - C5 Bb4 A4 - | G4 - .', 8)
    s.tune('felt', .55, .2, 'A4 - - G4 F4 - | E4 G4 C5 | A4 - - C5 D5 F5 | E5 - . | D5 - C5 Bb4 A4 - | C5 - A4 | G4 - F4 E4 G4 - | F4 - .', 16)
    s.tune('box', .105, -.35, '. . C6 | . . G5 | . . A5 | . | F5 - . | . . C6 | . Bb5 G5 | A5 - .', 16)
    s.finish()


def forest():
    s = Score('Woodland', 78, 5, [
        'D3 A3 C4 E4','C3 G3 D4 E4','G2 D3 B3 F4','D3 A3 C4 F4',
        'F2 C3 G3 A3','E2 B2 G3 D4','A2 E3 C4 G4','D3 A3 D4 E4',
        'B2 F3 A3 D4','C3 G3 D4 E4','A2 E3 G3 C4','G2 D3 A3 B3',
        'F2 C3 A3 E4','G2 D3 B3 F4','A2 E3 G3 D4','D3 A3 C4 E4'])
    for b, c in enumerate(s.chords):
        for j in [0,1,2]:
            s.note(b, j*.125, 'strings', c[j], 5.7, .27, .32-j*.28)
        for i,j in enumerate([0,1,3,2,1] if b%2 else [0,2,3]):
            s.note(b, [0,.5,1,3,3.5][i], 'harp', c[j]+(12 if j and 8<=b<12 else 0), 3, .29, -.35)
    s.tune('flute', .55, .17, '. A4 - C5 D5 | E5 - - D5 . | B4 - A4 G4 - | A4 - - . . | . C5 D5 E5 - | G5 - - E5 D5 | C5 - A4 - . | D5 - - . .')
    s.tune('flute', .46, .12, '. . . D5 - | . . E5 - . | . G4 A4 C5 - | B4 - - . . | A4 C5 - E5 - | D5 - B4 A4 G4 | A4 - - C5 - | D5 - - . .', 8)
    s.finish()


def garden():
    s = Score('Garden', 132, 6, [
        'G2 D3 B3 G4','D3 A3 D4 F#4','E3 B3 D4 G4','C3 G3 C4 E4',
        'G2 D3 B3 D4','B2 F#3 B3 D4','C3 G3 E4 G4','D3 A3 D4 F#4',
        'A2 E3 C4 E4','E3 B3 E4 G4','C3 G3 D4 E4','G2 D3 B3 G4',
        'A2 E3 G3 C4','B2 G3 B3 D4','C3 G3 C4 E4','D3 A3 C4 F#4',
        'G2 D3 B3 G4','D3 A3 D4 F#4','E3 B3 D4 G4','C3 G3 C4 E4',
        'A2 E3 C4 E4','B2 G3 B3 D4','D3 A3 C4 F#4','G2 D3 B3 D4'])
    for b, c in enumerate(s.chords):
        for i,j in enumerate(([0,2,3,1,3,2],[0,1,2,3,2,1],[0,3,2,1,2,3])[b%3]):
            s.note(b, i, 'nylon', c[j], 2.9, .41 if not j else .27, -.33+j*.1)
        if 8 <= b < 23:
            s.note(b, 0, 'bass', c[0]-12, 3.2, .32, 0)
            s.brush(b, 3, .046, -.42)
    s.tune('nylon', .58, .28, 'B4 - A4 G4 - D4 | A4 - - F#4 - . | G4 - A4 B4 D5 - | C5 - - G4 - . | B4 - D5 G5 - D5 | F#5 - D5 B4 - . | C5 - B4 A4 - G4 | A4 - - . . .')
    s.tune('flute', .445, .3, 'E5 - - C5 - B4 | G4 - - B4 - . | C5 D5 E5 G5 - E5 | D5 - - . . . | C5 - - A4 - G4 | B4 - - G4 - . | A4 B4 C5 E5 - C5 | D5 - - . . .', 8)
    s.tune('nylon', .59, .24, 'B4 - A4 G4 - D4 | F#4 - A4 D5 - . | B4 - D5 E5 - G5 | E5 - - C5 - . | A4 B4 C5 E5 - C5 | B4 - - D5 - . | A4 - G4 F#4 - A4 | G4 - - . . .', 16)
    s.finish()


def beach():
    s = Score('Shore', 94, 4, [
        'D3 F#3 A3 E4','B2 F#3 A3 D4','G2 B3 D4 F#4','A2 G3 B3 E4',
        'D3 F#3 B3 E4','F#2 A3 C#4 E4','G2 B3 D4 E4','A2 G3 C#4 E4',
        'B2 F#3 D4 A4','A2 G3 C#4 F#4','G2 B3 D4 A4','F#2 A3 C#4 E4',
        'E3 G3 B3 D4','G2 B3 D4 E4','A2 G3 B3 E4','A2 G3 C#4 E4',
        'D3 F#3 A3 E4','B2 F#3 A3 D4','G2 B3 D4 F#4','A2 G3 C#4 E4',
        'F#2 A3 C#4 E4','G2 B3 D4 E4','A2 G3 C#4 E4','D3 F#3 B3 E4'])
    for b, c in enumerate(s.chords):
        for pos in (0,1.5,2.75):
            s.note(b, pos, 'bass', c[0]-12+(7 if pos==1.5 else 0), 1.16, .45, 0)
        for pos in ([.5, 2, 3.5] if b%2==0 else [.5, 1.75, 3]):
            for j in [1,2,3]:
                s.note(b, pos+j*.022, 'nylon', c[j], .48, .215, -.39)
        if b not in (7,15,23):
            for i in range(8):
                s.brush(b, i/2, .049 if i%2 else .023, .5)
    s.tune('marimba', .76, .19, '. A4 D5 - . F#5 E5 D5 | B4 - . F#4 . A4 B4 . | D5 . B4 . A4 - G4 . | . E4 . A4 B4 - . . | F#4 A4 . D5 . A4 F#4 . | C#5 - A4 . E5 . C#5 . | B4 . D5 E5 - B4 A4 . | . G4 . E4 . . . .')
    s.tune('nylon', .51, .28, 'F#5 - . D5 B4 - . . | E5 - C#5 A4 | D5 - - B4 . A4 G4 . | A4 - . . | G4 . B4 D5 . E5 B4 . | A4 - G4 B4 | E5 - D5 B4 | C#5 - . .', 8)
    s.tune('marimba', .76, .18, '. A4 D5 - . F#5 E5 D5 | B4 . A4 . F#4 - . B4 | D5 . B4 . E5 - D5 . | C#5 - A4 . E5 . G5 . | F#5 . E5 C#5 . A4 . . | B4 . D5 E5 . B4 A4 . | . A4 C#5 E5 . G4 B4 . | D5 - . . . . . .', 16)
    s.finish()


def village():
    s = Score('Market', 116, 4, [
        'Bb2 F3 Bb3 D4','G2 F3 Bb3 D4','C3 G3 Bb3 Eb4','F2 Eb3 A3 C4',
        'Bb2 F3 A3 D4','D3 F3 A3 C4','Eb3 G3 Bb3 D4','F2 Eb3 A3 C4',
        'G2 F3 Bb3 D4','D3 F3 A3 D4','Eb3 G3 Bb3 C4','Bb2 F3 A3 D4',
        'C3 G3 Bb3 Eb4','G2 F3 Bb3 D4','C3 E3 Bb3 D4','F2 Eb3 A3 C4',
        'Bb2 F3 Bb3 D4','G2 F3 Bb3 D4','C3 G3 Bb3 Eb4','F2 Eb3 A3 C4',
        'D3 F3 A3 C4','Eb3 G3 Bb3 D4','F2 Eb3 A3 C4','Bb2 F3 Bb3 D4'])
    for b, c in enumerate(s.chords):
        for i in (0,2):
            s.note(b, i, 'bass', c[0]-12+(7 if i else 0), 1.55, .5, -.06)
            for j in (1,2,3):
                s.note(b, i+1, 'pizz' if 8<=b<16 else 'accordion', c[j], .69, .165, -.38)
            s.brush(b, i+1, .056, .36)
            if b%2==0:
                s.brush(b, i+1.65, .026, .36)
        if b%4==3:
            s.note(b, 3.65, 'bass', s.chords[(b+1)%24][0]-13, .35, .29)
    s.tune('reed', .46, .16, 'D4 - F4 G4 . F4 Bb4 - | . D5 - Bb4 G4 - . . | Eb4 - G4 A4 Bb4 - G4 . | A4 - F4 - . . C4 . | D4 - F4 G4 . F4 Bb4 - | A4 . D5 - C5 - A4 . | G4 Bb4 - C5 D5 - Bb4 . | A4 - - . . . . .', swing=.29)
    s.tune('accordion', .4, .29, 'Bb4 D5 G5 - | F5 - D5 . | Eb5 - C5 Bb4 | D5 - . . | C5 - Bb4 G4 | D5 - Bb4 . | E4 G4 C5 D5 | C5 - A4 .', 8)
    s.tune('reed', .46, .16, 'D4 - F4 G4 . F4 Bb4 - | . D5 - Bb4 G4 - . . | Eb4 - G4 A4 Bb4 - C5 . | A4 - F4 - . . . F4 | D5 - . C5 A4 - F4 . | G4 Bb4 - C5 D5 - Bb4 . | C5 - A4 F4 . C5 A4 . | Bb4 - - . . . . .', 16, .29)
    s.finish()


def bank():
    s = Score('Bank', 99, 3, [
        'A2 E3 A3 C4','E2 E3 G#3 B3','A2 E3 C4 E4','C3 G3 C4 E4',
        'D3 F3 A3 D4','A2 E3 C4 E4','B2 F3 A3 D4','E2 E3 G#3 D4',
        'C3 G3 B3 E4','G2 D3 G3 B3','D3 F3 A3 D4','A2 E3 A3 C4',
        'F2 C3 A3 C4','C3 G3 B3 E4','B2 F3 A3 D4','E2 E3 G#3 B3',
        'A2 E3 A3 C4','E2 E3 G#3 B3','A2 E3 C4 E4','C3 G3 C4 E4',
        'D3 F3 A3 D4','F2 C3 A3 C4','E2 E3 G#3 D4','A2 E3 A3 C4'])
    for b, c in enumerate(s.chords):
        s.note(b, 0, 'pizz', c[0], 1.28, .56, -.12)
        for j in [1,2,3]:
            s.note(b, 1, 'pizz', c[j], .83, .25, -.31)
            s.note(b, 2, 'pizz', c[j], .62, .18, -.28)
        if 8<=b<16:
            s.note(b, 0, 'strings', c[2], 3.16, .29, .42)
    s.tune('spinet', .37, .24, 'E5 - C5 B4 A4 . | G#4 B4 E5 . B4 . | C5 E5 A5 - E5 . | G5 - E5 - . . | F5 - D5 E5 F5 . | E5 C5 - B4 A4 . | B4 D5 F5 - D5 . | B4 - G#4 - . .')
    s.tune('pizz', .57, .18, 'G4 C5 E5 | D5 B4 G4 | A4 D5 F5 | E5 C5 A4 | F4 A4 C5 | E5 G5 E5 | D5 F5 D5 | B4 G#4 E4', 8)
    s.tune('spinet', .38, .22, 'E5 - C5 B4 A4 . | G#4 B4 E5 . B4 . | C5 E5 A5 - E5 . | G5 - E5 - . . | F5 - D5 E5 F5 . | A5 - F5 C5 A4 . | B4 E5 D5 - G#4 . | A4 - - . . .', 16)
    s.finish()


def wildlife():
    # Pitch contours use Hz. Each take changes pacing and timbre as well as pitch.
    for take in range(3):
        output = np.zeros(RATE*3)
        drift = [1, .91, 1.095][take]

        def call(start, length, contour, spectrum, gain=1, rough=0, vibrato=0, breath=0):
            t = np.arange(round(length*RATE))/RATE
            u = t/length
            freq = np.interp(u, np.linspace(0, 1, len(contour)), contour)*drift
            freq *= 1 + vibrato*np.sin(TAU*11*t) + rough*noise(len(t), 37)
            phase = TAU*np.cumsum(freq)/RATE
            tone = sum(g*np.sin((i+1)*phase) for i,g in enumerate(spectrum))
            if breath:
                tone += breath*noise(len(t), 6)
            env = ramp(u*7)*ramp((1-u)*4)*(.64+.36*np.sin(np.pi*u))
            i = round(start*RATE)
            output[i:i+len(t)] += gain*tone*env

        def rustle(start, duration, gain, width):
            t = np.arange(round(duration*RATE))/RATE
            i = round(start*RATE)
            output[i:i+len(t)] += gain*noise(len(t), width)*np.sin(np.pi*t/duration)**2

        def write(name, peak):
            end = np.flatnonzero(abs(output) > .0001)[-1]+120
            save('HotoCalls', f'{name}_{take}', output[:end]*peak/max(abs(output)))
            output.fill(0)

        call(0, [.71,.85,.58][take], [395,480,590,625,595,524,382,325,304],
             [.65, .67, .48, .16, .12, .1, .06], rough=.008, vibrato=.009, breath=.046)
        if take==1:
            call(.95, .21, [380,465,308], [.7,.45,.32], .55, .012)
        write('Cat', .42)
        for i in range([3,2,4][take]):
            length = .225 if i==0 else .107
            call([0,.287,.438,.65][i], length, [291,336,368,385,484,619,410,259] if i==0 else [404,532,693,320,235,190],
                 [.85,.63,.29,.24,.15,.08], 1 if i==0 else .78, .032, .042, .093)
        write('Chicken', .42)
        call(0, .29, [310,412,506,464,365], [1,.35,.15], rough=.009, vibrato=.026)
        call(.24, .48, [346,286,335,295,270], [1,.19,.11], .83, .018, .028, .05)
        write('Pigeon', .31)
        for i in range(5):
            t = i*.128/drift
            rustle(t, .084, .59-.078*i, 34)
            rustle(t+.031, .079, .29-.042*i, 5)
            call(t, .069, [212,136,70], [1,.18], .45)
        write('Wings', .48)
        call(0, .45, [393,486,445,419,401], [1,.13,.043], rough=.002, vibrato=.012, breath=.025)
        if take!=1:
            call(.59, .165, [411,435,395], [1,.15,.07], .78)
        call(.93, .72, [386,419,381,352,327], [1,.16,.045], .85, .004, .009, .028)
        write('Owl', .36)
        for i in range([2,1,3][take]):
            call(i*.41,.36,[765,1033,1180,970,803,744],[.82,.51,.31,.11,.09],
                 1-.18*i,.013,.026,.13)
        write('Gull', .33)
        for i in range(3+take):
            call(i*.112, .092, [1510,2320,1870,1060], [1,.41,.18], 1-i*.12,.029,.016,.16)
        write('Squirrel', .26)
        rustle(0,.27,.49,7)
        rustle(.04,.32,.34,28)
        for i in range(4):
            t = i*.199/drift
            call(t,.088,[199,102,65],[1,.37],1.24-i*.13)
            rustle(t,.054,.62,9)
            rustle(t+.059,.12,.29,27)
        write('Deer', .53)
        for i in range(3):
            t = i*.19/drift
            call(t, .085, [222,103,88], [1,.31], 1-i*.17)
            rustle(t,.084,.36,18)
            rustle(t+.045,.088,.19,4)
        write('Rabbit', .39)
        for i in range(9):
            t = i*.047 + rng.uniform(0,.018)
            rustle(t,.03,.3,4)
            call(t,.019,[1160,815,651], [1,.5,.25],rng.uniform(.36,.68),.12)
        write('Crab', .26)
        call(0,.49,[154,174,203,180,166],[.26,.64,.43,.28,.16,.08],rough=.016,vibrato=.043,breath=.18)
        write('Firefly', .115)
        # A short upward whistle and a separate water impact at the two spray cels.
        call(0,.38,[950,1150,1830,2130,1470,1690],[1,.14],.35,.002,.017)
        rustle(0,.28,.32,17)
        write('Dolphin', .39)
        rustle(0,.36,.86,54)
        rustle(.038,.56,.47,9)
        rustle(.18,.63,.21,5)
        for i in range(63):
            t = rng.uniform(.06,.78)
            f = rng.uniform(340,1890)
            call(t,.049,[f,f*1.48],[1,.15],rng.uniform(.1,.44)*(1-t))
        write('Splash', .64)


if __name__ == '__main__':
    if 'calls' not in sys.argv:
        for track in (diary, cottage, garden, forest, beach, village, bank):
            track()
    rng = np.random.default_rng(4612)
    wildlife()

