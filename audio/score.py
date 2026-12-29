"""The score. One tune, "Bigger Than the Barn": a small dragon's march in D that turns into a hymn. Run:  python score.py [song ...]
Every loop is written as BODY seconds of music plus TAIL seconds of ringing room. Sound.cs starts the next round exactly BODY seconds after this one, so the tail of one lies over the start of the next."""
import sys, json, time
from multiprocessing import Pool
from synth import *
OUT = os.path.join(os.path.dirname(HERE), "game/Assets/Resources/Music"); TAIL = 4.0
M = midi
# ---- the tune: A (8 bars), B (8 bars), A again and home (8 bars)
A1 = "D5:1 D5:.75 E5:.25 F#5:1 A5:1 | G5:.75 F#5:.25 E5:1 D5:.5 E5:.5 B4:1 | A4:1 D5:1 F#5:.75 E5:.25 D5:1 | E5:2 A4:1 r:1"
A2 = "D5:1 D5:.75 E5:.25 F#5:1 B5:1 | A5:.75 G5:.25 F#5:1 E5:.5 D5:.5 G5:1 | F#5:1 E5:.75 D5:.25 E5:1 C#5:1 | D5:2 r:.5 A4:.5 B4:.5 C#5:.5"
B1 = "B5:1.5 A5:.5 G5:1 F#5:1 | A5:1.5 G5:.5 F#5:1 D5:1 | G5:1.5 F#5:.5 E5:1 D5:1 | F#5:1 E5:1 C#5:2"
B2 = "D5:1 E5:.5 F#5:.5 G5:1 A5:1 | B5:1 C#6:.5 B5:.5 A5:1 F#5:1 | G5:1 F#5:.5 E5:.5 F#5:1 D5:1 | E5:3 A4:.5 C#5:.5"
C1 = "D5:1 D5:.75 E5:.25 F#5:1 A5:1 | G5:.75 F#5:.25 E5:1 D5:.5 E5:.5 B4:1 | A4:1 D5:1 F#5:.75 E5:.25 D5:1 | E5:1.5 F#5:.5 G5:1 E5:1"
C2 = "A5:1 A5:.75 B5:.25 D6:1 A5:1 | B5:1.5 A5:.5 G5:1 E5:1 | F#5:1 D5:.5 E5:.5 F#5:1 E5:1 | D5:2.5 r:.5 A4:.5 C#5:.5"
THEME = tune(' '.join([A1, A2, B1, B2, C1, C2]))
# two chords a bar
HA1 = "D D | Em G | D/F# Bm | A A"; HA2 = "D Bm | D/F# G | D/A A7 | D D"; HB1 = "G G/B | D/F# D | Em G | F#m A/C#"; HB2 = "Bm G | G D/F# | Em Bm | A A7"; HC2 = "D D/F# | G Em | D/A A7 | D D"
HARM = ' '.join([HA1, HA2, HB1, HB2, HA1.replace('A A', 'A A7'), HC2]).replace('|', ' ').split()
def bassline(h, lo): return [near(chord(c)[1], lo) for c in h]
def loop(sec, seed, bpm): return Bus(sec + TAIL, seed, bpm)
def seq(bus, inst, notes, **k): bus.line(inst, notes, **k)
def bars(*b): return lambda beat: int(beat // 4) in b
def pick(notes, f): return [q for q in notes if f(q[0])]
sec_ = lambda beat: 0 if beat < 32 else 1 if beat < 64 else 2

def theme():
    """Six stems of 60 s at 96 to the minute."""
    S = 60.0; bpm = 96; st = {}; h = HARM; V = voices(h, 62); Vh = voices(h, 69); bs = bassline(h, 40)
    # 1 plucked: the chicken-sized band. Pizzicato walking under a kalimba that skips.
    b = loop(S, 1, bpm)
    for i in range(48):
        t = i * 2; b.n(pizz, t, bs[i], 1, .80, .15, 1.1); fifth = near((chord(h[i])[0][2]), bs[i] - 3 if i % 4 else bs[i] + 4); b.n(pizz, t + 1, V[i][0], .5, .45, -.2, .8); b.n(pizz, t + 1, V[i][2], .5, .5, -.25, .8)
        if i % 4 == 3: b.n(pizz, t + 1.5, near(chord(h[(i + 1) % 48])[1], bs[i]) - (1 if i % 8 == 3 else 2), .5, .5, .15, .9)
        v = [q + 12 for q in V[i]]; pat = [(0, 0), (.5, 1), (1, 2), (1.5, 1)] if sec_(t) != 1 else [(0, 2), (.5, 1), (1, 0), (1.5, 2)]
        for q, k in pat: b.n(kalimba, t + q, v[k], 1, .55 if q == 0 else .36, .35, .85)
    for t, m, d in pick(THEME, lambda t: sec_(t) == 2): b.n(kalimba, t, m + 12 if m < 74 else m, d, .5, .3, .6)
    for t in range(0, 96, 4): b.n(block, t + 1, 60, 1, .20, -.4, .5); b.n(block, t + 3, 50, 1, .28, -.4, .5)
    b.n(block, 29.5, 60, 1, .35, -.4, .6); b.n(block, 30, 60, 1, .4, -.4, .6); b.n(block, 93.5, 60, 1, .35, -.4, .6)
    st['theme_1'] = ('pluck', b.out('parlour', .22), -21.0)
    # 2 recorder: the tune, a little too proud.
    b = loop(S, 2, bpm); b.line(recorder, THEME, .62, -.1, .8, .90, swell=.15)
    for t, m in ((0, 73), (8, 68 + 1), (32, 81), (48, 73), (64, 73), (80, 80)): b.n(recorder, t - .09 if t else 0.0, m + (1 if t else 0), .09, .3, -.1, .35)
    b2 = "r:14 r:1 E6:.25 D6:.25 C#6:.5 | r:12 r:1 D6:.5 A5:.5 D6:1 r:1"; b.line(recorder, tune(b2), .4, -.4, .45, .7)
    al = "r:32 G4:3 D5:1 | F#4:2 A4:2 | B4:2 B4:1 A4:1 | A4:2 E4:2 | F#4:2 B4:1 D5:1 | D5:2 D5:2 | B4:2 D5:1 B4:1 | C#5:3 r:1"; b.line(recorder, tune(al), .45, .35, .5, .95)
    st['theme_2'] = ('recorder', b.out('parlour', .30), -20.5)
    # 3 farmyard band: clarinet answers, bassoon struts, bodhran.
    b = loop(S, 3, bpm); cl = "F#4:2 A4:1 D5:1 | B4:2 r:.5 D5:.5 C#5:.5 B4:.5 | A4:2 B4:1 A4:.5 B4:.5 | C#5:1 B4:.5 A4:.5 E5:1 C#5:1 | F#4:2 D5:2 | D5:1.5 C#5:.5 B4:1 D5:1 | A4:2 G4:2 | F#4:.5 G4:.5 A4:.5 B4:.5 A4:1 r:1 " \
      "r:1 D5:.5 C#5:.5 B4:.5 A4:.5 G4:1 | A4:1 r:.5 A4:.5 D5:.5 C#5:.5 B4:.5 A4:.5 | B4:2 r:.5 B4:.5 C#5:.5 D5:.5 | C#5:1 A4:1 E5:1 A4:1 | F#5:2 D5:1 E5:1 | D5:2 A4:.5 B4:.5 A4:1 | B4:1.5 A4:.5 B4:1 F#4:1 | G4:.5 A4:.5 B4:.5 C#5:.5 E5:1 r:1 " \
      "F#4:1 A4:1 D5:1 F#5:1 | E5:1 B4:1 B4:.5 C#5:.5 D5:1 | A4:1.5 G4:.5 F#4:1 B4:1 | C#5:1 A4:1 C#5:1 A4:1 | F#5:2 F#5:1.5 E5:.5 | D5:2 B4:2 | A4:1 B4:1 A4:1 G4:1 | F#4:2.5 r:1.5"
    b.line(clarinet, tune(cl), .60, .3, .72, .95)
    for i in range(48):
        t = i * 2; m = bs[i]; m = m if m >= 38 else m + 12; b.n(bassoon, t, m, .5, .72, -.35, .62); q = near(chord(h[i])[0][2], m); b.n(bassoon, t + 1, q if q > m else q + 12, .4, .5, -.35, .5)
        if i % 8 == 7: [b.n(bassoon, t + 1 + k * .25, near(chord(h[i])[1], 45) + z, .22, .55, -.35, .5) for k, z in enumerate((0, 2, 4, 5))]
    for bar in range(24):
        t = bar * 4; hits = [(0, 'D', 1), (1, 't', .45), (1.5, 't', .35), (2, 'D', .75), (2.75, 't', .3), (3, 't', .6), (3.5, 't', .4)] if bar % 4 != 3 else [(0, 'D', 1), (.75, 't', .35), (1, 't', .6), (1.5, 'D', .6), (2, 'D', .8), (2.5, 't', .5), (3, 't', .7), (3.25, 't', .4), (3.5, 't', .6), (3.75, 't', .5)]
        for q, w, v in hits: b.n(bodhran if w == 'D' else tak, t + q, 40, 1, v * .85, .05, .85)
        for q in (1, 3): b.n(tamb, t + q, 60, 1, .32, .45, .8)
    st['theme_3'] = ('farm', b.out('barn', .20), -20.0)
    # 4 market: strings carry it, accordion pumps.
    b = loop(S, 4, bpm)
    for i in range(48):
        t = i * 2
        for m in V[i]: b.n(accordion, t + 1, m, .55, .55, .4, .40, 1)
        b.n(accordion, t, near(chord(h[i])[1], 50), .6, .6, .4, .5, 1)
    b.line(accordion, pick(tune("r:28 A5:.5 G5:.5 F#5:.5 E5:.5 D5:.5 E5:.5 F#5:.5 D5:.5 | r:28 E5:.5 F#5:.5 G5:.5 A5:.5 G5:.5 F#5:.5 E5:.5 C#5:.5 | r:28 r:1 D5:.25 F#5:.25 A5:.5 D6:1 r:1"), lambda t: True), .55, .4, .55, .85)
    b.line(violins, [(t, m, d) for t, m, d in THEME if sec_(t) >= 1], .72, 0, 1.5, 1.0, swell=.2)
    hi = "D5:4 | B4:2 D5:2 | D5:2 D5:2 | C#5:4 | D5:2 F#5:2 | D5:2 G5:2 | F#5:2 E5:2 | D5:3 r:1"; b.line(violins, tune(hi), .52, 0, 1.05, 1.02)
    b.line(violins, [(t, m + 12, d) for t, m, d in THEME if t >= 80 and t < 95 and m < 86], .6, 0, .7, 1.0)
    vla = [(i * 2, V[i][1], 2.0) for i in range(48)]; b.line(violas, vla, .5, 0, .72, 1.03); b.line(violas, [(i * 2, V[i][0], 2.0) for i in range(32, 48)], .5, .2, .6, 1.03)
    b.line(celli, [(i * 2, bs[i] + 12 if bs[i] < 43 else bs[i], 1.9) for i in range(48)], .6, 0, .55, .98); b.line(celli, tune("r:32 B3:3 D4:1 | A3:2 D4:2 | E4:2 D4:2 | C#4:2 E4:2 | D4:2 B3:2 | B3:2 A3:2 | B3:1 C#4:1 D4:2 | C#4:3 r:1"), .62, 0, .7, 1.0)
    st['theme_4'] = ('strings', b.out('hall', .26), -19.0)
    # 5 castle: horns take the tune at the second A, trombones and tuba march, timpani, side drum.
    b = loop(S, 5, bpm)
    fan = "r:12 A4:.5 A4:.25 A4:.25 C#5:1 E5:1 r:1"; b.line(trumpets, tune(fan), .62, 0, .5, .8); b.line(trumpets, tune("r:44 E4:.5 E4:.25 E4:.25 A4:1 C#5:1.5 r:.5"), .6, 0, .5, .8); b.line(trumpets, tune("r:60 A4:.5 A4:.25 A4:.25 C#5:.5 E5:.5 A5:1.2 r:.8"), .7, 0, .5, .8)
    b.line(horns, [(t, m - 12, d) for t, m, d in THEME if sec_(t) != 1], .74, 0, 1.35, .95, swell=.2); b.line(horns, tune("r:32 D4:2 G4:2 | F#4:2 A4:2 | G4:2 B4:2 | A4:2 E4:2 | F#4:2 B4:2 | D5:2 A4:2 | B4:2 F#4:2 | A4:3 r:1"), .60, 0, .8, 1.0)
    b.line(trumpets, [(t, m, d) for t, m, d in THEME if 80 <= t < 94], .74, 0, .75, .92)
    Vb = voices(h, 53)
    for i in range(48):
        t = i * 2; long = sec_(t) == 1
        for m in Vb[i][:2]: b.n(bones, t, m, 1.9 if long else .8, .52 if long else .62, 0, .55)
        b.n(tuba, t, bs[i], 1.7 if long else .8, .7, 0, .6); 
        if not long: b.n(tuba, t + 1, near(chord(h[i])[0][2], bs[i] - 2), .6, .5, 0, .5)
    for bar in range(24):
        t = bar * 4; c = chord(h[bar * 2]); tm = 38 if 2 in c[0] else 45 if 9 in c[0] else 43; b.n(timpani, t, tm, 1, .75, .2, 1); b.n(timpani, t + 2, tm if tm == 38 else 38 if 2 in chord(h[bar * 2 + 1])[0] else 45, 1, .5, .2, 1)
        if bar % 4 == 3: [b.n(timpani, t + 3 + k * .25, 45, 1, .4 + .12 * k, .2, .9) for k in range(4)]
        if bar < 8 or bar >= 16:
            for q, v in ((0, .6), (1, .4), (1.5, .3), (1.75, .3), (2, .55), (3, .45), (3.5, .35), (3.75, .4)): b.n(snare, t + q, 40, 1, v, -.2, .6)
        if bar in (7, 15): b.n(roll, t + 2, 40, 2, .55, -.2, .6)
    for t in (32, 64, 80): b.n(cymbal, t, 60, 1, .7, .3, .8)
    b.n(swell, 60, 60, 4, .7, .3, .8)
    st['theme_5'] = ('brass', b.out('hall', .30), -18.0)
    # 6 mountain: the hymn. Four-part choir, organ pedals, low strings.
    b = loop(S, 6, bpm); Vc = voices(h, 60, 4)
    top = "D5:2 F#5:2 | E5:2 D5:2 | D5:2 F#5:2 | E5:4 | D5:2 F#5:2 | F#5:2 G5:2 | F#5:2 E5:2 | D5:4 | G5:2 G5:2 | F#5:4 | G5:2 G5:2 | F#5:2 E5:2 | F#5:2 G5:2 | B5:2 A5:2 | G5:2 F#5:2 | E5:4 | D5:2 F#5:2 | E5:2 D5:2 | D5:2 F#5:2 | E5:2 G5:2 | A5:2 D6:2 | B5:2 G5:2 | F#5:2 E5:2 | D5:4"
    sop = tune(top); b.line(choir, sop, .72, 0, 1.5, 1.05, swell=.25, loose=.015)
    alt = [(i * 2, max([q for q in Vh[i] if q < [m for t, m, d in sop if t <= i * 2][-1]] or [66]), 2) for i in range(48)]; b.line(choir, alt, .5, 0, .8, 1.05, loose=.015)
    ten = [(i * 2, V[i][1] if V[i][1] < 67 else V[i][0], 2) for i in range(48)]; b.line(choir, ten, .55, 0, .8, 1.05, loose=.015); b.line(choir, [(i * 2, near(chord(h[i])[1], 47), 2) for i in range(48)], .6, 0, .9, 1.05, loose=.015)
    for i in range(48): b.n(organ, i * 2, near(chord(h[i])[1], 33) if near(chord(h[i])[1], 33) >= 28 else near(chord(h[i])[1], 33) + 12, 2, .8, 0, .55, 1.0)
    b.line(basses, [(i * 2, bs[i] if bs[i] >= 33 else bs[i] + 12, 2) for i in range(48)], .65, 0, .5, 1.02); b.line(celli, [(i * 2, near(chord(h[i])[0][2], 48), 2) for i in range(48)], .5, 0, .6, 1.02)
    for t in (0, 32, 64, 80): b.n(bell, t, 50, 6, .6, -.3, .55); b.n(bell, t, 62, 6, .35, -.3, .4)
    st['theme_6'] = ('choir', b.out('minster', .36), -18.0)
    return S, st

def den():
    """Lullaby: the tune in three, sixteen bars, 40 s. Plucked strings and a low recorder by the fire."""
    bpm = 72; S = 40.0; b = loop(S, 21, bpm); h = "D Bm G A | D/F# G Em7 A | Bm F#m G D | Em7 D/F# A7 D".replace('|', ' ').split(); V = voices(h, 57, 3)
    mel = "D5:1.5 E5:.5 F#5:1 | A5:1.5 G5:.5 F#5:1 | G5:1 F#5:.5 E5:.5 D5:1 | E5:2 A4:1 | D5:1.5 E5:.5 F#5:1 | B5:1.5 A5:.5 G5:1 | F#5:1 E5:1 D5:1 | E5:2 r:1 | F#5:1.5 E5:.5 D5:1 | C#5:1.5 D5:.5 A4:1 | B4:1 D5:1 G5:1 | F#5:2 D5:1 | G5:1 F#5:.5 E5:.5 B4:1 | A4:1 D5:1 F#5:1 | E5:1.5 D5:.5 C#5:1 | D5:2 r:1"
    n = tune(mel); b.line(recorder, [(t, m - 12, d) for t, m, d in n], .5, -.15, .62, .98, swell=.12, loose=.02); b.line(kalimba, [(t, m, d) for t, m, d in n if t % 3 == 0 or t >= 24], .42, .3, .62, loose=.02)
    for i, c in enumerate(h):
        t = i * 3; bass = near(chord(c)[1], 43); b.n(harp, t, bass, 2.6, .6, 0, 1.4, loose=.012); v = V[i] + [V[i][0] + 12]
        for q, k in ((1, 0), (1.5, 1), (2, 2), (2.5, 1)): b.n(harp, t + q, v[k], 1.6, .38, -.25, 1.2, loose=.015)
        for m in V[i]: b.n(violas, t, m, 3, .32, .1, .34, 1.08, loose=.03)
        b.n(celli, t, bass if bass > 38 else bass + 12, 3, .36, .2, .42, 1.06, loose=.03)
    return S, {'den': ('den', b.out('den', .30), -20.0)}

def title():
    """Curtain up: harp, a far recorder, strings rising like morning. 48 s."""
    bpm = 80; S = 48.0; b = loop(S, 31, bpm); h = "D D | G/B G | D/F# Bm | Asus4 A | Bm Bm | G D/F# | Em7 A7 | D D | G G | D/F# D | Em7 Em7 | F#m Bm | G A/C# | D G | Em7 A7 | D D".replace('|', ' ').split(); h = [c.replace('/B', '/B') for c in h]; V = voices(h, 60, 3)
    mel = "r:4 | r:4 | r:2 A4:1 B4:.5 C#5:.5 | D5:1 D5:.75 E5:.25 F#5:1 A5:1 | F#5:3 r:1 | B5:1.5 A5:.5 F#5:1 D5:1 | G5:1.5 F#5:.5 E5:1 C#5:1 | D5:3 r:1 | B5:1.5 A5:.5 G5:1 F#5:1 | A5:1.5 G5:.5 F#5:1 D5:1 | G5:1.5 F#5:.5 E5:1 D5:1 | C#5:1 E5:1 D5:2 | D5:.5 E5:.5 F#5:.5 G5:.5 A5:1 C#6:1 | D6:1.5 A5:.5 B5:1 G5:1 | F#5:1 E5:.5 D5:.5 E5:1 C#5:1 | D5:4"
    n = tune(mel); b.line(recorder, pick(n, lambda t: t < 32), .5, -.15, .75, .96, loose=.015); b.line(violins, pick(n, lambda t: t >= 32), .68, 0, 1.75, 1.02, swell=.2, loose=.012); b.line(horns, [(t, m - 12, d) for t, m, d in n if t >= 48], .55, 0, .85, .98)
    for i, c in enumerate(h):
        t = i * 2; bass = near(chord(c)[1], 40); up = [bass, bass + 12] + V[i] + [q + 12 for q in V[i][:2]]
        for k, m in enumerate(up[:4] if i % 2 else [up[0], up[2], up[3], up[4]]): b.n(harp, t + k * .5, m + (12 if k == 3 and i % 4 == 2 else 0), 2, .55 if k == 0 else .38, -.3 + .12 * k, 1.3, loose=.012)
        g = .30 + .30 * min(1, i / 16)
        for m in V[i]: b.n(violas, t, m, 2, g, .1, .5, 1.1, loose=.03)
        b.n(celli, t, bass if bass > 37 else bass + 12, 2, g + .05, .2, .5, 1.05, loose=.02); 
        if i >= 16: b.n(basses, t, bass, 2, .45, 0, .32, 1.03); 
        if i >= 24: [b.n(choir, t, m, 2, .4, 0, .35, 1.05) for m in V[i]]
    for t in (32, 48, 56): b.n(triangle, t, 60, 1, .5, .4, .5)
    b.n(swell, 28, 60, 4, .5, .2, .6); b.n(timpani, 32, 38, 1, .4, .2, .9); b.n(timpani, 48, 43, 1, .5, .2, .9); [b.n(timpani, 58 + k * .25, 45, 1, .22 + .04 * k, .2, .8) for k in range(8)]; b.n(timpani, 60, 38, 1, .6, .2, .9)
    return S, {'title': ('title', b.out('hall', .34), -18.5)}

def storm():
    """Knights: the tune in B minor, in a hurry. 24 bars at 144, 40 s."""
    bpm = 144; S = 40.0; b = loop(S, 41, bpm); h = "Bm Bm | Em Bm | G Em | F#7 F#7 | Bm Bm | G D/F# | Em F#7 | Bm Bm | Em Em | A A | D G | F#7 F#7 | Bm A/C# | D Em | F#7 F#7 | Bm Bm | Bm Bm | Em Bm | G Em | F#7 F#7 | G A | Bm Em | F#7 F#7 | Bm F#7".replace('F#7', 'F#7').replace('|', ' ').split(); V = voices(h, 59, 3)
    mel = "B4:1 B4:.75 C#5:.25 D5:1 F#5:1 | E5:.75 D5:.25 C#5:1 B4:1 F#4:1 | G4:1 B4:1 E5:.75 D5:.25 B4:1 | C#5:2 A#4:1 F#4:1 | B4:1 B4:.75 C#5:.25 D5:1 G5:1 | F#5:.75 E5:.25 D5:1 A4:1 D5:1 | E5:1 D5:.75 C#5:.25 A#4:1 C#5:1 | B4:2 r:2 | " \
          "G5:1.5 F#5:.5 E5:1 B4:1 | E5:1.5 D5:.5 C#5:1 A4:1 | F#5:1.5 E5:.5 D5:1 B4:1 | A#4:2 C#5:2 | D5:1 D5:.5 E5:.5 E5:1 C#5:1 | F#5:1.5 E5:.5 G5:1 E5:1 | F#5:3 E5:1 | D5:2 B4:2 | " \
          "B4:1 B4:.75 C#5:.25 D5:1 F#5:1 | E5:.75 D5:.25 C#5:1 B4:1 F#4:1 | G4:1 B4:1 E5:.75 D5:.25 B4:1 | C#5:2 A#4:1 F#4:1 | B5:1.5 A5:.5 C#6:1.5 B5:.5 | D6:1 B5:1 G5:1 E5:1 | F#5:1 E5:.5 D5:.5 C#5:1 A#4:1 | B4:1.5 r:1 F#4:.5 A#4:.5 C#5:.5"
    n = tune(mel); b.line(horns, [(t, m if m < 72 else m - 12, d) for t, m, d in n if not 32 <= t < 64], .82, 0, 1.35, .85, swell=.2); b.line(trumpets, pick(n, lambda t: t >= 64), .75, 0, .75, .8); b.line(violins, [(t, m + (12 if t < 32 else 0), d) for t, m, d in n if t >= 32], .78, 0, 1.6, .98, swell=.2)
    for i, c in enumerate(h):
        t = i * 2; bass = near(chord(c)[1], 40); p = chord(c)[0]; low = near(chord(c)[1], 47)
        for k in range(4): b.n(lambda m, d, v, r: section(m, d, v, r, 4, .3, .3, .02, .05, 5, .9, 'cello'), t + k * .5, low + (0, 0, 12, 0)[k] if k != 3 else near(p[2], low), .34, .85 if k == 0 else .6, 0, .75, 1, .005)
        b.n(tuba, t, bass, .9, .75, 0, .55); b.n(basses, t, bass, .9, .8, 0, .5)
        for m in V[i][1:]: b.n(lambda m, d, v, r: section(m, d, v, r, 5, .5, -.1, .05, .1, 6, .9, 'violin', trem=11), t, m + 12, 2, .5, 0, .42, 1.0)
        if i % 4 == 3: [b.n(bones, t, m - 12, .5, .85, 0, .6) for m in V[i]]; [b.n(bones, t + .75, m - 12, .9, .8, 0, .6) for m in V[i]]
    for bar in range(24):
        t = bar * 4; tm = 47 - 12 if 11 in chord(h[bar * 2])[0] else 42; b.n(timpani, t, tm + 12 if tm < 36 else tm, 1, .85, .2, 1); b.n(timpani, t + 1.5, 42, 1, .5, .2, .9); b.n(timpani, t + 2, 47, 1, .7, .2, .9)
        for q, v in ((0, .75), (.5, .3), (.75, .35), (1, .6), (1.5, .35), (2, .7), (2.5, .3), (2.75, .35), (3, .65), (3.25, .3), (3.5, .45), (3.75, .4)): b.n(snare, t + q, 40, 1, v, -.2, .6, loose=.004)
        for q in (0, 1.5, 3): b.n(bodhran, t + q, 40, 1, .9, .1, .8)
    for t in (0, 32, 64, 80): b.n(cymbal, t, 60, 1, .85, .3, .8)
    b.n(swell, 60, 60, 4, .8, .3, .8); b.n(swell, 92, 60, 4, .7, .3, .8)
    return S, {'storm': ('storm', b.out('hall', .24), -17.5)}

def giving():
    """Giving back, and the spoon: a music box that has nearly run down, and the strings that hold it up. 54 s."""
    bpm = 160 / 3; bpm = 640 / 9; S = 54.0; bpm = 64 * 60 / S; b = loop(S, 51, bpm); h = "D D | Em7 G | D/F# Bm | A A | Bm G | D/F# G | D/A A7 | D D | G G/B | D/F# Bm | Em7 G | F#m A/C# | Bm G | G D/F# | Em7 A7 | D D".replace('|', ' ').split(); V = voices(h, 60, 3)
    n = [q for q in tune(' '.join([A1, A2.replace('r:.5 A4:.5 B4:.5 C#5:.5', 'r:2'), B1, "D5:1 E5:.5 F#5:.5 G5:1 A5:1 | B5:1 C#6:.5 B5:.5 A5:1 F#5:1 | G5:1 F#5:.5 E5:.5 E5:1 C#5:1 | D5:3 r:1"]))]
    b.line(musicbox, [(t, m + 12 if m < 78 else m, d) for t, m, d in n], .6, -.12, 1.0, loose=.012)
    for i, c in enumerate(h):
        t = i * 2; v = [q + 12 for q in V[i]]
        for q, k in ((0, 0), (.5, 1), (1, 2), (1.5, 1)): b.n(musicbox, t + q, v[k], 1, .26, .25, .7, loose=.012)
        for m in V[i]: b.n(violas, t, m, 2, .30 + .12 * (i >= 16), .1, .5, 1.1, loose=.03)
        bass = near(chord(c)[1], 45); b.n(celli, t, bass, 2, .4, .2, .6, 1.06, loose=.02)
        if i >= 16: b.n(basses, t, bass - 12 if bass - 12 >= 28 else bass, 2, .4, .2, .5, 1.05)
    fid = "r:32 D5:3 B4:1 | A4:2 D5:2 | E5:2 D5:2 | C#5:2 E5:2 | F#5:2 G5:1 F#5:1 | G5:2 F#5:1 D5:1 | B4:2 C#5:2 | D5:4"; b.line(fiddle, tune(fid), .5, .15, .60, 1.0, loose=.015); b.line(violins, [(t, m - 12, d) for t, m, d in tune(fid)], .4, 0, .55, 1.05, loose=.02)
    return S, {'giving': ('giving', b.out('hall', .36), -19.5)}

def credits():
    """Everybody has a go. 32 bars at 120, 64 s."""
    bpm = 120; S = 64.0; b = loop(S, 61, bpm); h = HARM + (HA1 + ' ' + HC2).replace('|', ' ').split(); h[46:48] = ['D', 'A7']; V = voices(h, 62); bs = bassline(h, 40)
    th = tune(' '.join([A1, A2, B1, B2, C1, C2, A1, C2])); runs = lambda q: q
    who = [(0, 32, bassoon, -19, 1.15, .2), (32, 48, accordion, 0, 1.4, .3), (48, 64, clarinet, 0, 1.0, .2), (64, 96, fiddle, 0, 1.15, -.15), (96, 129, violins, 0, 1.6, 0)]
    for a, z, f, tr, g, p in who: b.line(f, [(t, m + (tr if tr != -19 else -24 if m > 76 else -12), d) for t, m, d in th if a <= t < z], .72, p, g, .88)
    b.line(recorder, [(t, m + 12 if m < 76 else m, d) for t, m, d in th if 96 <= t < 128], .6, -.35, .5, .85); b.line(horns, [(t, m - 12, d) for t, m, d in th if t >= 96], .7, 0, .7, .9); b.line(trumpets, pick(th, lambda t: t >= 112 and t < 126), .7, 0, .45, .85)
    b.line(recorder, tune("r:12 r:1 A5:.5 B5:.5 C#6:.5 D6:.5 E6:1 | r:12 D6:.5 A5:.5 F#5:.5 A5:.5 D6:1 r:1"), .55, -.35, .6, .75); b.line(clarinet, tune("r:64 F#4:1 A4:1 D5:1 C#5:1 | B4:1 E5:1 D5:1 B4:1 | A4:1 B4:.5 C#5:.5 D5:1 B4:1 | C#5:1 E5:1 C#5:1 A4:1 | D5:1 F#5:1 F#5:1 E5:1 | D5:2 E5:1 B4:1 | A4:1 B4:1 A4:1 G4:1 | F#4:3 r:1"), .55, .35, .6, .92)
    for i in range(64):
        t = i * 2; b.n(pizz, t, bs[i], 1, .85, .1, 1.3); b.n(bassoon if i >= 16 else pizz, t + 1, near(chord(h[i])[0][2], bs[i] + 5), .4, .5, -.3, .55)
        if i >= 48: b.n(tuba, t, bs[i], .8, .7, 0, .6)
        for m in V[i]: b.n(harp, t + 1, m, .4, .5, -.4, 1.0); b.n(accordion, t + 1, m, .4, .5, .4, .28) if i >= 16 else None
        if i >= 32: [b.n(violas, t, m, 2, .4, .1, .35, 1.02) for m in V[i][:2]]
    for bar in range(32):
        t = bar * 4
        for q, w, v in ((0, 'D', 1), (1, 't', .55), (1.5, 't', .35), (2, 'D', .8), (2.5, 't', .4), (3, 't', .65), (3.5, 't', .4), (3.75, 't', .3)): b.n(bodhran if w == 'D' else tak, t + q, 40, 1, v * .85, .05, .85)
        for q in (1, 3): b.n(tamb, t + q, 60, 1, .5, .45, .8); b.n(block, t + q + .5, 60, 1, .25, -.4, .5)
        if bar >= 24: b.n(timpani, t, 38 if 2 in chord(h[bar * 2])[0] else 45, 1, .7, .2, .9); [b.n(snare, t + q, 40, 1, v, -.2, .5) for q, v in ((0, .5), (1, .4), (1.75, .3), (2, .5), (3, .4), (3.5, .35), (3.75, .35))]
    for t in (64, 96, 112): b.n(cymbal, t, 60, 1, .6, .3, .7)
    return S, {'credits': ('credits', b.out('barn', .24), -17.5)}

def finale():
    """The whole story in ninety seconds: a music box, a small bold recorder, a barn dance, the hymn at full height, and then a chicken-sized last word."""
    class Rub(Bus):
        """Tempo that breathes: beats to seconds through a map."""
        def __init__(s, sec, seed, marks): s.x = np.zeros((2, N(sec)), np.float32); s.r = np.random.default_rng(seed); g = np.arange(0, marks[-1][0] + 8, .01); bp_ = np.interp(g, *zip(*marks)); s.g = g; s.c = np.concatenate([[0], np.cumsum(.01 * 60 / bp_)[:-1]])
        def at(s, beat): return float(np.interp(beat, s.g, s.c))
    b = Rub(100, 71, [(0, 66), (14, 62), (16, 80), (30, 84), (32, 96), (62, 98), (64, 84), (92, 82), (95.5, 58), (96, 76), (108, 70), (116, 46), (124, 46)])
    # 0-16: music box, alone, first four bars
    h1 = "D D | Em7 G | D/F# Bm | A A".replace('|', ' ').split(); V1 = voices(h1, 60, 3); n1 = tune(A1); b.line(musicbox, [(t, m + 12, d) for t, m, d in n1], .55, -.1, 1.1, loose=.01)
    for i in range(2, 8): [b.n(violas, i * 2, m, 2, .22 + .03 * i, .1, .5, 1.1, loose=.03) for m in V1[i]]
    # 16-32: recorder answers, pizzicato and kalimba wake up
    h2 = HA2.replace('|', ' ').split(); V2 = voices(h2, 62); n2 = [(t + 16, m, d) for t, m, d in tune(A2)]; b.line(recorder, n2, .6, -.1, .85, .92)
    for i in range(8):
        t = 16 + i * 2; bs = near(chord(h2[i])[1], 40); b.n(pizz, t, bs, 1, .75, .15, 1.6); [b.n(pizz, t + 1, m, .5, .45, -.2, 1.1) for m in V2[i][:2]]; [b.n(kalimba, t + q, V2[i][k] + 12, 1, .4, .35, .8) for q, k in ((0, 0), (.5, 1), (1, 2), (1.5, 1))]; [b.n(violas, t, m, 2, .35, .1, .4, 1.08) for m in V2[i]]; b.n(celli, t, bs + 12 if bs < 40 else bs, 2, .4, .2, .5, 1.04)
    b.n(swell, 30, 60, 2, .4, .2, .6)
    # 32-64: B section as a barn dance: clarinet, accordion, fiddle, bodhran
    h3 = (HB1 + ' ' + HB2).replace('|', ' ').split(); V3 = voices(h3, 62); n3 = [(t + 32, m, d) for t, m, d in tune(B1 + ' ' + B2)]; b.line(fiddle, n3, .72, -.2, .8, .95); b.line(clarinet, [(t, m - 12, d) for t, m, d in n3 if t < 48], .6, .3, .5, .92); b.line(violins, pick(n3, lambda t: t >= 48), .74, 0, 1.4, 1.0, swell=.2); b.line(horns, [(t + 48, m, d) for t, m, d in tune("F#4:2 B4:2 | D5:2 A4:2 | B4:2 F#4:2 | A4:1 A4:1 C#5:1 E5:1")], .62, 0, .8, 1.0)
    for i in range(16):
        t = 32 + i * 2; bs = near(chord(h3[i])[1], 40); [b.n(accordion, t + 1, m, .5, .55, .4, .34) for m in V3[i]]; b.n(pizz, t, bs, 1, .85, .1, 1.4); b.n(bassoon, t, bs if bs >= 38 else bs + 12, .6, .6, -.35, .5); b.n(celli, t, bs + 12 if bs < 40 else bs, 2, .5, .2, .55, 1.0); [b.n(violas, t, m, 2, .42, .1, .4, 1.02) for m in V3[i][:2]]
        for q, w, v in ((0, bodhran, .9), (.5, tak, .35), (1, tak, .6), (1.5, tak, .4)): b.n(w, t + q, 40, 1, v * (.8 + .02 * i), .05, .85)
        b.n(tamb, t + 1, 60, 1, .45, .45, .8)
    b.n(roll, 61, 40, 3, .7, -.2, .6); [b.n(timpani, 62 + k * .25, 45, 1, .3 + .07 * k, .2, .9) for k in range(8)]; b.n(swell, 60, 60, 4, .95, .3, .9)
    # 64-96: the hymn, everyone
    h4 = (HA1.replace('A A', 'A A7') + ' ' + HC2).replace('|', ' ').split(); V4 = voices(h4, 62); V4c = voices(h4, 69); n4 = [(t + 64, m, d) for t, m, d in tune(C1 + ' ' + C2.replace('D5:2.5 r:.5 A4:.5 C#5:.5', 'D5:4'))]; b.line(violins, [(t, m + (12 if m < 77 and t >= 80 else 0), d) for t, m, d in n4], .88, 0, 1.75, 1.0, swell=.15); b.line(horns, [(t, m - 12, d) for t, m, d in n4], .85, 0, 1.0, .97); b.line(trumpets, n4, .75, 0, .8, .93); b.line(choir, n4, .88, 0, 1.5, 1.02, swell=.2)
    for i in range(16):
        t = 64 + i * 2; c = chord(h4[i]); bs = near(c[1], 40); d = 4 if i == 14 else 2
        if i == 15: continue
        [b.n(choir, t, m, d, .7, 0, .75, 1.05) for m in V4[i]]; b.n(choir, t, near(c[1], 47), d, .75, 0, .8, 1.05); b.n(organ, t, near(c[1], 33) + (12 if near(c[1], 33) < 28 else 0), d, .9, 0, .62, 1.0); [b.n(organ, t, m, d, .5, 0, .35, 1.0) for m in V4[i]]
        [b.n(bones, t, m - 12 if m > 58 else m, d * .95, .65, 0, .6) for m in V4[i][:2]]; b.n(tuba, t, bs, d * .95, .75, 0, .6); b.n(basses, t, bs if bs >= 33 else bs + 12, d, .75, 0, .5, 1.02); b.n(celli, t, bs + 12 if bs < 43 else bs, d, .75, 0, .8, 1.02); [b.n(violas, t, m, d, .65, 0, .5, 1.02) for m in V4[i]]
        tm = 38 if 2 in c[0] else 45 if 9 in c[0] else 43; b.n(timpani, t, tm, 1, .85, .2, 1.1); b.n(timpani, t + 1, tm, 1, .45, .2, 1) if i % 2 else None
    for t in (64, 72, 80, 88, 92): b.n(cymbal, t, 60, 1, .85, .3, .85); b.n(bell, t, 50, 6, .8, -.3, .6)
    for t, m in ((80, 74), (81, 73), (82, 71), (83, 69), (84, 67), (85, 66), (86, 64), (87, 69), (88, 74), (90, 69), (92, 74), (93, 69), (94, 66)): b.n(bell, t, m, 3, .5, -.3, .42)
    [b.n(timpani, 92 + k * .25, 38, 1, .75 - .035 * k, .2, .9) for k in range(12)]
    # 96-116: small again. The recorder remembers how it started; one string holds on; the last note is a pluck.
    n5 = [(t + 97, m, d) for t, m, d in tune("D5:1 D5:.75 E5:.25 F#5:1 A5:1 | G5:.75 F#5:.25 E5:1 D5:1 r:.5 A4:.5 | F#5:1.5 E5:.5 D5:1 C#5:1 | D5:4")]; b.line(recorder, pick(n5, lambda t: t < 105), .42, -.1, .75, .95); b.line(musicbox, [(t, m + 12, d) for t, m, d in n5 if t >= 105], .5, -.1, 1.2, loose=.012)
    for t, c, d in ((97, 'D', 4), (101, 'G', 2), (103, 'D/F#', 2), (105, 'Bm', 1.5), (106.5, 'Em7', 1.5), (108, 'A7', 1), (109, 'D', 6)):
        v = voices([c], 60, 3)[0]; [b.n(violas, t, m, d, .3, .1, .5, 1.05, loose=.02) for m in v]; b.n(celli, t, near(chord(c)[1], 45), d, .36, .2, .6, 1.05); b.n(harp, t, near(chord(c)[1], 40), 3, .45, 0, 1.4)
    for k, m in enumerate((62, 66, 69, 74, 78, 81, 86)): b.n(harp, 110 + k * .16, m, 4, .4, -.3 + .1 * k, 1.3)
    b.n(violins, 109, 86, 5, .22, 0, .5, 1); end = 113.6; b.n(pizz, end, 38, 1, .85, .1, 2.0, loose=0); b.n(pizz, end, 62, 1, .8, -.1, 1.6, loose=0); b.n(kalimba, end, 86, 1, .5, .3, .8, loose=0)
    S = b.at(end) + 3.4; x = b.out('hall', .30)[:, :N(S)]; x = fade(x, .001, 1.5); return S, {'finale': ('finale', x, -16.5)}

SONGS = dict(theme=theme, den=den, title=title, storm=storm, giving=giving, credits=credits, finale=finale)
def job(k):
    t = time.time(); S, st = SONGS[k](); return k, S, st, time.time() - t
if __name__ == '__main__':
    want = sys.argv[1:] or list(SONGS); info = {}; p = os.path.join(BUILD, 'music.json')
    if os.path.exists(p): info = json.load(open(p))
    with Pool(min(7, len(want))) as pool:
        for k, S, st, dt in pool.imap_unordered(job, want):
            for name, (what, x, goal) in st.items():
                L = lufs(x[:, :N(S)]); x = limit(x * db(goal - L), .84); x = fade(x, .0005, .6 if k != 'finale' else .8); np.save(os.path.join(BUILD, name + '.npy'), x); save(os.path.join(OUT, name + '.ogg'), x, .06)
                info[name] = dict(body=S, what=what, lufs=round(lufs(x[:, :N(S)]), 1), peak=round(float(np.abs(x).max()), 2), kb=os.path.getsize(os.path.join(OUT, name + '.ogg')) // 1024); print(name, info[name], '%.0fs' % dt, flush=True)
    json.dump(info, open(p, 'w'), indent=1)
