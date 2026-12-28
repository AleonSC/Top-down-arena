"""Draws the game's icon: the V of Vector Sector as a neon ship, over the synthwave sun and grid. Needs node with Playwright's Chromium, and Pillow.

    python3 Tools/Icon/icon.py

Writes Assets/Editor/Icon/Icon.png and IconSmall.png (GameIcon.cs puts them into builds) and Tools/Icon/steam/ (what Steam asks for).
"""
import os, subprocess, tempfile
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(os.path.dirname(HERE))
S = 1024
HOR = 640  # the horizon


def sun():
    out = [f'<circle cx="512" cy="430" r="292" fill="#ff3d9a" opacity=".55" filter="url(#wide)"/><g clip-path="url(#sunclip)"><circle cx="512" cy="430" r="280" fill="url(#sun)"/></g>']
    return "".join(out)


def sunclip():
    y, out = 150, []
    for gap_at, gap in ((468, 9), (512, 13), (556, 18), (600, 24)):  # the dark bands across its lower half
        out.append(f'<rect x="200" y="{y}" width="624" height="{gap_at - y}"/>')
        y = gap_at + gap
    out.append(f'<rect x="200" y="{y}" width="624" height="{max(0, HOR - y)}"/>')
    return "".join(out)


def grid():
    out = []
    for i in range(-14, 15):
        out.append(f'M512 {HOR - 60}L{512 + i * 190} {S + 60}')
    y, step = HOR, 14.0
    while y < S:
        out.append(f'M0 {y:.1f}H{S}')
        y += step
        step *= 1.45
    return f'<path clip-path="url(#floor)" d="{"".join(out)}" stroke="#19e3ff" stroke-width="5" fill="none" opacity=".8"/>'


# The V: two swept wings meeting at the nose (bottom), a notch between them; each wing has a lit and a shaded face.
V = "M150 214 L338 214 L512 610 L686 214 L874 214 L512 880 Z"
V_BIG = "M96 150 L338 150 L512 560 L686 150 L928 150 L512 930 Z"
FACES = (("M150 214 L338 214 L512 610 L512 880 Z", "url(#lit)"), ("M874 214 L686 214 L512 610 L512 880 Z", "url(#shade)"))
FACES_BIG = (("M96 150 L338 150 L512 560 L512 930 Z", "url(#lit)"), ("M928 150 L686 150 L512 560 L512 930 Z", "url(#shade)"))


def svg(small):
    shape, faces = (V_BIG, FACES_BIG) if small else (V, FACES)
    ship = "".join(f'<path d="{d}" fill="{f}"/>' for d, f in faces)
    back = "" if small else sun() + f'<rect y="{HOR}" width="{S}" height="{S - HOR}" fill="url(#ground)"/>' + grid() + f'<rect y="{HOR - 4}" width="{S}" height="8" fill="#ff7ad1"/>'
    if small:
        back = '<circle cx="512" cy="470" r="400" fill="url(#sun)" opacity=".85"/>'
    glow = f'<path d="{shape}" fill="none" stroke="#19e3ff" stroke-width="46" stroke-linejoin="round" opacity=".9" filter="url(#wide)"/>'
    core = "" if small else '<path d="M244 214 L512 758 L780 214" fill="none" stroke="#e9fdff" stroke-width="9" stroke-linejoin="round" opacity=".85"/><circle cx="512" cy="300" r="58" fill="#ffd75a" opacity=".6" filter="url(#mid)"/><path d="M512 238 L566 300 L512 362 L458 300 Z" fill="#fff3c4" stroke="#241046" stroke-width="12"/>'
    r = 200 if not small else 150
    return f'''<svg xmlns="http://www.w3.org/2000/svg" width="{S}" height="{S}" viewBox="0 0 {S} {S}"><defs>
<clipPath id="tile"><rect x="16" y="16" width="992" height="992" rx="{r}"/></clipPath><clipPath id="floor"><rect y="{HOR}" width="{S}" height="{S - HOR}"/></clipPath><clipPath id="sunclip">{sunclip()}</clipPath>
<linearGradient id="sky" x2="0" y2="1"><stop offset="0" stop-color="#0d0628"/><stop offset=".6" stop-color="#3a1170"/><stop offset="1" stop-color="#5b1a86"/></linearGradient>
<linearGradient id="ground" x2="0" y2="1"><stop offset="0" stop-color="#2a0c5a"/><stop offset="1" stop-color="#0a0420"/></linearGradient>
<linearGradient id="sun" x2="0" y2="1"><stop offset="0" stop-color="#ffd75a"/><stop offset=".5" stop-color="#ff7a59"/><stop offset="1" stop-color="#ff2e93"/></linearGradient>
<linearGradient id="lit" x2="0" y2="1"><stop offset="0" stop-color="#8ff6ff"/><stop offset="1" stop-color="#12a8e8"/></linearGradient>
<linearGradient id="shade" x2="0" y2="1"><stop offset="0" stop-color="#1fb6ee"/><stop offset="1" stop-color="#1a49b8"/></linearGradient>
<filter id="wide" x="-40%" y="-40%" width="180%" height="180%"><feGaussianBlur stdDeviation="26"/></filter><filter id="mid" x="-80%" y="-80%" width="260%" height="260%"><feGaussianBlur stdDeviation="16"/></filter></defs>
<g clip-path="url(#tile)"><rect width="{S}" height="{S}" fill="url(#sky)"/>{back}{glow}
<path d="{shape}" fill="#120730" stroke="#120730" stroke-width="{44 if small else 30}" stroke-linejoin="round"/>{ship}{core}</g>
<rect x="24" y="24" width="976" height="976" rx="{r - 8}" fill="none" stroke="#19e3ff" stroke-width="{30 if small else 14}"/></svg>'''


def draw(small):
    with tempfile.TemporaryDirectory() as d:
        page, png, js = (os.path.join(d, n) for n in ("p.html", "p.png", "p.js"))
        open(page, "w").write('<body style="margin:0;background:transparent">' + svg(small))
        open(js, "w").write("const {chromium}=require('playwright');(async()=>{const b=await chromium.launch();const p=await b.newPage({viewport:{width:1024,height:1024}});"
                            "await p.goto('file://'+process.argv[2]);await p.screenshot({path:process.argv[3],omitBackground:true});await b.close()})()")
        subprocess.run(["node", js, page, png], check=True)
        return Image.open(png).convert("RGBA")


big, small = draw(False), draw(True)
unity, steam = os.path.join(ROOT, "Assets/Editor/Icon"), os.path.join(HERE, "steam")
os.makedirs(unity, exist_ok=True)
os.makedirs(steam, exist_ok=True)
big.save(os.path.join(unity, "Icon.png"))
small.resize((48, 48), Image.LANCZOS).save(os.path.join(unity, "IconSmall.png"))
big.resize((512, 512), Image.LANCZOS).save(os.path.join(steam, "icon.png"))
flat = Image.new("RGB", big.size, "#0d0628")
flat.paste(big, mask=big)
flat.resize((184, 184), Image.LANCZOS).save(os.path.join(steam, "community_icon_184.jpg"), quality=95)
sizes = (256, 128, 64, 48, 32, 24, 16)
frames = [(big if n > 48 else small).resize((n, n), Image.LANCZOS) for n in sizes]
frames[0].save(os.path.join(steam, "icon.ico"), sizes=[(n, n) for n in sizes], append_images=frames[1:])
