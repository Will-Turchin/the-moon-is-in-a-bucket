"""Render The Sickbed. Run python Art/trailer_audio.py [--cues path/to/cues.txt].

Times on the dub chart are film frames, including fractional frames. A beat is
25 frames, or 20,000 samples. Only the source game Oggs, numpy and the ffmpeg
binary from imageio_ffmpeg are needed. No generated intermediate files.
"""
import argparse
from contextlib import contextmanager
from functools import cache
from pathlib import Path
import re
import subprocess

import imageio_ffmpeg
import numpy as np

GROVE = Path(__file__).resolve().parents[1] / 'MoonBucket/Assets/Resources/Grove'
FF = imageio_ffmpeg.get_ffmpeg_exe()
SR, FRAME, FRAMES = 48000, 800, 4800
PCM = ['-f', 'f32le', '-ar', str(SR), '-ac', '2']
TAU = np.pi * 2
rng = np.random.default_rng(1951)
mix = np.zeros((FRAME * FRAMES, 2), 'f')
room = np.zeros_like(mix)
actions = np.zeros_like(mix)


@contextmanager
def aside():
    # Later layers draw their own chances, so the rest of the score never shifts.
    global rng
    kept, rng = rng, np.random.default_rng(3525)
    yield
    rng = kept


def sample(frame):
    return round(frame * FRAME)


def clock(length):
    return np.arange(sample(length)) / SR


def hz(note):
    return 440 * 2 ** ((note - 69) / 12)


def rms(x):
    return np.sqrt(np.mean(x*x))


@cache
def source(name):
    path = GROVE / (name + '.ogg')
    channels = 2 if name.startswith('score_') or name == 'trailer' else 1
    raw = subprocess.check_output([FF, '-v', 'error', '-i', path, '-ar', str(SR),
                                   '-ac', str(channels), '-f', 'f32le', '-'])
    return np.frombuffer(raw, '<f4').reshape(-1, channels)


def fade(x, attack, release):
    for a, n in ((x, sample(attack)), (x[::-1], sample(release))):
        n = min(len(a), n)
        if n:
            a[:n] *= np.sin(np.linspace(0, np.pi/2, n))[:, None] ** 2


def put(at, x, gain, pan=0, wet=0, attack=.08, release=.6, bus=mix):
    i = sample(at)
    x = x[:len(bus)-i].reshape(len(x[:len(bus)-i]), -1)
    y = x * (gain * np.sqrt([1-pan, 1+pan])).astype('f')
    fade(y, attack, release)
    bus[i:i+len(y)] += y
    if wet:
        room[i:i+len(y)] += wet * y


def fx(at, name, gain, speed=1, pan=0, wet=.13, length=None, bus=mix):
    a = source(name)[:, 0]
    n = len(a) if length is None else min(len(a), sample(length)*speed)
    x = np.interp(np.arange(0, n, speed), np.arange(len(a)), a)
    put(at, x, gain, pan, wet, .025, 1 if length is None else min(4, length/4), bus)


def colour(t, low, high):
    # Soft-edged noise band. Frequencies in Hz.
    f = np.fft.rfftfreq(len(t), 1/SR)
    band = np.minimum(1, (f/low)**2) / (1+(f/high)**4)
    x = np.fft.irfft(np.fft.rfft(rng.standard_normal(len(t))) * band, n=len(t))
    return x / rms(x)


def shelf(x, corner, floor):
    # Leave everything under the corner alone and turn the rest down to floor.
    f = np.fft.rfftfreq(len(x), 1/SR)
    g = floor+(1-floor)/(1+(f/corner)**4)
    return np.fft.irfft(np.fft.rfft(x, axis=0)*g[:, None], n=len(x), axis=0).astype('f')


def rush(start, end, gain, low=180, high=2200, startpan=0, endpan=0, peak=.8):
    t = clock(end-start)
    u = t/t[-1]
    env = np.interp(u, [0, peak, 1], [0, 1, 0]) ** 1.65
    pan = startpan + u*(endpan-startpan)
    for side in (-1, 1):
        sound = .7*colour(t, low, high*.58) + u*colour(t, low*3, high)
        put(start, env*sound*np.sqrt(1+side*pan), gain*.707, side, .12)


