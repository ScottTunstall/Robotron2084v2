"""Tiny hand-rolled UML-ish SVG helpers for the Robotron 2084 diagrams."""
from html import escape

FONT = "Segoe UI, Helvetica, Arial, sans-serif"
MONO = "Consolas, 'Cascadia Mono', Menlo, monospace"
LH = 15          # member line height
CHAR = 6.2       # approx width of an 11px monospace char
NAME_CHAR = 7.8  # approx width of a 13px bold char

THEMES = {
    "host":     ("#dbe8fb", "#f5f9ff", "#3c6db0"),
    "states":   ("#dbe8fb", "#f5f9ff", "#3c6db0"),
    "session":  ("#e3e0f8", "#f8f7ff", "#5b4ba0"),
    "events":   ("#f3dcf5", "#fdf6fe", "#8e44ad"),
    "level":    ("#d6efdb", "#f3fbf4", "#2f7d40"),
    "spawn":    ("#e4f2c9", "#f9fcf1", "#5f8a1c"),
    "entities": ("#fde6c4", "#fffaf1", "#b06a10"),
    "audio":    ("#ffe0d6", "#fff7f4", "#c0502b"),
    "input":    ("#d4f0f2", "#f2fbfc", "#1c7f89"),
    "graphics": ("#fbdbe4", "#fff5f8", "#b03060"),
    "persist":  ("#e6eaed", "#f7f9fa", "#4f6470"),
    "core":     ("#eeeeee", "#fafafa", "#666666"),
    "external": ("#f0f0f0", "#ffffff", "#777777"),
}


class Box:
    def __init__(self, x, y, w, h):
        self.x, self.y, self.w, self.h = x, y, w, h

    @property
    def r(self): return self.x + self.w

    @property
    def b(self): return self.y + self.h

    def top(self, f=0.5): return (self.x + self.w * f, self.y)
    def bottom(self, f=0.5): return (self.x + self.w * f, self.b)
    def left(self, f=0.5): return (self.x, self.y + self.h * f)
    def right(self, f=0.5): return (self.r, self.y + self.h * f)


