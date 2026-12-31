"""Fiches hors jeu du premier soir. Dessins originaux, sans images du moteur."""

import argparse
import json
from html import escape
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
RULES = json.loads((ROOT / "Content/equilibre.json").read_text(encoding="utf-8"))
BUILD = RULES["Buildings"]
COMMON = [("Hall", 28, 30), ("Store", 23, 32), ("Fire", 29, 32)]
TOWER = [("Tower", 31, 35), *(("Wall", x, 37) for x in range(26, 32))]
HOUSE = [("House", 32, 35), ("Gate", 29, 37)]
GUIDES = {"en": "first-night", "fr": "premier-soir"}
WHITE, GOLD, MINT = "#fff1ce", "#ffcb78", "#80f2d3"

# Une case du val occupe 24 unités. Le terrain commun est dessiné une seule fois.
ART = """
<defs>
  <radialGradient id="glow">
    <stop stop-color="#ffd768" stop-opacity=".7"/><stop offset="1" stop-color="#ef713d" stop-opacity="0"/>
  </radialGradient>
  <pattern id="grass" width="72" height="48" patternUnits="userSpaceOnUse">
    <rect width="72" height="48" fill="#275249"/>
    <path fill="#376854" d="M0 9h15v3h-4v3H0zM42 29h21v4H42zM22 4h5v5h-5z"/>
    <path fill="#153d3d" d="M27 29h4v5h4v-8h4v12H27zM52 8h7v4h-7zM7 42h9v3H7z"/>
    <path fill="#53845b" d="M30 31h3v5h-3zM34 26h3v8h-3zM14 11h4v4h-4z"/>
  </pattern>
  <pattern id="road" width="48" height="48" patternUnits="userSpaceOnUse">
    <rect width="48" height="48" fill="#926449"/>
    <path fill="#785041" d="M4 6h13v4H4zM24 30h7v3h-7zM38 39h8v3h-8z"/>
    <path fill="#b88558" d="M8 35h7v3H8zM23 13h16v3H23z"/>
  </pattern>
  <pattern id="grid" width="24" height="24" patternUnits="userSpaceOnUse">
    <path stroke="#fee5a3" stroke-opacity=".16" stroke-width="2" fill="none" d="M24 0H0v24"/>
  </pattern>
  <g id="pine">
    <path fill="#122035" d="M-6 3h12v-8h12v-9h-4v-7h-4v-4h3v-5H8v-7H4v-7h-8v7h-4v7h-5v5h3v4h-4v7h-4v9h12z"/>
    <path fill="#1f4341" d="M-2-40h4v6h4v7h3v2H5v5h4v5h5v6h-28v-6h5v-5h4v-5h-4v-2h3v-7h4z"/>
    <path fill="#378365" d="M-2-40h4v7h3v5H-6v-5h4zM-6-21h6v4h6v4h-18v-3h6z"/>
    <path fill="#84b362" d="M-2-40h3v6h-3zM-7-19h3v4h-3z"/>
    <path fill="#945d45" d="M-3-6h4v6h-4z"/>
  </g>
  <g id="Hall">
    <path fill="#14192c" d="M0 14h10V9h12V3h72v6h14v7h12v10h-8v22H8V26H0z"/>
    <path fill="#84564b" d="M12 25h96v19H12z"/>
    <path fill="#cf8952" d="M16 25h4v19h-4zM100 25h4v19h-4zM48 23h24v21H48z"/>
    <path fill="#452d3c" d="M16 11h80v5h13v6H7v-6h9zM54 29h12v17H54z"/>
    <path fill="#bf6650" d="M23 7h68v4H23zM10 16h46v4H10zM69 16h33v4H69z"/>
    <path fill="#ffc365" d="M27 29h10v10H27zM82 29h10v10H82z"/>
  </g>
  <g id="Store">
    <path fill="#0d2131" d="M6 3h60v5h6v20h-5v20H5V28H0V8h6z"/>
    <path fill="#c17844" d="M9 25h54v19H9z"/>
    <path fill="#6f4037" d="M15 25h42v19H15z"/>
    <path fill="#f0ad58" d="M10 8h52v6h5v9H5v-9h5zM18 34h11v9H18zM35 29h15v6H35zM35 37h16v6H35z"/>
    <path fill="#a9553a" d="M15 8h7v15h-7zM32 8h7v15h-7zM49 8h7v15h-7z"/>
  </g>
  <g id="Fire">
    <circle cx="12" cy="10" r="64" fill="url(#glow)"/>
    <path fill="#271f30" d="M-8 12h40v13H-8zM2-3h21v15H2z"/>
    <path fill="#a8a197" d="M-5 15h6v6h-6zM4 19h7v5H4zM14 19h7v5h-7zM23 15h6v6h-6z"/>
    <path fill="#fa6541" d="M-1 0h5v6h3V-5h4v-9h5v7h4v9h5v11h-5v4H4v-4h-5z"/>
    <path fill="#ffbb3f" d="M4 6h5V0h5v-6h2v12h5v9H4z"/>
    <path fill="#fff4ac" d="M9 8h4V4h3v5h2v7H9zM-2-5h3v4h-3zM23-11h4v4h-4z"/>
  </g>
  <g id="Tower">
    <path fill="#15162a" d="M3 0h5v5h32v-19h5v14h3v26h-4v22H4V26H0V0z"/>
    <path fill="#ef644b" d="M44-13h16v4h-5v4H44z"/>
    <path fill="#d58343" d="M4 9h40v13H4zM8 24h6v21H8zM34 24h6v21h-6z"/>
    <path fill="#874134" d="M4 14h40v4H4zM8 28h6v4H8zM34 28h6v4h-6z"/>
    <path fill="#ffca75" d="M4 7h40v4H4zM16 22h4v26h-4zM28 22h4v26h-4zM20 28h8v3h-8zM20 36h8v3h-8zM20 44h8v3h-8z"/>
  </g>
  <g id="Wall">
    <path fill="#271d30" d="M0 6h3V2h5v4h6V2h5v4h4v18H0z"/>
    <path fill="#dd8542" d="M3 6h6v15H3zM14 6h6v15h-6z"/>
    <path fill="#ffcb78" d="M3 5h6v4H3zM14 5h6v4h-6zM1 12h21v4H1z"/>
  </g>
  <g id="House">
    <path fill="#182032" d="M1 13h9V7h9V1h34v6h9v6h9v12h-6v23H7V25H1z"/>
    <path fill="#ffe398" d="M11 23h50v21H11z"/>
    <path fill="#8b3e39" d="M5 16h62v6H5zM13 10h46v6H13zM23 5h26v5H23zM28 28h16v18H28z"/>
    <path fill="#f77b4e" d="M18 10h39v4H18zM9 16h55v4H9zM23 5h26v3H23z"/>
    <path fill="#462938" d="M32 32h8v14h-8zM15 29h8v9h-8zM49 29h8v9h-8z"/>
  </g>
  <g id="Gate">
    <rect width="24" height="24" fill="#302039"/>
    <path fill="#eb9958" d="M2 2h5v20H2zM17 2h5v20h-5zM6 5h12v4H6z"/>
    <path fill="#ffdb83" d="M7 16h3v-3h4v-3h4v5h-3v3h-4v3H7zM1 2h6v4H1zM17 2h6v4h-6z"/>
  </g>
  <g id="raid">
    <path d="M0 0l20 20h-12v29H-8V20h-12Z" fill="#ff7454" stroke="#381d2e" stroke-width="4"/>
    <path d="M0 10l7 7h-14Z" fill="#ffe9a6"/>
  </g>
</defs>"""