def bell(at, note, level, pan=0, life=115, wet=.42):
    # The box's real attack, a longer ringing tine, then a second, slightly
    # stretched tine responding across the soundboard.
    fx(at, 'chime', level*.68, hz(note)/hz(84), pan, wet, life)
    t = clock(life)
    phase = TAU * hz(note) * t
    for detune, pos, gain in ((1, pan, .56), (1.0021, -pan, .29)):
        a = sum(g*np.sin(phase*k*detune)*np.exp(-d*t/t[-1])
                for k, g, d in ((1, 1, 4), (2, .21, 7), (3.008, .09, 10), (5.38, .06, 28)))
        put(at, a, level*gain, pos, wet, .14, life*.17)


def voice(at, note, length, level, pan=0, attack=6, wet=.28, solo=False):
    # Three bows with independent pitch drift and bow pressure. A single
    # breathier stopped flute for Hazel. Ease up to pitch from below.
    t = clock(length)
    f = hz(note)
    for seat in ([0] if solo else [-1, 0, 1]):
        phase = rng.uniform(0, TAU)
        vib = np.sin(TAU*rng.uniform(4.6, 5.5)*t+phase)
        freq = f*(1 + seat*.0026 + .003*vib*(1-np.exp(-6*t)) -
                  .013*np.exp(-27*t) + .001*np.sin(phase+9*t))
        cycles = TAU/SR*np.cumsum(freq)
        x = np.zeros_like(t)
        for k in range(1, min(16, int(15000/f))+1):
            g = (1 if k == 1 else .23/k) if solo else k**(-1.18)*(.7+.3*np.cos(k*f/210))
            x += g*np.sin(k*cycles+phase*k)*np.exp(-k*t*.045)
        x += (.040 if solo else .023)*colour(t, 950, 2800)
        x *= .91+.09*np.sin(t*8+phase)
        put(at, x/rms(x), level if solo else level*.54, pan+.32*seat, wet,
            min(attack, length*.42), min(length*.33, 12))


def bass(at, note, length, level):
    t = clock(length)
    p = TAU*hz(note)*t
    x = np.sin(p) + .31*np.sin(2*p) + .13*np.sin(3*p)
    put(at, x*np.exp(-1.1*t/t[-1]), level, 0, .035, .85, length*.37)


def wood(at, volume, pitch=1, pan=0, wet=.06):
    # Rigid rim, hollow centre, and a moving panel behind the door.
    t = clock(22/pitch)
    x = sum(g*np.sin(TAU*f*pitch*t)*np.exp(-d*pitch*t)
            for f, g, d in ((109,.76,15), (186,.62,25), (361,.44,39),
                            (532,.31,49), (901,.26,95), (1627,.24,145)))
    x += .42*colour(t, 630, 5800)*np.exp(-t*220*pitch)
    put(at, np.tanh(x*1.3), volume, pan, wet, .032)
    fx(at, 'thud', volume*.86, pitch*.74, pan, wet, 18/pitch)
    fx(at+.38, 'board2', volume*.62, pitch*.82, pan, wet, 13/pitch)


def foot(at, level, note=38, duration=32):
    # Skin, shell and the flick of a stick. Pitch settles into the bass.
    t = clock(duration)
    p = TAU*(hz(note)*t + 2.05*(1-np.exp(-54*t)))
    x = np.sin(p)*np.exp(-5*t/t[-1]) + .31*np.sin(1.57*p)*np.exp(-21*t)
    x += .24*colour(t, 150, 1450)*np.exp(-88*t)
    put(at, x, level, 0, .09, .035)
    fx(at, 'tread', level*.72, rng.uniform(.74, .93), 0, .10, duration)


def water(at, gain, length, pan=0):
    # Tiny rising resonances of individual bubbles, largest first.
    for _ in range(23):
        offset = rng.random()**1.6
        f = rng.uniform(370, 1240)*(1+offset)
        t = clock(rng.uniform(2.5, 6))
        drop = np.sin(TAU*f*t*(1+2.9*t))*np.exp(-t*72)
        put(at+offset*length, drop, gain*rng.uniform(.1, .55)*(1-.75*offset),
            pan+rng.uniform(-.43,.43), .22, .05)
    rush(at, at+length, gain*.23, 380, 4800, pan, pan, .064)


