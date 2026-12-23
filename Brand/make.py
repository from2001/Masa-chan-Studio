"""Draws the still pictures of the mark, from the same formula as the opening.

    python Brand/make.py        writes the .svg and .png files next to it (needs Pillow)

The mark is seen here as it stands in the room while the name is read: from 2.4 m, turned by seven degrees, so that the way
it went is visible inside the circle. Keep the numbers equal to those in Unity/Runtime/StudioMark.cs.
"""
import math
import re
from pathlib import Path

from PIL import Image, ImageDraw

HERE = Path(__file__).resolve().parent
PHI = (1 + math.sqrt(5)) / 2
STAGES, LAYERS, POINTS = 24, 48, 360
WIDTH, HEIGHT, GAP, FAR = 0.88, 0.19, 0.030, 0.030 * 23
EYE, YAW = (0.0, 0.02, -2.4), math.radians(-7.05)


def grown(stage):
    return (stage - 1) / (STAGES - 1)


def s_of(stage):
    """s in the formula: 0, 1, 0."""
    x = grown(stage)
    return math.sin(x / 0.625 * math.pi / 2) if x < 0.625 else max(0.0, math.cos((x - 0.625) / 0.375 * math.pi / 2))


def line(stage):
    """p = z + s*z^2/phi, in the middle and at the size it has at this stage."""
    z = [complex(math.cos(a), math.sin(a)) for a in (2 * math.pi * i / POINTS for i in range(POINTS))]
    p = [c + s_of(stage) * c * c / PHI for c in z]
    left, right = min(c.real for c in p), max(c.real for c in p)
    low, high = min(c.imag for c in p), max(c.imag for c in p)
    zoom = (0.66 + 0.14 * grown(stage)) / max(right - left, high - low)
    return [(c - complex(left + right, low + high) / 2) * zoom for c in p]


def seen(c, depth):
    """From the plane of the drawing to the eye: x, y and how many units one metre is there."""
    x, z = c.real * WIDTH, depth - 0.18
    x, z = math.cos(YAW) * x + math.sin(YAW) * z, math.cos(YAW) * z - math.sin(YAW) * x + 0.18
    scale = 2.4 / (z - EYE[2])
    return x * scale, (c.imag * WIDTH + HEIGHT - EYE[1]) * scale + EYE[1], scale


def strokes():
    """[(points, width, opacity)] in metres at the distance of the mark, from the back to the front."""
    out = []
    for layer in range(LAYERS + 1):
        stage = 1 + layer * (STAGES - 1) / LAYERS
        depth = (STAGES - stage) * GAP
        far = depth / FAR
        points = [seen(c, depth) for c in line(stage)]
        front = layer == LAYERS
        width = 0.017 if front else (0.0030 + (0.0016 - 0.0030) * far) * points[0][2]
        out.append(([p[:2] for p in points], width, 1.0 if front else 0.50 * math.exp(-far * 1.2)))
    return out


def letters(text, width):
    """The name in the typeface of the opening: the lines and arcs are read from Unity/Runtime/TitleType.cs."""
    source = (HERE.parent / "Unity/Runtime/TitleType.cs").read_text(encoding="utf-8")
    number = lambda t: [float(v.strip().rstrip("f")) for v in t.split(",")]
    glyphs = {}
    for c, left, right, body in re.findall(r"\['(.)'\] = Make\(Side\.(\w+), Side\.(\w+), (.*)\),\n", source):
        parts = []
        for kind, values in re.findall(r"([LC])\(([^)]*)\)", body):
            v = number(values)
            if kind == "L":
                parts.append([(v[0], v[1]), (v[2], v[3])])
            else:
                parts.append([(v[0] + v[2] * math.cos(math.radians(v[3] + v[4] * i / 48)), v[1] + v[2] * math.sin(math.radians(v[3] + v[4] * i / 48))) for i in range(49)])
        glyphs[c] = (left, right, parts)
    half = float(re.search(r"HalfWeight = ([\d.]+)f", source)[1])
    space = {"Straight": 0.095, "Round": 0.070, "Open": 0.045}
    x, last, out = 0.0, None, []
    for c in text:
        if c == " ":
            x += 0.27
            continue
        left, right, parts = glyphs[c]
        if last:
            x += space[last] + space[left] + 2 * half
        low, high = min(p[0] for q in parts for p in q), max(p[0] for q in parts for p in q)
        out += [[(p[0] - low + x, p[1]) for p in q] for q in parts]
        x += high - low
        last = right
    unit = width / x
    return [([((p[0] - x / 2) * unit, p[1] * unit - 0.38) for p in q], 2 * half * unit, 1.0) for q in out]


def save(name, parts, colour):
    margin = 0.06
    xs = [p[0] for q, w, _ in parts for p in q]
    ys = [p[1] for q, w, _ in parts for p in q]
    left, right, low, high = min(xs) - margin, max(xs) + margin, min(ys) - margin, max(ys) + margin
    unit = 1000                                     # millimetres
    svg = [f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {(right - left) * unit:.0f} {(high - low) * unit:.0f}" fill="none" stroke="{colour}" stroke-linecap="round" stroke-linejoin="round">']
    for q, w, a in parts:
        closed = len(q) == POINTS
        d = "M" + "L".join(f"{(x - left) * unit:.1f} {(high - y) * unit:.1f}" for x, y in q) + ("Z" if closed else "")
        svg.append(f'<path d="{d}" stroke-width="{w * unit:.2f}"' + (f' stroke-opacity="{a:.3f}"' if a < 1 else "") + "/>")
    (HERE / f"{name}.svg").write_text("\n".join(svg) + "\n</svg>\n", encoding="utf-8", newline="\n")

    size, smooth = 2048, 3
    k = size * smooth / max(right - left, high - low)
    shape = (round((right - left) * k), round((high - low) * k))
    alpha = Image.new("L", shape, 0)
    for q, w, a in parts:                           # over: 1 - (1 - a)(1 - b)
        layer = Image.new("L", shape, 0)
        draw = ImageDraw.Draw(layer)
        points = [((x - left) * k, (high - y) * k) for x, y in q]
        if len(q) == POINTS:
            points.append(points[0])
        r = max(w * k, 1) / 2
        draw.line(points, fill=round(255 * a), width=max(1, round(2 * r)))
        for x, y in (points if r > 4 else []):
            draw.ellipse((x - r, y - r, x + r, y + r), fill=round(255 * a))
        inverse = layer.point(lambda v: 255 - v)
        alpha = Image.composite(alpha, Image.new("L", shape, 255), inverse)
    image = Image.new("RGBA", shape, colour)
    image.putalpha(alpha)
    image.resize((shape[0] // smooth, shape[1] // smooth), Image.LANCZOS).save(HERE / f"{name}.png", optimize=True)


if __name__ == "__main__":
    mark = strokes()
    for colour, name in (("#ffffff", "white"), ("#111111", "black")):
        save(f"mark-{name}", mark, colour)
        save(f"mark-and-name-{name}", mark + letters("Masa-chan Studio", 1.16), colour)
