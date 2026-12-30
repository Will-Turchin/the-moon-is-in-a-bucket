"""Trace the title at the HUD's Alegreya weight. Run with Python, Pillow and numpy.

One cap height is 10000 units. Store only the planar triangles and ordered
outlines. TrailerTitle casts each outline in gold and adds the shoulder and back.
"""
from pathlib import Path
import struct
import numpy as np
from PIL import ImageFont

here = Path(__file__).resolve().parent
dest = here.parent / "MoonBucket/Assets/Resources/Grove/title.bytes"
em = 4096
font = ImageFont.truetype(str(here/"Alegreya.ttf"), em)
font.set_variation_by_axes([680])
cap = em * .64


def simplify(p):
    # Douglas-Peucker with a tolerance of less than 1/3 pixel at 4K.
    if len(p) <= 2:
        return p
    d = p[-1]-p[0]
    errors = abs((p-p[0]) @ np.array([-d[1], d[0]]))
    k = errors.argmax()
    if errors[k] <= np.linalg.norm(d)*1.16:
        return p[[0, -1]]
    return np.vstack((simplify(p[:k+1])[:-1], simplify(p[k:])))


def contours(letter):
    mask, (_, top) = font.getmask2(letter, mode="L", anchor="ls")
    a = np.pad(np.asarray(mask, dtype=np.uint8).reshape(mask.size[::-1]) >= 128, 1)
    # Walk the ink boundary with the ink on the left, including counters.
    edges = {}
    for y, x in zip(*np.nonzero(a[:, :-1] != a[:, 1:])):
        p, q = (x, -y), (x, 1-y)
        if a[y, x+1]:
            p, q = q, p
        edges[p] = q
    for y, x in zip(*np.nonzero(a[:-1, :] != a[1:, :])):
        p, q = (x-1, -y), (x, -y)
        if a[y+1, x]:
            p, q = q, p
        edges[p] = q
    result = []
    while edges:
        first = next(iter(edges))
        loop = [first]
        while True:
            nxt = edges.pop(loop[-1])
            loop.append(nxt)
            if nxt == first:
                break
        pts = np.array(loop, dtype=float)
        k = np.sum((pts-pts[0])**2, axis=1).argmax()
        result.append(np.vstack((simplify(pts[:k+1])[:-1], simplify(pts[k:])[:-1])))
    return [np.rint((p-[mask.size[0]/2, top+cap/2])*10000/cap).astype(int).tolist() for p in result]


def strips(loops):
    # Even/odd fill between consecutive vertex heights. Keep the side
    # intersections in floating point so a shoulder and face meet exactly.
    levels = sorted({y for p in loops for x, y in p})
    edges = [sorted((a, b), key=lambda q: q[1]) for p in loops for a, b in zip(p, p[1:]+p[:1])]
    for lo, hi in zip(levels, levels[1:]):
        ends = []
        for (x, y), (u, v) in edges:
            if y <= lo and hi <= v:
                dx = (u-x)/(v-y)
                ends.append((x+dx*(lo-y), x+dx*(hi-y)))
        assert len(ends) % 2 == 0
        ends.sort(key=sum)
        for (a, b), (c, d) in zip(ends[::2], ends[1::2]):
            yield a, c, b, d, lo, hi


with dest.open('wb') as out:
    for ch in sorted(set('THEMOONISINABUCKET')):
        paths = contours(ch)
        faces = list(strips(paths))
        width = max(x for p in paths for x,y in p)*2
        print(ch, width, len(faces), [len(p) for p in paths])
        out.write(struct.pack('<cHHH', ch.encode(), width, len(faces), len(paths)))
        for f in faces:
            out.write(struct.pack('<ffffhh', *f))
        for p in paths:
            out.write(struct.pack('<H', len(p)))
            for pt in p:
                out.write(struct.pack('<hh', *pt))
