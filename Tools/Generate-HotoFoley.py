"""Render original HOTO action and terrain sounds. Run with Python 3 and NumPy."""
from pathlib import Path
import sys
import wave
from uuid import NAMESPACE_URL, uuid5

try:
    import numpy as np
except ImportError:
    sys.path.insert(0, str(Path(__file__).parent / ".sprite-deps"))
    import numpy as np

RATE = 44100
ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / "Assets/Hoto/Resources/HotoFoley"


class Take:
    def __init__(self, duration, seed):
        self.audio = np.zeros(round(RATE * duration))
        self.rng = np.random.default_rng(seed)
        self.u = self.rng.uniform

    def layer(self, start, signal):
        i = round(start * RATE)
        n = min(len(signal), len(self.audio) - i)
        if n > 0:
            self.audio[i:i+n] += signal[:n]

    def noise(self, start, duration, low, high, gain, attack=.08, decay=2):
        # Soft band edges keep the grains free of narrow whistles.
        n = round(duration * RATE)
        f = np.fft.rfftfreq(n, 1 / RATE)
        weight = (1 - np.exp(-(f / low)**2)) * np.exp(-(f / high)**2)
        noise = np.fft.irfft(np.fft.rfft(self.rng.standard_normal(n)) * weight, n)
        noise *= gain / max(1e-6, noise.std())
        t = np.arange(n) / n
        fade_in = np.sin(np.minimum(t / attack, 1) * np.pi / 2)**2
        self.layer(start, noise * fade_in * np.minimum((1 - t) / (1 - attack), 1)**decay)

    def mode(self, start, hz, gain, decay, bend=0, attack=.001):
        # Damped modes. The brief frequency shift models the initial deformation on impact.
        t = np.arange(round(RATE * decay * 7)) / RATE
        phase = hz * t + bend * decay * .42 * (1 - np.exp(-t / (.42 * decay)))
        self.layer(start, gain * np.sin(2 * np.pi * phase) * np.exp(-t / decay) * (1 - np.exp(-t / attack)))

    def resonances(self, start, modes, gain=1, pitch=1):
        for hz, amplitude, decay in modes:
            self.mode(start + self.u(0, .0014), hz * pitch * self.u(.988, 1.012),
                      gain * amplitude, decay * self.u(.85, 1.1), hz * .05)

    def grains(self, start, length, count, band, gain, width=.009):
        for _ in range(count):
            delay = self.u(0, 1)
            self.noise(start + length * delay, width * self.u(.33, 1.8),
                       band * self.u(.24, .7), band * self.u(.78, 1.6),
                       gain * self.u(.32, 1) * (1 - .68 * delay), .11, 2.8)

    def room(self, size, level):
        # Diffuse early reflections, a longer decay for the bank's tall lobby.
        dry = self.audio.copy()
        for i in range(26):
            delay = (.008 + i * .004 + self.u(0, .0025)) * size
            self.layer(delay, dry * self.u(-1, 1) * level * np.exp(-delay / (.044 * size)))

    def render(self, peak):
        a = self.audio
        a -= np.mean(a)
        a = np.tanh(a * 1.48 / np.max(np.abs(a)))
        fade = np.sin(np.linspace(0, np.pi / 2, 221))**2
        a[:221] *= fade
        a[-221:] *= fade[::-1]
        return peak * a / np.max(np.abs(a))


def chop(index):
    a = Take(.386, 1210 + index)
    # Edge bite, split fibres, low trunk knock and falling pieces of bark.
    pitch = (1.04, .95, .89)[index]
    a.noise(0, .024, 950, 9500, .34, .19)
    a.noise(.002, .083, 220, 2600, .24, .065, 3.4)
    a.noise(.004, .18, 55, 360, .24, .035, 3.1)
    a.resonances(.002, [(118, .58, .046), (174, .27, .055), (312, .52, .045),
                        (508, .29, .029), (932, .16, .018), (2160, .065, .032)], pitch=pitch)
    a.grains(.014, .046, 21, 5400, .25)
    a.grains(.05, .21, 18, 3500, .072, .018)
    # Short dry splinters hit the trunk after the main crack.
    for t in (.041, .063, .111):
        a.resonances(t + a.u(-.011, .011), [(485, .154, .009), (1283, .103, .008)], pitch=a.u(.71, 1.34))
    a.mode(.009, 1590 * pitch, .071, .053)
    for t in (.079, .117, .192):
        a.mode(t + a.u(0, .025), a.u(430, 1150), .063, .011, 85)
    a.room(1.36, .105)
    return a.render((.412, .444, .49)[index])