def stretch(y, beats):
    """Stereo WSOLA for Moonrise, 84 -> 72. Re-anchor at each half-time beat."""
    n = beats*40000
    out = np.zeros((n, 2), 'f')
    width, step = 2100, 2500
    w = np.sin(np.linspace(0, np.pi/2, width))[:, None]**2
    out[:step+width] = y[:step+width]
    for i in range(step, n, step):
        target = round(i*6/7)
        if i % 40000:
            # Best match of the *same* grain in both channels, with a gentle
            # preference for the ideal position. Never interpolate the pitch.
            left = target-540
            a = y[left:target+540+width].mean(axis=1)
            b = out[i:i+width].mean(axis=1)
            power = np.cumsum(np.r_[0., a*a])
            corr = np.correlate(a, b) / np.sqrt((power[width:]-power[:-width])*(b@b)+1e-14)
            target = left + np.argmax(corr-.08*np.linspace(-1, 1, len(corr))**2)
        end = min(step+width, n-i)
        out[i:i+width] *= 1-w
        out[i:i+width] += y[target:target+width]*w
        out[i+width:i+end] = y[target+width:target+end]
    return out


def edit(at, name, start, frames, level, lead=5, tail=4, hold=0):
    # The lead is a pre-lap, so source time 'start' always falls on 'at'.
    # Stump's late section plays syncopated groups of three eighths. Keep
    # those intact instead of trying to snap every stick to a quarter note.
    y = source('score_'+name)
    i = round(start*SR)
    if name == 'rise':
        n = frames//50
        end = i+round(n*40000*6/7)
        x = np.vstack((y[i-sample(lead):i], stretch(y[i:end+2048], n), y[end:end+sample(tail)]))
    else:
        x = y[i-sample(lead):i+sample(frames+tail)]
    gain = level/rms(x)
    if hold:
        # Only the bottom of the band plays until the hold is over.
        u = np.clip((np.arange(len(x))-sample(lead+hold-3))/sample(3), 0, 1)[:, None]
        x = x*u + shelf(x, 210, .035)*(1-u)
    put(at-lead, x, gain, 0, .10, lead, tail if tail else 1.6)


def lake():
    put(0, source('score_groveair')[:sample(570)], .19, 0, 0, 48, 102)
    rush(0, 505, .004, 85, 850, -.4, .34, .48)
    for at, pan in [(34,-.36), (179,.45), (389,-.15)]:
        water(at, .016, 41, pan)
    voice(10, 38, 516, .009, attack=98)
    voice(150, 57, 381, .005, -.28, 73)
    # Cottage.cs, first eight bars, in D. A dotted half and a pickup
    # become a held beat and a short answer, leaving a breath at the cut.
    for i, pair in enumerate([(7,12), (16,14), (12,9), (7,None),
                              (9,12), (11,7), (9,None), (7,None)]):
        for gap, degree in zip((0, 62.5), pair):
            if degree is None:
                continue
            at = 25 + 100*i + gap
            level = (.064+.006*i)*(.8 if gap else 1)
            bell(at, 62+degree, level, -.24+degree*.027, 144, .58-.046*i)
    for i, note in enumerate([50,57,55,57]):
        bell(425+i*100, note, .035, -.23, 135)
        voice(412+i*100, note, 132, .011, .12, 26)
    # Clockwork, cat and hearth sit 5 dB under the tune, with their edge taken off.
    works = np.zeros_like(mix)
    for i in range(4):
        fx(478+i*79, 'crackle', .16 if i == 0 else .09, rng.uniform(.88,1.14), -.45, .07, bus=works)
    fx(557, 'purr', .146, 1, .23, .07, bus=works)
    fx(686, 'purr', .073, 1.08, .31, .07, length=108, bus=works)
    span = slice(sample(470), sample(830))
    mix[span] += shelf(works[span], 1500, .45)
    rush(738, 806, .013, 220, 3100)