class Svg:
    def __init__(self, width, height, title, desc):
        self.w, self.h = width, height
        self.back, self.mid, self.front = [], [], []
        self.title, self.desc = title, desc

    # ---------- structure ----------
    def frame(self, x, y, w, h, label, theme, sub=None):
        head, body, stroke = THEMES[theme]
        tw = max(120, len(label) * 8 + 24)
        self.back.append(
            f'<g class="package"><path d="M{x},{y+24} L{x},{y+4} Q{x},{y} {x+4},{y} L{x+tw-4},{y} '
            f'Q{x+tw},{y} {x+tw},{y+4} L{x+tw},{y+24}" fill="{head}" stroke="{stroke}" stroke-width="1.2"/>'
            f'<rect x="{x}" y="{y+24}" width="{w}" height="{h-24}" rx="6" fill="{body}" fill-opacity="0.55" '
            f'stroke="{stroke}" stroke-width="1.2"/>'
            f'<text x="{x+10}" y="{y+17}" font-family="{FONT}" font-size="13" font-weight="700" fill="{stroke}">{escape(label)}</text>')
        if sub:
            self.back.append(f'<text x="{x+tw+10}" y="{y+17}" font-family="{FONT}" font-size="11.5" font-style="italic" '
                             f'fill="{stroke}">{escape(sub)}</text>')
        self.back.append('</g>')
        return Box(x, y + 24, w, h - 24)

    def cls(self, x, y, name, theme, stereo=None, fields=(), methods=(), w=None, italic=False, note=None, qual=None):
        head, body, stroke = THEMES[theme]
        head_h = (40 if stereo else 26) + (13 if qual else 0)
        lines = list(fields) + list(methods)
        need_w = max([len(name) * NAME_CHAR + 24, len(stereo or '') * 6.2 + 24] +
                     [len(s) * CHAR + 20 for s in lines] + [len(note or '') * 5.9 + 20, len(qual or '') * 5.7 + 24])
        w = max(w or 0, int(need_w))
        h = head_h
        if fields: h += len(fields) * LH + 10
        if methods: h += len(methods) * LH + 10
        if note: h += LH + 6
        if not fields and not methods and not note: h += 4
        out = [f'<g class="type"><rect x="{x}" y="{y}" width="{w}" height="{h}" rx="3" fill="{body}" stroke="{stroke}" stroke-width="1.3"/>',
               f'<path d="M{x+3},{y} L{x+w-3},{y} Q{x+w},{y} {x+w},{y+3} L{x+w},{y+head_h} L{x},{y+head_h} L{x},{y+3} Q{x},{y} {x+3},{y} Z" fill="{head}" stroke="{stroke}" stroke-width="1.3"/>']
        ty = y + 17
        if qual:
            out.append(f'<text x="{x+w/2}" y="{ty-3}" text-anchor="middle" font-family="{FONT}" font-size="10" font-style="italic" fill="#777">{escape(qual)}</text>')
            ty += 13
        if stereo:
            out.append(f'<text x="{x+w/2}" y="{ty-1}" text-anchor="middle" font-family="{FONT}" font-size="10.5" fill="{stroke}">{escape(stereo)}</text>')
            ty += 15
        style = ' font-style="italic"' if italic else ''
        out.append(f'<text x="{x+w/2}" y="{ty+1}" text-anchor="middle" font-family="{FONT}" font-size="13" font-weight="700"{style} fill="#1d1d1d">{escape(name)}</text>')
        cy = y + head_h
        for section in (fields, methods):
            if not section: continue
            if cy != y + head_h:
                out.append(f'<line x1="{x}" y1="{cy}" x2="{x+w}" y2="{cy}" stroke="{stroke}" stroke-width="0.9"/>')
            cy += 5
            for s in section:
                cy += LH
                out.append(f'<text x="{x+9}" y="{cy-3}" font-family="{MONO}" font-size="11" fill="#2a2a2a" xml:space="preserve">{escape(s)}</text>')
            cy += 5
        if note:
            out.append(f'<line x1="{x}" y1="{cy}" x2="{x+w}" y2="{cy}" stroke="{stroke}" stroke-width="0.6" stroke-dasharray="3 3"/>')
            cy += LH + 3
            out.append(f'<text x="{x+9}" y="{cy-3}" font-family="{FONT}" font-size="10.5" font-style="italic" fill="#555">{escape(note)}</text>')
        out.append('</g>')
        self.mid.extend(out)
        return Box(x, y, w, h)

    def comp(self, x, y, w, h, name, theme, lines=(), stereo="«component»", dashed=False, icon=True):
        """UML component: box with the two-tab component icon."""
        head, body, stroke = THEMES[theme]
        dash = ' stroke-dasharray="7 4"' if dashed else ''
        out = [f'<g class="component"><rect x="{x}" y="{y}" width="{w}" height="{h}" rx="6" fill="{body}" stroke="{stroke}" stroke-width="1.5"{dash}/>',
               f'<rect x="{x}" y="{y}" width="{w}" height="40" rx="6" fill="{head}" stroke="{stroke}" stroke-width="1.5"{dash}/>',
               f'<rect x="{x}" y="{y+30}" width="{w}" height="10" fill="{head}"/>',
               f'<line x1="{x}" y1="{y+40}" x2="{x+w}" y2="{y+40}" stroke="{stroke}" stroke-width="1.2"/>']
        ix, iy = x + w - 26, y + 8
        if icon:
          out.append(f'<rect x="{ix}" y="{iy}" width="16" height="20" fill="#fff" stroke="{stroke}" stroke-width="1.1"/>'
                   f'<rect x="{ix-4}" y="{iy+4}" width="8" height="4" fill="#fff" stroke="{stroke}" stroke-width="1.1"/>'
                   f'<rect x="{ix-4}" y="{iy+12}" width="8" height="4" fill="#fff" stroke="{stroke}" stroke-width="1.1"/>')
        out.append(f'<text x="{x+12}" y="{y+15}" font-family="{FONT}" font-size="10.5" fill="{stroke}">{escape(stereo)}</text>')
        room = w - (48 if icon else 24)
        size = min(14.0, round(room / (len(name) * 0.6), 1))
        out.append(f'<text x="{x+12}" y="{y+32}" font-family="{FONT}" font-size="{size}" font-weight="700" fill="#1d1d1d">{escape(name)}</text>')
        cy = y + 40
        for s in lines:
            cy += 16
            mono = s.startswith('`')
            s = s.strip('`')
            fam, size = (MONO, 11) if mono else (FONT, 11.5)
            out.append(f'<text x="{x+12}" y="{cy}" font-family="{fam}" font-size="{size}" fill="#2a2a2a" xml:space="preserve">{escape(s)}</text>')
        out.append('</g>')
        self.mid.extend(out)
        return Box(x, y, w, h)

    def note(self, x, y, w, lines, size=11.5, bold_first=False):
        h = len(lines) * 16 + 14
        out = [f'<g class="note"><path d="M{x},{y} L{x+w-12},{y} L{x+w},{y+12} L{x+w},{y+h} L{x},{y+h} Z" fill="#fff8d6" stroke="#b59a2a" stroke-width="1"/>',
               f'<path d="M{x+w-12},{y} L{x+w-12},{y+12} L{x+w},{y+12}" fill="none" stroke="#b59a2a" stroke-width="1"/>']
        cy = y + 6
        for i, s in enumerate(lines):
            cy += 16
            weight = ' font-weight="700"' if bold_first and i == 0 else ''
            out.append(f'<text x="{x+10}" y="{cy-2}" font-family="{FONT}" font-size="{size}"{weight} fill="#4a3d00" xml:space="preserve">{escape(s)}</text>')
        out.append('</g>')
        self.mid.extend(out)
        return Box(x, y, w, h)

    def text(self, x, y, s, size=12, weight="400", fill="#333", anchor="start", italic=False, family=None):
        st = ' font-style="italic"' if italic else ''
        self.front.append(f'<text x="{x}" y="{y}" text-anchor="{anchor}" font-family="{family or FONT}" font-size="{size}" '
                          f'font-weight="{weight}"{st} fill="{fill}">{escape(s)}</text>')

    # ---------- relationships ----------
    def rel(self, pts, kind="assoc", label=None, at=None, color="#444", anchor="middle", lo=(0, -5)):
        dashed = kind in ("realize", "dep")
        end = {"inherit": "tri", "realize": "tri", "assoc": "open", "dep": "open",
               "compose": "open", "aggregate": "open", "line": None}[kind]
        start = {"compose": "diamondFilled", "aggregate": "diamond"}.get(kind)
        d = "M" + " L".join(f"{px:.1f},{py:.1f}" for px, py in pts)
        attrs = f'fill="none" stroke="{color}" stroke-width="1.3"'
        if dashed: attrs += ' stroke-dasharray="6 4"'
        if end: attrs += f' marker-end="url(#{end})"'
        if start: attrs += f' marker-start="url(#{start})"'
        self.front.insert(0, f'<path d="{d}" {attrs}/>')
        if label:
            if at is None:
                (ax, ay), (bx, by) = pts[len(pts) // 2 - 1], pts[len(pts) // 2]
                at = ((ax + bx) / 2 + lo[0], (ay + by) / 2 + lo[1])
            self.front.append(f'<text x="{at[0]:.1f}" y="{at[1]:.1f}" text-anchor="{anchor}" font-family="{FONT}" font-size="11" '
                              f'font-style="italic" fill="#333" stroke="#fff" stroke-width="3.5" stroke-linejoin="round" '
                              f'paint-order="stroke">{escape(label)}</text>')

    # ---------- output ----------
    def render(self):
        defs = '''<defs>
  <marker id="tri" viewBox="0 0 14 14" refX="13" refY="7" markerWidth="14" markerHeight="14" markerUnits="userSpaceOnUse" orient="auto">
    <path d="M1,1 L13,7 L1,13 Z" fill="#fff" stroke="#444" stroke-width="1.2"/></marker>
  <marker id="open" viewBox="0 0 12 12" refX="11" refY="6" markerWidth="11" markerHeight="11" markerUnits="userSpaceOnUse" orient="auto">
    <path d="M1,1 L11,6 L1,11" fill="none" stroke="#444" stroke-width="1.4"/></marker>
  <marker id="diamondFilled" viewBox="0 0 18 10" refX="1" refY="5" markerWidth="18" markerHeight="10" markerUnits="userSpaceOnUse" orient="auto">
    <path d="M1,5 L9,1 L17,5 L9,9 Z" fill="#444" stroke="#444" stroke-width="1"/></marker>
  <marker id="diamond" viewBox="0 0 18 10" refX="1" refY="5" markerWidth="18" markerHeight="10" markerUnits="userSpaceOnUse" orient="auto">
    <path d="M1,5 L9,1 L17,5 L9,9 Z" fill="#fff" stroke="#444" stroke-width="1"/></marker>
</defs>'''
        body = "\n".join(self.back + self.mid + self.front)
        return (f'<?xml version="1.0" encoding="UTF-8"?>\n'
                f'<svg xmlns="http://www.w3.org/2000/svg" width="{self.w}" height="{self.h}" viewBox="0 0 {self.w} {self.h}">\n'
                f'<title>{escape(self.title)}</title>\n<desc>{escape(self.desc)}</desc>\n{defs}\n'
                f'<rect width="100%" height="100%" fill="#ffffff"/>\n{body}\n</svg>\n')