def swing(index):
    a = Take(.135, 297 + index)
    a.noise(0, .129, 100, 970, .4, .67)
    a.noise(.038, .085, 800, 3300, .2, .65)
    return a.render(.119)


def cast(index):
    a = Take(.45, 396 + index)
    # Flexible rod, accelerating swish, line unspooling and trailing guide chatter.
    a.noise(0, .195, 140, 1220, .24, .42)
    a.noise(.042, .187, 1100, 6100, .14, .33)
    a.mode(.068, 154, .145, .041, 225)
    a.mode(.016, 324, .095, .066, 620, .04)
    a.noise(.084, .027, 540, 7700, .135, .14)
    a.resonances(.087, [(720, .12, .018), (1760, .082, .031), (2920, .043, .022)])
    a.noise(.092, .329, 1950, 4400, .087, .18)
    t = .1
    for i in range(17):
        a.noise(t, .009, 850, 5900, .134 * (1 - i / 20))
        t += .008 + i * .00118
    return a.render(.24)


def water(index, catch):
    a = Take(.62 if catch else .41, 511 + index + 10 * catch)
    # Displaced water and expanding cavities, then a fan of much smaller air bubbles.
    a.noise(.001, .245, 95, 660, .126, .21)
    a.noise(.012, .265, 630, 4700, .105, .22)
    a.mode(.007, 307 if catch else 539, .74, .032, -192 if catch else -302, .004)
    a.mode(.014, 165, .25, .037, -58)
    for _ in range(170 if catch else 81):
        t = .02 + a.u(0, 1)**1.26 * (.47 if catch else .29)
        hz = np.exp(a.u(np.log(370), np.log(3600)))
        amp = a.u(.026, .139) * np.exp(-t * 3.8)
        a.mode(t, hz, amp, a.u(.006, .018), -hz * a.u(.14, .42), .0016)
        a.noise(t, .024, 1700, 8600, amp * .24, .19)
    if catch:
        a.noise(.083, .39, 330, 1900, .105, .23)
        a.noise(.065, .331, 2200, 9700, .078, .27)
    # Distinct delayed water drops, higher as they get smaller.
    for t, hz, gain in [(.094, 615, .24), (.182, 868, .172), (.264, 1240, .116), (.332, 1750, .052)]:
        if catch:
            t *= 1.47
        hz *= a.u(.81, 1.17)
        a.mode(t, hz, gain, .022, -hz * .49, .0032)
    return a.render(.31 if catch else .247)


def cook(index):
    a = Take(1.29, 640 + index)
    # Iron on the grate and a flame catching under the pan.
    a.resonances(.012, [(186, .36, .041), (423, .25, .068), (792, .12, .082),
                         (1171, .076, .118), (1890, .055, .088)])
    a.noise(.006, .085, 460, 5100, .116)
    a.noise(0, .51, 56, 410, .089, .31)
    for i in range(9):
        t = .032 + .106 * i
        a.noise(t, .32, 65, a.u(250, 580), .045, .32)
    # Short wood snaps with delayed ember trails.
    for t in (.083, .174, .215, .296, .323, .475, .577, .668, .737, .93, 1.062, 1.139):
        t += a.u(-.017, .017)
        a.noise(t, .038, 350, 5500, a.u(.064, .145))
        a.mode(t, a.u(240, 550), .097, .013, 144)
        a.grains(t + .012, .089, 8, 5800, .08)
    # Food goes in, sizzles and bubbles, then a spoon scrapes the rim.
    a.noise(.338, .842, 1800, 9100, .028, .14, .69)
    a.noise(.28, .669, 440, 4100, .034, .12, 1.5)
    a.grains(.33, .816, 295, 7400, .044, .0055)
    for _ in range(34):
        t = a.u(.38, 1.13)
        hz = a.u(390, 1320)
        a.mode(t, hz, a.u(.016, .043), .009, -hz * .37)
    a.noise(.816, .203, 1340, 4100, .044, .47)
    for t in (.339, .659, 1.034):
        a.mode(t, 548, .057, .071)
        a.mode(t, 1682, .052, .052)
    for t in (.89, 1.034):
        a.resonances(t, [(826, .116, .051), (1536, .08, .038), (2206, .043, .046)])
    a.room(.72, .11)
    return a.render(.31)

SURFACES = ("Dirt", "Grass", "Leaves", "Sand", "Pier", "Home", "Bank", "Rug")