def heist():
    # Open fifths acquire a minor third. D pedal -> C -> G/B -> A sus.
    for bar, (root, top) in enumerate([(38,57), (38,62), (36,65), (35,64), (33,62), (33,64)]):
        at = 800+100*bar
        size = 1+bar*.25
        voice(at-7, root+12, 117, .013*size, -.24, 19)
        voice(at, top, 107, .009*size, .28, 27)
        bass(at, root, 98, .061*size)
        for k in range(2 if bar < 2 else 4):
            f = at+k*(50 if bar < 2 else 25)
            voice(f, root+12, 23, .015*size, -.16, 1.3)
            foot(f, .063*size*(1 if k%2 == 0 else .54), 38 if bar < 2 else 33)
            if bar >= 2:
                fx(f+12.5, 'strain' if k%2 else 'pulley', .12*size, .71+.065*k, .28*(-1)**k)
    for f, p in ((1000,-.6), (1001,.6)):
        fx(f, 'spell', .37, 1+p*.19, p)
        rush(f, 1149, .019, 440, 6500, p, 0, .28)
    fx(1150, 'latch', .4, .76)
    wood(1150, .15, 1.26)
    fx(1200, 'hoist', .33, .64, -.31)
    fx(1300, 'breach', .28, .63, .3)
    for i, n in enumerate((57,62,64,69,74,76,81,86)):
        bell(1300+i*12.5, n, .044+.005*i, (-1)**i*.33, 72)
    rush(1180, 1410, .053, 155, 2700, -.4, .28, .93)
    # Plunge past the lens, splash, then just the waterline.
    t = clock(75)
    put(1400, np.sin(TAU*1050*(1-np.exp(-2.9*t))/2.9), .052, 0, .15, 16, 15)
    rush(1390, 1476, .071, 70, 3000, .8, -.43, .86)
    foot(1475, .39, 33, 23)
    with aside():
        # The moon's own weight going in: a body of water shoved aside, a hair late.
        t = clock(26)
        p = TAU*(37*t + 58*(1-np.exp(-9*t))/9)
        put(1475.5, np.tanh(1.5*(np.sin(p)+.36*np.sin(2.02*p)))*np.exp(-6.5*t), .40, 0, .05, .9, 7)
        put(1475.8, colour(t, 48, 260)*np.exp(-9*t), .17, 0, .12, 1.4, 7)
    fx(1475, 'bubble', .77, .76, 0, .07, 26)
    water(1475, .32, 23)
    water(1517, .017, 49)
    for at in [1530, 1578]:
        foot(at, .032, 31, 19)
        bass(at+8, 33, 12, .017)
    for f, pitch in [(1625,1), (1650,.89)]:
        wood(f, .51, pitch, -.07 if pitch == 1 else .08, .026)
        foot(f, .26, 38, 20)
    for i in range(11):
        fx(1700+i*6.25, 'page', .04+.008*i, rng.uniform(.51,1.11), rng.uniform(-.8,.8))
    rush(1695, 1794, .04, 480, 4400, -.6, .6, .78)
    rush(1750, 1796, .047, 120, 870, .3, 0, .85)
    fx(1769, 'strain', .2, .82)