def text(x, y, label, size=22, color=WHITE, *, title=False, anchor="middle", weight="bold"):
    font = "Georgia,serif" if title else "Arial,Helvetica,sans-serif"
    return (
        f'<text x="{x}" y="{y}" font-family="{font}" text-anchor="{anchor}" '
        f'font-size="{size}" font-weight="{weight}" fill="{color}">{escape(label)}</text>'
    )


def piece(kind, x, y):
    b = BUILD[kind]
    w, h = b["Width"], b["Height"]
    left = (x - (w - 1) // 2 - 21) * 24
    top = (y + 1 - h - 29) * 24
    assert 0 <= left <= 432 - w * 24
    assert 0 <= top <= 288 - h * 24
    return (
        f'<use xlink:href="#{kind}" x="{left}" y="{top}" '
        f'data-tile="{x + 64 * y}" data-kind="{kind}"/>'
    )


def marker(left, top, w, h):
    return f"""<g transform="translate({left} {top})">
<rect x="-3" y="-3" width="{w+6}" height="{h+6}" fill="#39bb96" fill-opacity=".24" stroke="#102337" stroke-width="5"/>
<rect x="-3" y="-3" width="{w+6}" height="{h+6}" fill="none" stroke="{MINT}" stroke-width="3"/>
</g>"""


def village(fr):
    field = [
        """<defs><g id="village">
<rect width="432" height="288" fill="url(#grass)"/>
<path d="M168 24h72v96h168v48H240v72h24v48h-72v-48h-24v-120H24V72h144z" fill="url(#road)"/>
<path d="M264 0v48h24V0z" fill="url(#road)"/>
<path fill="#235572" d="M408 0h24v288h-24z"/>
<path fill="#59a6a7" d="M408 0h4v288h-4zM416 44h12v3h-12zM412 114h8v3h-8zM420 193h9v3h-9zM416 248h11v3h-11z"/>
<rect width="432" height="288" fill="url(#grid)"/>
<path fill="#ffcd67" d="M41 226h4v4h-4zM62 234h4v4h-4zM359 78h4v4h-4zM350 85h4v4h-4zM317 252h4v4h-4z"/>
"""
    ]
    for x, y in [
        (40, 49),
        (92, 42),
        (363, 50),
        (385, 86),
        (384, 245),
        (348, 216),
        (384, 268),
        (322, 282),
        (35, 183),
        (104, 172),
        (22, 264),
        (81, 274),
    ]:
        field.append(f'<use xlink:href="#pine" x="{x}" y="{y}"/>')
    field.extend(piece(*p) for p in COMMON)
    field.extend(
        [
            '<path fill="#131e31" d="M204 118l14 14-14 14-14-14Z"/>',
            '<path fill="#fff2af" d="M204 123l9 9-9 9-9-9Z"/>',
            '<path fill="#162034" d="M117 120h61v9h12v6h-12v8h-61Z"/>',
            text(148, 138, "Toi" if fr else "You", 18),
            '<rect x="8" y="100" width="116" height="24" fill="#162034"/>',
            text(66, 118, "Réserve" if fr else "Storehouse", 17),
            '<rect x="228" y="69" width="70" height="28" fill="#412732"/>',
            text(263, 90, "Feu" if fr else "Fire", 20, GOLD),
            "</g></defs>",
        ]
    )
    return "\n".join(field)


def guide(lang):
    fr = lang == "fr"
    name = "Plans du premier soir" if fr else "First night plans"
    title = "The Last Settlement · " + name
    before = "Jour 1 près du feu" if fr else "Day 1 by the fire"
    paths = [
        (
            TOWER,
            "Tour et six palissades" if fr else "Tower and six palisades",
            "Quand Rémi a terminé la tour," if fr else "Once Rémi finishes the tower,",
            "affecte Silas à la garde." if fr else "post Silas there as a guard.",
        ),
        (
            HOUSE,
            "Maison et porte" if fr else "House and gate",
            "Au sud, retrouve Maël au chariot." if fr else "Find Maël at the southern wagon.",
            "Ramène-le au feu." if fr else "Escort him back to the fire.",
        ),
    ]
    page = [
        '<svg xmlns="http://www.w3.org/2000/svg" xmlns:xlink="http://www.w3.org/1999/xlink" '
        f'width="960" height="650" viewBox="0 0 960 650" xml:lang="{lang}" role="img" aria-labelledby="title desc">',
        f'<title id="title">{title}</title>',
        "<desc>" + escape(before + ". " + " ".join(f"{a}. {b} {c}" for _, a, b, c in paths)) + "</desc>",
        ART.strip(),
        village(fr),
        '<rect width="960" height="650" fill="#10192c"/>',
        '<path d="M0 97h960v2H0zM0 549h960v2H0zM479 114h2v413h-2Z" fill="#42506b"/>',
        '<path fill="#f9bd69" d="M24 97h112v3H24zM824 97h112v3H824zM474 98l6-6 6 6-6 6Z"/>',
        text(28, 32, "THE LAST SETTLEMENT", 17, GOLD, anchor="start"),
        text(26, 73, name, 38, title=True, anchor="start"),
        text(710, 34, before, 22),
        text(608, 73, "C  →  H", 26, MINT),
        text(807, 73, "Xbox   RB  →  Y", 23, MINT),
    ]
    for i, (buildings, heading, first, second) in enumerate(paths):
        cost, stone = (sum(BUILD[k][res] for k, _, _ in buildings) for res in ("Wood", "Stone"))
        materials = f"{cost} bois   ·   {stone} pierres" if fr else f"{cost} wood   ·   {stone} stone"
        page.extend(
            [
                f'<g transform="translate({24+480*i} 0)">',
                text(216, 134, heading, 28, GOLD, title=True),
                text(216, 163, materials, 22),
                f'<g id="{"house" if i else "tower"}" transform="translate(0 180)" shape-rendering="crispEdges" data-wood="{cost}" data-stone="{stone}">',
                '<use xlink:href="#village"/>',
                marker(240, 120, 72 if i else 48, 48),
                marker(192 if i else 120, 192, 24 if i else 144, 24),
                *(piece(*p) for p in buildings),
                '<use xlink:href="#raid" x="204" y="225"/>',
                '<rect x="232" y="244" width="84" height="27" fill="#341f2c"/>',
                text(274, 264, "Assaut" if fr else "Raid", 19, "#ffa477"),
                '<rect width="432" height="288" fill="none" stroke="#69857f" stroke-width="2"/>',
                "</g>",
                text(216, 498, first, 22),
                text(216, 526, second, 22, MINT),
                "</g>",
            ]
        )
    notes = [
        ("Confirmer un site", "Frapper", "Parer au bon moment")
        if fr
        else ("Confirm one site", "Swing", "Parry just before a hit"),
        ("X   /   Xbox B", "Z   /   Xbox A", "A   /   Xbox X"),
    ]
    for x, label, key in zip((165, 480, 795), *notes):
        page.extend([text(x, 589, label, 21), text(x, 623, key, 24, GOLD)])
    page.append("</svg>")
    return "\n".join(page) + "\n"


if __name__ == "__main__":
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument(
        "--check",
        action="store_true",
        help="Vérifier les deux fiches sans les réécrire.",
    )
    check = cli.parse_args().check
    for language, filename in GUIDES.items():
        src = guide(language).encode()
        out = ROOT / "Guides" / (filename + ".svg")
        if check:
            if src != out.read_bytes():
                raise SystemExit(f"Fiche à actualiser : {out.name}")
        else:
            out.parent.mkdir(exist_ok=True)
            out.write_bytes(src)
        print(out.name, len(src))