def step(surface, index):
    a = Take(.32, 920 + SURFACES.index(surface) * 10 + index)
    # The heel and toe roll are distinct contacts. Each take has its own texture and weight.
    toe = a.u(.058, .105)
    pitch = a.u(.91, 1.1)
    soft = surface in ("Sand", "Rug", "Grass", "Leaves")
    for t, gain in [(.002, 1), (toe, a.u(.38, .61))]:
        a.noise(t, .139, 60, 320 if soft else 535, .211 * gain, .17 if soft else .079, 3.5)
        a.mode(t, 91 * pitch, .35 * gain, .023, 58, .005)
    if surface in ("Home", "Bank", "Pier"):
        modes = {
            "Home": [(151, .32, .034), (289, .205, .027), (627, .117, .016)],
            "Bank": [(182, .19, .03), (335, .225, .031), (810, .15, .021), (1474, .061, .013)],
            "Pier": [(102, .31, .051), (204, .265, .052), (385, .16, .037), (572, .086, .028)]
        }
        for t, gain in [(.003, 1), (toe, .54)]:
            a.resonances(t, modes[surface], gain, pitch)
            a.noise(t, .051, 610, 4150 if surface == "Bank" else 2370, .146 * gain)
        a.noise(toe + .009, .116, 720, 2050, .035, .29)
        if surface == "Pier":
            a.mode(.063, 394, .065, .042, -66, .019)
        if surface == "Bank":
            a.room(1.56, .39)
        elif surface == "Home":
            a.room(.66, .15)
    elif surface == "Rug":
        a.noise(.004, .182, 140, 1280, .109, .26)
        a.noise(.065, .136, 680, 3400, .026, .26)
    elif surface == "Sand":
        a.noise(.002, .229, 330, 2400, .146, .31)
        a.noise(toe, .197, 1500, 5900, .059, .46)
        a.grains(.012, .189, 112, 4900, .06, .008)
        a.noise(.112, .172, 640, 3930, .057, .37)
    elif surface == "Dirt":
        a.noise(.006, .119, 360, 1860, .154, .12)
        a.grains(.005, .136, 42, 3600, .155, .014)
        a.grains(toe, .117, 15, 5300, .097)
    else:
        a.noise(.002, .18, 210, 1580, .095, .23)
        a.noise(.022, .147, 1740, 4820, .062, .32)
        a.grains(.016, .144, 24, 5100, .085, .016)
        a.noise(toe + .013, .131, 820, 6100, .047, .31)
        if surface == "Leaves":
            a.grains(.009, .19, 49, 3800, .182, .029)
            a.noise(toe, .048, 480, 5820, .148)
            a.grains(toe + .022, .139, 31, 5200, .118, .019)
            if index % 2 == 1:
                a.mode(.055, 872, .119, .008, 162)
    level = {"Rug": .055, "Grass": .091, "Sand": .111, "Bank": .148, "Pier": .156}.get(surface, .127)
    return a.render(level * a.u(.92, 1.04))


def metadata(path, folder=False):
    meta = Path(str(path) + ".meta")
    if meta.exists():
        return
    guid = uuid5(NAMESPACE_URL, "hoto/foley/" + path.name).hex
    header = f"fileFormatVersion: 2\nguid: {guid}\n"
    if folder:
        body = "folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n"
    else:
        body = """AudioImporter:
  externalObjects: {}
  serializedVersion: 8
  defaultSettings:
    serializedVersion: 2
    loadType: 0
    sampleRateSetting: 0
    sampleRateOverride: 44100
    compressionFormat: 0
    quality: 1
    conversionMode: 0
  platformSettingOverrides: {}
  forceToMono: 0
  normalize: 0
  preloadAudioData: 1
  loadInBackground: 0
  ambisonic: 0
  3D: 0
"""
    meta.write_text(header + body, encoding="utf8")


def write(path, audio):
    assert np.isfinite(audio).all() and 0 < np.max(np.abs(audio)) < 1
    with wave.open(str(path), "wb") as f:
        f.setparams((1, 2, RATE, 0, "NONE", "NONE"))
        f.writeframes(np.round(audio * 32767).astype("<i2").tobytes())


if __name__ == "__main__":
    OUT.mkdir(exist_ok=True)
    metadata(OUT, True)
    actions = {"Chop": chop, "Swing": swing, "Cast": cast, "Bobber": lambda i: water(i, False),
               "Splash": lambda i: water(i, True), "Cook": cook}
    for name, render in actions.items():
        for i in range(3):
            path = OUT / f"{name}_{i}.wav"
            write(path, render(i))
            metadata(path)
    for surface in SURFACES:
        for i in range(4):
            path = OUT / f"Step{surface}_{i}.wav"
            write(path, step(surface, i))
            metadata(path)