def march():
    # The army steps before it sings. One stomp from everybody, and a beat of
    # nothing but the low end before the bouncing parts are let in.
    edit(1800, 'stump', 26.661, 300, .133, .16, 7, hold=25)
    with aside():
        for i, late in enumerate([0, .22, .5, .85, 1.3]):
            foot(1800+late, .17, [26,33,38,31,36][i], 40)
            fx(1800+late, 'thud', .20, .52+.05*i, .5*(-1)**i, .16)
        t = clock(34)
        put(1800, np.tanh(1.7*np.sin(TAU*(36.7*t+1.6*(1-np.exp(-40*t)))))*np.exp(-5*t), .27, 0, .04, .1, 8)
        put(1800, colour(t, 60, 420)*np.exp(-13*t), .16, 0, .2, .1, 8)
    edit(2100, 'quartz', 26.652, 350, .104, 6, 0)
    edit(2500, 'quartz', 33.318, 100, .106, .16, 6)
    edit(2600, 'stump', 39.978, 288, .127, 5, 0)
    put(2092, source('score_mineair')[:sample(363)], .23, 0, 0, 31, 17)
    for j, root in enumerate([38,38,36,38,33,38,33,38,38,38,38]):
        f = 1800+100*j
        mine = 3 <= j <= 7
        bass(f, root, 46 if j == 6 else 92, .135 if mine else .165)
        foot(f, .44 if j in (0,3,4,5,7,8) else .28, root, 46)
        for gap, strength in ((37.5,.48), (50,.77), (75,.41), (87.5,.29)):
            if 2440 <= f+gap < 2500:
                continue
            if mine and gap != 50:
                fx(f+gap, 'shale1', strength*.25, .75+gap*.006, .34)
            else:
                foot(f+gap, .32*strength, 38, 22)
        if not mine:
            for gap in (25,75):
                if f == 1800 and gap == 25:
                    fx(1825, 'thud', .3, .6)
                wood(f+gap, .094, rng.uniform(1.35,1.55), .35 if gap==25 else -.35)
    rush(1800, 1890, .042, 320, 5900, 0, -.42, .02)
    for f, pan in ((2000,-.45), (2025,.45)):
        fx(f, 'weave', .51, 1+pan*.26, pan)
        wood(f, .18, 1-pan*.18, pan)
    with aside():
        # Heads against wicker, half a beat behind each gate.
        for f, pan in [(2009,-.4), (2012.5,-.25), (2016,-.45), (2034,.4), (2037.5,.22), (2041,.45), (2050,.3)]:
            fx(f, 'board0', .24, .82+.3*abs(pan), pan)
            fx(f, 'thud', .2, 1.1, pan)
        # Upstairs, while the witch is in the mine.
        for i, f in enumerate([2350,2362.5,2375,2387.5]):
            wood(f, .34 if i%2 == 0 else .2, .74+.05*i, .18*(-1)**i, .12)
            fx(f, 'strain', .3, .74+.06*i, -.2*(-1)**i, length=22)
        fx(2375, 'splinter', .46, .92, .15)
        fx(2630, 'pick', .3, .7, -.1)
    fx(2050, 'scatter', .36, 1.16, -.25)
    fx(2075, 'spell', .34, .91, .26)
    # Quartz reflections descend in octaves against the lift's D/A ostinato.
    for j, note in enumerate([86,81,74]):
        f = 2100+j*100
        rush(f-27, f+66, .039, 85, 1900, .3, -.3, .30)
        fx(f, 'dock', .45, .86-.09*j)
        fx(f, 'geode', .25, 1.17-.12*j, .33*(-1)**j)
        bell(f, note, .105, -.47*(-1)**j, 104, .64)
        fx(f+50, 'pulley', .15, .96-.08*j, -.28)
    fx(2427, 'swing', .46, .77, .25)
    fx(2450, 'pick', .66, .89)
    fx(2450, 'geode', .4, .59, -.25, .32)
    for i, note in enumerate([81,86,93,98]):
        bell(2450+i*2, note, .10/(1+i*.3), (-1)**i*.55, 57, .65)
    rush(2480, 2509, .046)
    fx(2500, 'hoist', .42, 1.23)
    for i, name in enumerate(['latch', 'widen', 'bank']):
        f = 2525+25*i
        fx(f, name, .53, .93+.12*i, (i-1)*.35)
        wood(f, .15, 1.45+.17*i)
    fx(2600, 'sling', .73, .85)
    rush(2600, 2653, .045, 305, 4500, -.7, .4, .23)
    for i in range(6):
        f, pan = 2650+i*25, (-1)**i*(.26+.045*i)
        speed = [.81, 1, 1.24, .94, 1.27, 1.51][i]
        fx(f-8, 'strain', .19, 1.42, pan, length=8)
        fx(f, 'strike', .57, speed, pan)
        fx(f, 'scatter', .34, speed, pan)
        t = clock(11)
        put(f, np.sin(TAU*speed*(122*t+540*t*t))*np.exp(-30*t), .19, pan)
    rush(2793, 2890, .052, 240, 5900, .76, -.57, .89)
    t = clock(88)
    put(2800, np.sin(TAU*(1790*t-475*t*t)+.23*np.sin(110*t)), .046, -.18, .27, 28, 4)
    fx(2888, 'spell', .49, .92, -.35)
    fx(2888, 'strike', .44, .82)
    foot(2888, .29, 38, 17)


