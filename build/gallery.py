# SPDX-License-Identifier: GPL-3.0-or-later
"""Pair only the two editors' selected, synthetic views in a standalone HTML file."""
from base64 import b64encode
from html import escape

VIEWS = [
    ('PlayerTab', 'Player'),
    ('PrimaryTab', 'Primary weapons'),
    ('SecondaryTab', 'Secondary weapons'),
    ('CountermeasureTab', 'Countermeasures'),
    ('InventoryTab', 'Inventory'),
    ('LockedInventory', 'Inventory restrictions'),
    ('GuideBotTab', 'Guide-Bot'),
    ('ReviewTab', 'Review'),
    ('ManageSaves', 'Manage save games'),
    ('WeaponModTab', 'Weapon mod'),
    ('EditShip', 'Edit ship'),
    ('EditPyro', 'Pyro-GL settings'),
    ('ManageMods', 'Manage mods'),
    ('HelpTab', 'Help'),
]
WPF_DIALOGS = {'EditShip': 'en-100-SalvoDialog', 'EditPyro': 'en-100-SalvoDialog-Pyro'}

STYLE = """
* { box-sizing: border-box }
body { margin: auto; max-width: 1800px; padding: 2em 3%; color: #e8f1f8; background: #101923;
       font: 1rem/1.5 system-ui, sans-serif }
a, small { color: #86d6ef }
h1, h2 { line-height: 1.15; margin: .4em 0 }
nav { margin-bottom: 1em; display: flex; flex-wrap: wrap; gap: .5em 1.3em }
section { margin-top: 2em; padding: 1em 0; border-top: 1px solid #465360 }
section > a { float: right }
div { display: grid; gap: 1.4em; grid-template-columns: repeat(auto-fit, minmax(min(100%, 440px), 1fr)) }
figure { margin: 0; min-width: 0 }
figcaption { margin: .6em 0; color: #b7c9dc }
img { display: block; max-width: 100%; margin: auto }
#full:checked ~ section div { grid-template-columns: 1fr }
#full:checked ~ section figure { overflow-x: auto }
#full:checked ~ section img { max-width: none }
"""


def selected_images(edition, folder):
    images = {}
    for key, _ in VIEWS:
        stem = 'gallery-' + key
        if edition == 'win10':
            stem = WPF_DIALOGS.get(key, stem)
        path = folder / (stem + '.png')
        image = path.read_bytes()
        if not image.startswith(bytes.fromhex('89504e470d0a1a0a')) or not image.endswith(bytes.fromhex('49454e44ae426082')):
            raise ValueError(f'Invalid gallery image: {path}')
        images[key] = image
    return images


def gallery(stage, tag, commit):
    title = f'Descent 3 Savegame Editor {escape(tag)}'
    parts = [f"""<!doctype html>
<html lang="en"><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">
<title>{title} · Screenshot gallery</title><style>{STYLE}</style>
<body id="top"><small>SCREENSHOT GALLERY &nbsp; / &nbsp; {escape(commit[:12])}</small>
<h1>{title}</h1>
<p>Both editors use synthetic game data. Each pair shows the same feature.</p><nav>"""]
    for key, label in VIEWS:
        parts.append(f'<a href="#{key}">{label}</a>')
    parts.append('</nav><input type="checkbox" id="full"><label for="full"> Show full-size images</label>')
    for number, (key, label) in enumerate(VIEWS, 1):
        parts.append(f'<section id="{key}"><a href="#top">Back to top</a><h2>{number:02} · {label}</h2><div>')
        for edition, caption in (('win98', 'Windows 98'), ('win10', 'Windows 10/11')):
            path = stage / edition / 'screenshots' / (key + '.png')
            data = b64encode(path.read_bytes()).decode('ascii')
            parts.append(f'<figure><figcaption>{caption}</figcaption><img loading="lazy" '
                         f'alt="{label} in the {caption} editor" src="data:image/png;base64,{data}"></figure>')
        parts.append('</div></section>')
    parts.append('</body></html>')
    return '\n'.join(parts).encode('utf-8')