def breach():
    # Hazel plays the opening cell down an octave with F natural.
    for at, note, length in [(2900,57,47), (2941,62,40), (2975,65,52), (3024,64,29), (3050,62,53)]:
        voice(at, note, length, .038, -.09, 4, .56, True)
    rush(2910, 3101, .006, 280, 1700, -.37, .3, .6)
    for f, pitch in [(3100,1), (3125,.89)]:
        wood(f, .52, pitch, 0, .095)
        foot(f, .38, 33)
    edit(3150, 'stump', 46.64, 375, .138, 4, 0)
    for i, note in enumerate([38,38,38,38,38,38,36,36]):
        f = 3150+i*50
        bass(f, note, min(48,3525-f), .18)
        foot(f, .37, note)
        if f < 3500:
            wood(f+25, .17, .93, .19*(-1)**i)
    fx(3225, 'breach', .65, .79)
    fx(3225, 'splinter', .35, 1.1, -.24)
    for i, (at, spacing) in enumerate([(3300,25), (3400,12.5), (3450,6.25), (3500,3.125)]):
        for j in range(4 if not i else 8):
            f = at+j*spacing
            if (i == 1 and f >= 3450) or f >= 3525:
                break
            pan = .44*(-1)**j
            fx(f, 'board1', (.31 if j%2==0 else .18), .88+.07*i+.03*j, pan)
            voice(f, 62 if j%2==0 else 69, spacing*1.22, .044, pan, .76, .12)
    for i, name in enumerate(['scatter','breach','strain','splinter']):
        fx(3300+50*i, name, .35, .8+.08*i, (-1)**i*.4)
    rush(3350,3525,.072,190,4700,0,.2,.94)
    # Negative space makes the tiny contact feel large. A single glass
    # harmonic blossoms into its fifth, then the box finds the major third.
    fx(3525, 'grab', .16, .74, 0, .28)
    for i, n in enumerate([74,81,86,93]):
        bell(3525+i*1.8, n, .036/(1+i*.29), (-1)**i*.45, 173, .83)
    voice(3525, 62, 172, .013, 0, 32, .63)
    with aside():
        # The ward itself. A bronze-deep bloom opens under the contact, and its
        # glass spreads outward, higher and wider, over the cut at 3700.
        t = clock(150)
        p = TAU*(36.7*t + .9*(1-np.exp(-22*t)))
        bloom = (np.sin(p) + .62*np.sin(2*p+.4) + .30*np.sin(2.997*p) + .20*np.sin(4.01*p))*np.exp(-1.9*t)
        put(3525, np.tanh(1.3*bloom), .33, 0, .22, .7, 40)
        put(3525, colour(t, 70, 520)*np.exp(-7*t), .085, 0, .4, .5, 40)
        fx(3525, 'protect', .34, .62, 0, .5)
        for i, n in enumerate([74,81,86,90,93,98,102,105]):
            at, life = 3526+i*i*.9+i*2.2, 205-i*7
            t = clock(life)
            side = (.12+.12*i)*(-1)**i
            for detune, pos in ((1,side), (1.0017,-side*.6)):
                f = hz(n)*detune
                x = (np.sin(TAU*f*t)+.33*np.sin(TAU*2.756*f*t)*np.exp(-5*t)+.10*np.sin(TAU*5.404*f*t)*np.exp(-11*t))
                put(at, x*np.exp(-1.45*t)*(.86+.14*np.sin(TAU*(2.1+.37*i)*t)), .030/(1+.16*i), pos, .75, 1.2, 60)
        for side in (-1,1):
            rush(3526, 3735, .012, 2400, 9800, side*.05, side*.9, .05)
    rush(3525, 3667, .007, 610, 6300, 0, -.5, .16)
    bell(3700, 69, .047, -.23, 124)
    bell(3750, 74, .051, .26, 114)
    rush(3749,3798,.012,320,2300,.36,0,.71)


def release():
    # Moonrise: D, A(sus), then cut past the C bass to the rising F#.
    # Its borrowed Bb and C lead into one extra beat of A7 before the tonic.
    edit(3800, 'rise', 11.674, 100, .124, .12, 4)
    edit(3900, 'rise', 15.959, 400, .114, 4, 0)
    edit(4350, 'rise', 21.682, 100, .128, 3, 20)
    rush(3800, 3910, .039, 410, 6600, -.24, .45, .025)
    chords = [(38,57,62,66), (33,52,57,64), (33,54,62,69), (38,57,62,66),
              (31,55,62,67), (33,55,59,64), (33,54,57,62), (38,54,57,62),
              (34,53,58,62), (36,55,60,64), (33,55,61,64), (38,54,57,62)]
    for i, (root, *chord) in enumerate(chords):
        f = 3800+i*50
        final = i == 11
        bass(f, root, 160 if final else 50, .182 if i%2==0 or final else .115)
        for j, n in enumerate(chord):
            voice(f, n, 151 if final else 56, .041 if final else .028, .27*(j-1), 6, .38)
        if i < 7 or i >= 10:
            foot(f, .36 if i in (0,11) else .20, root, 46)
        if i < 6:
            fx(f+25, 'board0', .19, 1.27, (-1)**i*.41)
        for j, n in enumerate(chord):
            bell(f+(.87*j if final else 12.5*j), n+12, .075 if final else .036, .47*(j-1), 111)
    for f, n, length in [(3800,69,50), (3850,74,50), (3900,78,36), (3937.5,76,15),
                         (3950,74,49), (4000,71,50), (4050,69,93), (4150,74,89),
                         (4250,76,49), (4300,73,50), (4350,74,136)]:
        bell(f, n+12, .113, .24, length+47)
        voice(f, n, length+5, .049, -.15, 4, .36)
    for j, n in enumerate([78,81,86,90,93,90,86,81,82,86,89,94,91,88,84,79]):
        bell(4120+j*11.25, n, .044, -.7+1.4*j/15, 69, .63)
    rush(4281,4353,.034,260,4100,-.4,.4,.88)
    bell(4350, 62, .126, -.35, 210, .69)
    bell(4351, 81, .093, .45, 181, .65)
    rush(4350,4486,.028,220,6300,0,.38,.04)


def sting():
    put(4510, source('score_groveair')[sample(765):sample(1030)], .16, 0, 0, 57, 21)
    for i, f in enumerate([4558,4573,4586,4600,4612,4625]):
        pan = -.62+i*.12
        fx(f, 'moss'+str(i%3), .17+.02*i, 1.3+.16*(i%2), pan)
        fx(f+1, 'board0', .073, 1.6+.18*(i%2), pan)
    wood(4650,.121,2.24,.14,.03)
    wood(4675,.107,2.02,.14,.03)
    water(4710,.064,7)
    fx(4725, 'bubble', .51, 1.2, 0, .09)
    water(4725,.14,27)
    fx(4746, 'grab', .19, 1.42, -.16)


def cues(path):
    # Never let a crowded gameplay frame take over the designed foreground.
    # Fold identical commands together before pitching (e.g. multiple gates).
    events = {}
    for line in path.read_text(encoding='utf-8-sig').splitlines():
        if not line.strip() or line.lstrip().startswith('#'):
            continue
        frame, name, vol, rate, pan = line.split()
        f, gain, speed, pos = int(frame), float(vol), float(rate), float(pan)
        if not 0 <= f < 4775 or gain <= 0:
            continue
        if not re.fullmatch('[a-z0-9]+', name) or name == 'trailer' or not .05 <= speed <= 8:
            raise ValueError(line)
        key = f, name, speed, min(1, max(-1, pos))
        events[key] = max(events.get(key,0), min(gain,1))
    for (f, name, speed, pan), level in events.items():
        fx(f, name, level*.33, speed, pan, 0, bus=actions)
    # The toy's own clicks go the way of the clockwork in lake().
    a, b = sample(540), sample(800)
    actions[a:b] = shelf(actions[a:b], 1500, .45)
    # One RMS budget per 50 ms for the whole log, including tails crossing
    # shot boundaries. Lower it another 10 dB around scripted contacts.
    frames = np.arange(FRAMES)
    budget = np.interp(frames,
        [0,535,540,795,800,1474,1475,1799,1800,2449,2450,2499,2500,2888,2900,
         3099,3100,3524,3525,3799,3800,4100,4120,4550,4775],
        [.002,.0026,.0015,.0017,.011,.012,.0005,.0005,.017,.017,.002,.002,.016,.014,.001,
         .001,.015,.015,.0003,.0003,.008,.007,.001,.001,.001])
    for f in [1000,1150,1475,1625,1650,1800,2000,2025,2100,2200,2300,2350,2375,2450,
              *range(2500,2800,25),2888,3100,3125,3225,3525,3800,4350,4650,4675,4725]:
        budget[f-2:f+12] *= .3
    block = actions.reshape(FRAMES,-1)
    power = np.mean(block**2,axis=1)
    gain = np.minimum(1,budget/np.sqrt(np.convolve(power,[.25,.5,.25],'same')+1e-10))
    gain = np.min(np.lib.stride_tricks.sliding_window_view(np.pad(gain,2,mode='edge'),5),axis=1)
    mix[:] += actions*np.interp(np.arange(len(mix))/FRAME,frames,gain)[:,None]
    print('Mixed',len(events),'unique film cues')


def ambience():
    # Independent room responses, same space. Early wooden reflections and
    # a dark diffuse tail. Block convolution bounds memory usage.
    size = 131072
    for c in range(2):
        t = clock(81)
        ir = colour(t, 230, 4200)*np.exp(-5.4*t)*(1-np.exp(-35*t))
        ir *= .79/np.linalg.norm(ir)
        ir[:780] = 0
        for i, amp in enumerate([.28,-.19,.16,.11,-.09]):
            ir[900+i*614+rng.integers(350)] += amp
        h = np.fft.rfft(ir.astype('f'),size)
        for i in range(0,len(room),size//2):
            a = np.fft.rfft(room[i:i+size//2,c],size)
            mix[i:i+size,c] += np.fft.irfft(a*h)[:len(mix)-i]
    # Pull the whole return down with the picture, before the next contact.
    for f, length, floor in [(1475,7,.09), (1501,8,.042), (1800,7,.006), (2450,3,.2),
                             (2900,5,.11), (3525,6,.003), (3800,3,.12), (4775,8,0)]:
        x = mix[sample(f-length):sample(f)]
        x *= np.linspace(1,floor,len(x))[:,None]
    mix[sample(4775):] = 0


def limit(x, gain):
    # Stereo-linked 4 ms lookahead and 80 ms recovery. No upward compression.
    a = x*gain
    peaks = np.max(np.abs(a.reshape(-1,96)),axis=1)
    reduction = np.minimum(1,.805/np.maximum(.001,peaks))
    windows = np.lib.stride_tricks.sliding_window_view(np.pad(reduction,(3,6),mode='edge'),10)
    g = np.min(windows,axis=1)
    for i in range(1,len(g)):
        g[i] = min(g[i],.0125+.9875*g[i-1])
    g = np.convolve(np.pad(g,2,mode='edge'),[.1,.2,.4,.2,.1],'valid')
    return a*np.interp(np.arange(len(a))/48,np.arange(len(g)),g).astype('f')[:,None]


def meter(args, data=None):
    log = subprocess.run([FF,'-nostats','-hide_banner',*args,'-af','ebur128=peak=true',
                          '-f','null','-'],input=data,stderr=subprocess.PIPE,check=True)
    summary = log.stderr.decode(errors='replace').split('Summary:')[-1]
    print(summary.strip())
    return tuple(float(re.search(label+r'\s+(-?[\d.]+)',summary)[1]) for label in ('I:', 'Peak:'))


def master():
    # Centre the lows in all stereo sources and remove subsonic motion.
    raw = subprocess.check_output([FF,'-v','error',*PCM,'-i','-','-af',
        'highpass=f=26,pan=stereo|c0=0.5*c0+0.5*c1|c1=0.5*c0-0.5*c1,'
        'highpass=f=125:c=FR,pan=stereo|c0=c0+c1|c1=c0-c1',*PCM,'-'],input=mix.tobytes())
    x = np.frombuffer(raw,'<f4').reshape(-1,2).copy()
    x[sample(4775):] = 0
    loud, _ = meter([*PCM,'-i','-'], x.tobytes())
    gain = 10**((-13.75-loud)/20)
    path = GROVE / 'trailer.ogg'
    for _ in range(3):
        data = limit(x,gain)
        subprocess.run([FF,'-v','error','-y',*PCM,'-i','-','-map_metadata','-1',
                        '-flags:a','+bitexact','-fflags','+bitexact','-c:a','libvorbis',
                        '-q:a','7',path],input=data.tobytes(),check=True)
        loud, peak = meter(['-i',path])
        if peak <= -1.1 and abs(loud+14) <= .4:
            break
        gain *= 10**((min(-14-loud,-1.3-peak) if peak > -1.1 else -14-loud)/20)
    y = source('trailer')
    assert y.shape == mix.shape and np.isfinite(y).all()
    assert peak <= -1.1 and abs(loud+14) <= .5
    print(path.name, len(y), 'samples per channel,', path.stat().st_size,'bytes')


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--cues',type=Path,help='frame id volume pitch pan, one per line')
    args = parser.parse_args()
    for section in (lake,heist,march,breach,release,sting,ambience):
        print(section.__name__,flush=True)
        section()
    if args.cues:
        cues(args.cues)
    master()

