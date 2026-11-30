# Godot-Spielerhandbuch als Pages-Seite — Implementierungsplan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Ein eigenständiges Spielerhandbuch zum Godot-Client als MkDocs-Seite auf GitHub Pages, im Aussehen der neuen Website conspiratio.net, bebildert aus dem E2E-Treiber.

**Architecture:** Quellen und Veröffentlichung liegen im Repo `Conspiratio.Wiki` (dessen Wiki weiterhin das WinForms-Handbuch trägt). MkDocs mit Material-Theme baut `docs/` über einen Actions-Workflow nach Pages. Die Bilder entstehen im Repo `Conspiratio.Godot` aus dem E2E-Treiber und werden über ein manifestgesteuertes Skript zugeschnitten, skaliert und als WebP übernommen. Ein Prüfskript nach dem Vorbild der Website (`@pruefung`-Dekorator, prüft die **gebaute** Ausgabe) ist die Testsuite und blockiert in CI die Veröffentlichung.

**Tech Stack:** MkDocs + mkdocs-material (Python), GitHub Actions, GitHub Pages, Pillow, Godot 4.7 E2E-Treiber.

**Spec:** [`docs/superpowers/specs/2026-09-12-godot-handbuch-pages-design.md`](../specs/2026-09-12-godot-handbuch-pages-design.md)

## Global Constraints

Diese Vorgaben gelten für **jede** Aufgabe; sie werden in den einzelnen Aufgaben nicht wiederholt.

- **Alle sichtbaren Texte, Dateinamen, Kommentare und Commit-Nachrichten sind deutsch.** Ausgenommen sind Schnittstellenbegriffe von MkDocs (`nav`, `theme`, `plugins`, `site_name`, `extra_css`).
- **Angeredet wird mit „Ihr", nicht mit „Sie"** — durchgehend, wie im Spiel und auf der Website.
- **Dateinamen sind ASCII-Slugs ohne Nummernpräfix** (`handel/produktion-von-waren.md`). Reihenfolge und sichtbare Titel stehen in der `nav` der `mkdocs.yml`.
- **Bilder: 1000 px Breite, WebP, Qualität 82.** Kein PNG in der Ausgabe.
- **Kein Bild ohne Alternativtext.** Alternativtexte stehen im Aufbereitungsskript; ein Motiv ohne Alternativtext wird absichtlich nicht aufbereitet.
- **Schriften werden selbst ausgeliefert** (`theme.font: false`). Keine Google-Fonts-Verweise, keine externen CSS-Verweise.
- **Farbwerte exakt** — hell: Grund `#f7f3e9`, Grund erhoben `#fdfbf5`, Schrift `#2b2822`, Schrift leise `#5d574c`, Akzent `#8a5a12`, Linie `#e2dccc`. Dunkel: Grund `#1b1a18`, Grund erhoben `#252320`, Schrift `#e9e6df`, Schrift leise `#aba79f`, Akzent `#e0a84a`, Linie `#3a3733`.
- **Fehlermeldungen des Prüfskripts bleiben ASCII** (die Windows-Konsole zerlegt Umlaute, und man will den Lauf nach einem Wort durchsuchen können).
- **Python-Skripte in eine Datei schreiben, nicht als Heredoc einspeisen**; vor jedem `replace` ein `assert alt in s`; Zeilenenden mit `newline=""` messen statt annehmen.
- **Commit-Nachrichten über POSIX-Heredoc** (`git commit -F - <<'EOF' … EOF`), nicht über PowerShell-Here-Strings.
- **Kein `git add -A`.** Geänderte Pfade einzeln stagen.
- Das Wiki von `Conspiratio.Godot` wird **nicht** angefasst — es bleibt Entwicklerdokumentation.
- Das Wiki von `Conspiratio.Wiki` (WinForms-Handbuch) wird **nicht** verändert.

## Dateiübersicht

Im Repo `Conspiratio.Wiki` (neu auszuchecken nach `D:\Projekte\C# Projekte\Conspiratio.Wiki`):

| Datei | Verantwortung |
|---|---|
| `mkdocs.yml` | Seitenname, Theme, Navigation, eigenes CSS |
| `requirements.txt` | gepinnte Fassung von `mkdocs-material` |
| `.github/workflows/pages.yml` | Bauen, prüfen, veröffentlichen |
| `docs/index.md` | Einstiegsseite des Handbuchs |
| `docs/<kapitel>/*.md` | die sieben Kapitel |
| `docs/stylesheets/conspiratio.css` | Abbildung der Website-Farben auf die Material-Variablen |
| `docs/schriften/*.woff2` | selbst ausgelieferte Schriften |
| `docs/bilder/<kapitel>/*.webp` | die fertigen Bilder |
| `werkzeug/manifest.tsv` | Ansicht → Zielname → Seite → Modus |
| `werkzeug/bilder_aufbereiten.py` | Zuschnitt, Skalierung, WebP, Alternativtexte |
| `werkzeug/pruefe_ausgabe.py` | die Testsuite über der gebauten Ausgabe |
| `werkzeug/test_bilder_aufbereiten.py` | Unittests für den Zuschnitt |

Im Repo `Conspiratio.Godot` (nur lesend genutzt, bis auf die Ernte):

| Datei | Verantwortung |
|---|---|
| `docs/ansichten/*.png` | die Ernte des E2E-Treibers (bereits 91 Bilder aus 35 Ansichten) |
| `_preview_*.cs` / `_preview_*.tscn` | temporäre Renderskripte, nach Gebrauch gelöscht |

---

### Task 1: Gerüst, das live geht

Ziel dieser Aufgabe ist eine **erreichbare Seite** — noch fast ohne Inhalt, aber gebaut und veröffentlicht. Alles Weitere setzt darauf auf.

**Files:**
- Create: `mkdocs.yml`, `requirements.txt`, `docs/index.md`, `.github/workflows/pages.yml`, `.gitignore`

**Interfaces:**
- Consumes: nichts.
- Produces: ein Repo-Auschecken unter `D:\Projekte\C# Projekte\Conspiratio.Wiki`, eine gebaute Seite unter `site/`, die veröffentlichte Adresse `https://conspiratio.github.io/Conspiratio.Wiki/`.

- [ ] **Schritt 1: Repo auschecken und Schutz des Hauptzweigs feststellen**

```bash
cd "D:/Projekte/C# Projekte"
git clone https://github.com/Conspiratio/Conspiratio.Wiki.git
cd Conspiratio.Wiki
gh api repos/Conspiratio/Conspiratio.Wiki/branches/main/protection 2>&1 | head -5
```

Meldet der letzte Befehl `Branch not protected`, wird direkt auf `main` gearbeitet. Meldet er eine Schutzregel, läuft **jeder** Commit dieses Plans über einen Feature-Branch und einen Pull Request (`gh pr merge <n> --merge --admin`), wie im Website-Repo. Das Ergebnis am Anfang feststellen und für alle folgenden Aufgaben beibehalten.

- [ ] **Schritt 2: Abhängigkeit pinnen**

Die aktuelle Fassung ermitteln und **wörtlich** eintragen — keine Fassung raten:

```bash
pip index versions mkdocs-material 2>&1 | head -3
```

`requirements.txt` mit der so ermittelten Fassung, z. B.:

```
mkdocs-material==<hier die ermittelte Fassung>
```

- [ ] **Schritt 3: `mkdocs.yml` anlegen**

```yaml
site_name: Conspiratio — Handbuch zum Godot-Client
site_description: Spielerhandbuch zum Godot-Client von Conspiratio
site_url: https://conspiratio.github.io/Conspiratio.Wiki/
repo_url: https://github.com/Conspiratio/Conspiratio.Wiki
copyright: GPL-3.0

theme:
  name: material
  language: de
  font: false          # Schriften liefern wir selbst aus
  features:
    - navigation.sections
    - navigation.top
    - search.highlight
    - content.action.edit
  palette:
    - media: "(prefers-color-scheme: light)"
      scheme: default
      toggle:
        icon: material/weather-night
        name: Auf das dunkle Thema umschalten
    - media: "(prefers-color-scheme: dark)"
      scheme: slate
      toggle:
        icon: material/weather-sunny
        name: Auf das helle Thema umschalten

extra_css:
  - stylesheets/conspiratio.css

plugins:
  - search:
      lang: de

markdown_extensions:
  - admonition
  - attr_list
  - md_in_html
  - toc:
      permalink: true

nav:
  - Handbuch: index.md
```

- [ ] **Schritt 4: Einstiegsseite anlegen**

`docs/index.md` — ein kurzer Text, der sagt, worum es geht und dass er den **Godot-Client** beschreibt, mit Verweis aufs WinForms-Wiki für den bisherigen Client. Ton: Ihr-Anrede.

```markdown
# Handbuch zum Godot-Client

Dieses Handbuch beschreibt den neuen Godot-Client von Conspiratio.
Sucht Ihr die Anleitung zum bisherigen WinForms-Client, so findet Ihr sie
weiterhin im [alten Wiki](https://github.com/Conspiratio/Conspiratio.Wiki/wiki).
```

- [ ] **Schritt 5: `.gitignore` anlegen**

```
site/
ernte/
__pycache__/
```

- [ ] **Schritt 6: Örtlich bauen und ansehen**

```bash
pip install -r requirements.txt
mkdocs build --strict
```

Erwartet: Build ohne Warnung (`--strict` macht jede Warnung zum Fehler), Ausgabe unter `site/`.

- [ ] **Schritt 7: Workflow anlegen**

`.github/workflows/pages.yml`:

```yaml
name: Handbuch veröffentlichen

on:
  push:
    branches: [main]
  pull_request:
  workflow_dispatch:

permissions:
  contents: read
  pages: write
  id-token: write

concurrency:
  group: pages
  cancel-in-progress: false

jobs:
  bauen:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v4
      - uses: actions/setup-python@v5
        with:
          python-version: "3.12"
          cache: pip
      - run: pip install -r requirements.txt
      - run: mkdocs build --strict
      - uses: actions/upload-pages-artifact@v3
        with:
          path: site

  veroeffentlichen:
    needs: bauen
    if: github.ref == 'refs/heads/main'
    runs-on: ubuntu-latest
    environment:
      name: github-pages
      url: ${{ steps.deploy.outputs.page_url }}
    steps:
      - id: deploy
        uses: actions/deploy-pages@v4
```

- [ ] **Schritt 8: Commit und Push**

```bash
git add mkdocs.yml requirements.txt docs/index.md .github/workflows/pages.yml .gitignore
git commit -F - <<'EOF'
Gerüst des Godot-Handbuchs: MkDocs, Pages-Workflow, Einstiegsseite

Co-Authored-By: Claude Opus 5 <noreply@anthropic.com>
EOF
git push
```

- [ ] **Schritt 9: Pages einschalten — Handreichung an den Eigentümer**

Das ist der **einzige Schritt, den kein Skript erledigen kann**: In `Conspiratio.Wiki` → Settings → Pages → Source auf **„GitHub Actions"** stellen. Den Nutzer darum bitten und auf seine Bestätigung warten, bevor Schritt 10 geprüft wird.

- [ ] **Schritt 10: Veröffentlichung prüfen**

```bash
gh run list --repo Conspiratio/Conspiratio.Wiki --limit 3
curl -sS -o /dev/null -w '%{http_code}\n' https://conspiratio.github.io/Conspiratio.Wiki/
```

Erwartet: der Lauf steht auf `completed success`, der Abruf liefert `200`.

---

### Task 2: Prüfskript als Testsuite

Bevor Inhalt entsteht, entsteht das, was ihn prüft — sonst wächst der Inhalt schneller, als die Prüfung ihn einholen kann. Vorbild und Muster: `werkzeug/pruefe_ausgabe.py` im Repo `conspiratio.github.io`.

**Files:**
- Create: `werkzeug/pruefe_ausgabe.py`
- Modify: `.github/workflows/pages.yml` (Prüfschritt nach dem Bauen)

**Interfaces:**
- Consumes: die gebaute Ausgabe unter `site/` aus Task 1.
- Produces: `python werkzeug/pruefe_ausgabe.py` — Rückgabewert 0 bei Erfolg, 1 bei mindestens einem Verstoß; die Helfer `lies(pfad) -> str`, `seiten() -> list[pathlib.Path]`, `pruefe(bedingung: bool, meldung: str)` und der Dekorator `@pruefung`, auf denen Task 5, 7 und 9 weitere Zusagen aufsetzen.

- [ ] **Schritt 1: Das Grundgerüst des Skripts schreiben**

```python
#!/usr/bin/env python3
"""Prueft die gebaute Ausgabe unter site/ - nicht die Quellen.

Tritt an die Stelle der Tests, die es fuer eine statische Seite sonst nicht
gaebe, und laeuft auch in CI: Ein Fehler verhindert die Veroeffentlichung.

Eine neue Zusage ist eine Funktion mit @pruefung-Dekorator; sie ruft
pruefe(bedingung, meldung). Meldungen bleiben ASCII.

Aufruf: python werkzeug/pruefe_ausgabe.py
"""
from __future__ import annotations

import pathlib
import re
import sys

WURZEL = pathlib.Path(__file__).resolve().parent.parent
AUSGABE = WURZEL / "site"

_pruefungen = []
_meldungen: list[str] = []


def pruefung(funktion):
    """Meldet eine Funktion als Zusage an."""
    _pruefungen.append(funktion)
    return funktion


def pruefe(bedingung: bool, meldung: str) -> None:
    """Haelt einen Verstoss fest, ohne den Lauf abzubrechen."""
    if not bedingung:
        _meldungen.append(meldung)


def lies(pfad: pathlib.Path) -> str:
    return pfad.read_text(encoding="utf-8")


def seiten() -> list[pathlib.Path]:
    return sorted(AUSGABE.rglob("*.html"))


def main() -> int:
    if not AUSGABE.is_dir():
        print("FEHLER: site/ fehlt - erst 'mkdocs build' laufen lassen.")
        return 1

    for funktion in _pruefungen:
        funktion()

    for meldung in _meldungen:
        print("VERSTOSS: " + meldung)

    anzahl = len(_pruefungen)
    if _meldungen:
        print(f"{len(_meldungen)} Verstoesse bei {anzahl} Zusagen.")
        return 1

    print(f"{anzahl} Zusagen erfuellt.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
```

- [ ] **Schritt 2: Die erste Zusage schreiben — und sie fehlschlagen sehen**

Erst die Zusage, dann die Erfüllung. Diese hier **muss** zunächst fehlschlagen, denn Task 1 hat noch kein eigenes CSS angelegt:

```python
@pruefung
def pruefe_eigenes_stylesheet_eingebunden() -> None:
    """Ohne das eigene Stylesheet saehe das Handbuch aus wie Material von der Stange."""
    for seite in seiten():
        inhalt = lies(seite)
        pruefe(
            "stylesheets/conspiratio.css" in inhalt,
            f"{seite.relative_to(AUSGABE)}: bindet conspiratio.css nicht ein",
        )
```

- [ ] **Schritt 3: Fehlschlagen bestätigen**

```bash
mkdocs build --strict && python werkzeug/pruefe_ausgabe.py
```

Erwartet: `VERSTOSS: index.html: bindet conspiratio.css nicht ein`, Rückgabewert 1.

Schlägt sie **nicht** fehl, ist die Zusage wertlos — dann erst herausfinden, warum sie nicht greifen kann.

- [ ] **Schritt 4: Die übrigen Zusagen dieser Aufgabe schreiben**

```python
@pruefung
def pruefe_keine_externen_schrift_oder_stilverweise() -> None:
    """Schriften liefern wir selbst aus - keine Google Fonts, keine fremden Stylesheets."""
    verboten = ("fonts.googleapis.com", "fonts.gstatic.com", "cdn.jsdelivr.net", "unpkg.com")
    for seite in seiten():
        inhalt = lies(seite)
        for muster in verboten:
            pruefe(
                muster not in inhalt,
                f"{seite.relative_to(AUSGABE)}: verweist auf {muster}",
            )


@pruefung
def pruefe_kein_bild_ohne_alternativtext() -> None:
    for seite in seiten():
        for treffer in re.finditer(r"<img\b[^>]*>", lies(seite)):
            marke = treffer.group(0)
            if 'role="presentation"' in marke:
                continue
            hat_alt = re.search(r'\balt="[^"]+"', marke) is not None
            pruefe(hat_alt, f"{seite.relative_to(AUSGABE)}: Bild ohne Alternativtext: {marke[:80]}")


@pruefung
def pruefe_keine_platzhalter() -> None:
    verboten = ("TODO", "TBD", "Lorem ipsum", "XXX", "FIXME")
    for seite in seiten():
        inhalt = lies(seite)
        for wort in verboten:
            pruefe(wort not in inhalt, f"{seite.relative_to(AUSGABE)}: enthaelt Platzhalter {wort}")


@pruefung
def pruefe_sprache_ist_deutsch() -> None:
    for seite in seiten():
        pruefe(
            'lang="de"' in lies(seite),
            f"{seite.relative_to(AUSGABE)}: ist nicht als deutsch ausgezeichnet",
        )
```

- [ ] **Schritt 5: Eine Zusage absichtlich brechen**

Eine, die nicht fehlschlagen kann, ist wertlos. Probe aufs Exempel: in `docs/index.md` vorübergehend ein `TODO` einfügen, bauen, prüfen — der Verstoß muss erscheinen. Danach zurücknehmen.

```bash
mkdocs build --strict && python werkzeug/pruefe_ausgabe.py
```

- [ ] **Schritt 6: Prüfschritt in den Workflow einhängen**

In `.github/workflows/pages.yml` nach dem `mkdocs build --strict`-Schritt:

```yaml
      - run: python werkzeug/pruefe_ausgabe.py
```

- [ ] **Schritt 7: Commit**

Die Zusage aus Schritt 2 schlägt weiterhin fehl — das ist beabsichtigt und wird in Task 3 erfüllt. Damit CI nicht rot bleibt, wird Task 3 unmittelbar anschließend umgesetzt; falls dazwischen committet wird, dann auf einem Feature-Branch.

```bash
git add werkzeug/pruefe_ausgabe.py .github/workflows/pages.yml
git commit -F - <<'EOF'
Prüfskript als Testsuite über der gebauten Ausgabe

Fünf Zusagen: eigenes Stylesheet, keine externen Schriftverweise,
kein Bild ohne Alternativtext, keine Platzhalter, Sprache deutsch.

Co-Authored-By: Claude Opus 5 <noreply@anthropic.com>
EOF
```

---

### Task 3: Gestaltung nach dem Vorbild der Website

**Files:**
- Create: `docs/stylesheets/conspiratio.css`, `docs/schriften/grenze-gotisch-400.woff2`, `docs/schriften/eb-garamond-400.woff2`, `docs/schriften/eb-garamond-400-kursiv.woff2`, `docs/schriften/eb-garamond-600.woff2`
- Modify: `werkzeug/pruefe_ausgabe.py` (Kontrastzusage)

**Interfaces:**
- Consumes: `pruefung`, `pruefe`, `lies`, `seiten` aus Task 2.
- Produces: die CSS-Variablen des Handbuchs; ab hier erfüllt `pruefe_eigenes_stylesheet_eingebunden` aus Task 2.

- [ ] **Schritt 1: Schriften aus dem Website-Repo übernehmen**

Sie liegen dort bereits als woff2 und sind SIL OFL — also frei auslieferbar. Nicht neu beschaffen, sondern kopieren, damit beide Seiten dieselben Dateien benutzen:

```bash
gh api repos/Conspiratio/conspiratio.github.io/contents/assets/schriften --jq '.[].name'
```

Die vier benötigten Dateien (`grenze-gotisch-400.woff2`, `eb-garamond-400.woff2`, `eb-garamond-400-kursiv.woff2`, `eb-garamond-600.woff2`) herunterladen nach `docs/schriften/`. *Atkinson Hyperlegible* wird nicht übernommen — der Schriftschalter der Website wird laut Spec nicht nachgebaut.

- [ ] **Schritt 2: Kontrastzusage schreiben und fehlschlagen sehen**

```python
def _leuchtdichte(farbe: str) -> float:
    """Relative Leuchtdichte nach WCAG 2.1 fuer #rrggbb."""
    werte = []
    for teil in (farbe[1:3], farbe[3:5], farbe[5:7]):
        anteil = int(teil, 16) / 255
        werte.append(anteil / 12.92 if anteil <= 0.03928 else ((anteil + 0.055) / 1.055) ** 2.4)
    return 0.2126 * werte[0] + 0.7152 * werte[1] + 0.0722 * werte[2]


def _kontrast(vorne: str, hinten: str) -> float:
    a, b = _leuchtdichte(vorne), _leuchtdichte(hinten)
    hell, dunkel = max(a, b), min(a, b)
    return (hell + 0.05) / (dunkel + 0.05)


@pruefung
def pruefe_kontrast_beider_themen() -> None:
    """Die Farben werden aus dem CSS gelesen, nicht hier dupliziert."""
    css = lies(WURZEL / "docs" / "stylesheets" / "conspiratio.css")
    for thema, grund_name, schrift_name, leise_name in (
        ("hell", "--grund", "--schrift", "--schrift-leise"),
        ("dunkel", "--grund-dunkel", "--schrift-dunkel", "--schrift-leise-dunkel"),
    ):
        farben = {}
        for name in (grund_name, schrift_name, leise_name):
            treffer = re.search(rf"{name}:\s*(#[0-9a-fA-F]{{6}})", css)
            pruefe(treffer is not None, f"Thema {thema}: Farbe {name} steht nicht im CSS")
            if treffer:
                farben[name] = treffer.group(1)
        if len(farben) == 3:
            pruefe(
                _kontrast(farben[schrift_name], farben[grund_name]) >= 4.5,
                f"Thema {thema}: Fliesstext erreicht 4.5:1 nicht",
            )
            pruefe(
                _kontrast(farben[leise_name], farben[grund_name]) >= 4.5,
                f"Thema {thema}: leise Schrift erreicht 4.5:1 nicht",
            )
```

- [ ] **Schritt 3: Fehlschlagen bestätigen**

```bash
mkdocs build --strict && python werkzeug/pruefe_ausgabe.py
```

Erwartet: Verstöße, weil `docs/stylesheets/conspiratio.css` noch nicht existiert bzw. die Variablen fehlen. Schlägt das Skript stattdessen mit `FileNotFoundError` ab, statt einen Verstoß zu melden, ist die Zusage falsch geschrieben — sie soll melden, nicht abstürzen.

- [ ] **Schritt 4: Das Stylesheet schreiben**

`docs/stylesheets/conspiratio.css`. Die Werte stehen in den Global Constraints und stammen aus `assets/css/conspiratio.css` der Website. Die Zusage aus Schritt 2 liest die Variablen aus genau diesem Kopf, deshalb müssen die Namen so heißen:

```css
/* Conspiratio - Handbuch zum Godot-Client.
   Die Farben stammen unveraendert von conspiratio.net, damit der Wechsel
   von der Website ins Handbuch keinen Bruch ergibt. */

@font-face { font-family: "Grenze Gotisch"; src: url("../schriften/grenze-gotisch-400.woff2") format("woff2");
             font-weight: 400; font-display: swap; }
@font-face { font-family: "EB Garamond"; src: url("../schriften/eb-garamond-400.woff2") format("woff2");
             font-weight: 400; font-style: normal; font-display: swap; }
@font-face { font-family: "EB Garamond"; src: url("../schriften/eb-garamond-400-kursiv.woff2") format("woff2");
             font-weight: 400; font-style: italic; font-display: swap; }
@font-face { font-family: "EB Garamond"; src: url("../schriften/eb-garamond-600.woff2") format("woff2");
             font-weight: 600; font-style: normal; font-display: swap; }

:root {
  --grund:               #f7f3e9;
  --grund-erhoben:       #fdfbf5;
  --schrift:             #2b2822;
  --schrift-leise:       #5d574c;
  --akzent:              #8a5a12;
  --linie:               #e2dccc;

  --grund-dunkel:        #1b1a18;
  --grund-erhoben-dunkel:#252320;
  --schrift-dunkel:      #e9e6df;
  --schrift-leise-dunkel:#aba79f;
  --akzent-dunkel:       #e0a84a;
  --linie-dunkel:        #3a3733;

  --schrift-zier: "Grenze Gotisch", "Palatino Linotype", serif;
  --schrift-text: "EB Garamond", Georgia, serif;
}

[data-md-color-scheme="default"] {
  --md-default-bg-color:        var(--grund);
  --md-default-fg-color:        var(--schrift);
  --md-default-fg-color--light: var(--schrift-leise);
  --md-primary-fg-color:        var(--akzent);
  --md-accent-fg-color:         var(--akzent);
  --md-typeset-color:           var(--schrift);
  --md-typeset-a-color:         var(--akzent);
  --md-code-bg-color:           var(--grund-erhoben);
}

[data-md-color-scheme="slate"] {
  --md-default-bg-color:        var(--grund-dunkel);
  --md-default-fg-color:        var(--schrift-dunkel);
  --md-default-fg-color--light: var(--schrift-leise-dunkel);
  --md-primary-fg-color:        var(--akzent-dunkel);
  --md-accent-fg-color:         var(--akzent-dunkel);
  --md-typeset-color:           var(--schrift-dunkel);
  --md-typeset-a-color:         var(--akzent-dunkel);
  --md-code-bg-color:           var(--grund-erhoben-dunkel);
}

body, input, .md-typeset { font-family: var(--schrift-text); }
.md-typeset h1, .md-typeset h2, .md-typeset h3,
.md-header__title { font-family: var(--schrift-zier); font-weight: 400; }
.md-typeset { line-height: 1.65; }
.md-typeset img { border: 1px solid var(--linie); border-radius: 2px; }
```

- [ ] **Schritt 5: Bauen und prüfen**

```bash
mkdocs build --strict && python werkzeug/pruefe_ausgabe.py
```

Erwartet: alle Zusagen erfüllt, Rückgabewert 0 — auch die aus Task 2 Schritt 2.

- [ ] **Schritt 6: Mit eigenen Augen ansehen**

```bash
mkdocs serve
```

Beide Themen durchschalten. Erwartet: Pergamentgrund, gebrochene Überschriften, Garamond im Fließtext — erkennbar dieselbe Seite wie conspiratio.net.

- [ ] **Schritt 7: Commit**

```bash
git add docs/stylesheets/conspiratio.css docs/schriften werkzeug/pruefe_ausgabe.py
git commit -F - <<'EOF'
Gestaltung nach dem Vorbild von conspiratio.net

Farben und Schriften unverändert von der Website übernommen, auf die
Material-Variablen abgebildet. Der Kontrast beider Themen ist zugesagt
und wird aus dem CSS gelesen statt dupliziert.

Co-Authored-By: Claude Opus 5 <noreply@anthropic.com>
EOF
```

---

### Task 4: Bestehende Inhalte übernehmen

Die 24 Seiten des WinForms-Wikis wandern ins Handbuch — noch ohne inhaltliche Anpassung an den Godot-Client, aber mit neuer Dateibenennung, Gliederung und heilen Verweisen. Quelle: `D:\Projekte\C# Projekte\Conspiratio.Wiki.wiki`.

**Files:**
- Create: `docs/hauptmenue/*.md`, `docs/schreibstube/*.md`, `docs/handel/*.md`, `docs/hinterzimmer/*.md`, `docs/kirche/*.md`, `docs/soeldner-raeuber/*.md`
- Modify: `mkdocs.yml` (`nav`), `werkzeug/pruefe_ausgabe.py` (Verweiszusage)

**Interfaces:**
- Consumes: `pruefung`, `pruefe`, `lies`, `seiten`, `AUSGABE` aus Task 2.
- Produces: die Kapitelstruktur, auf die Task 6 bis 8 ihre Abschnitte setzen; die Zuordnung alter Wiki-Dateiname → neuer Pfad.

- [ ] **Schritt 1: Zusage gegen tote interne Verweise schreiben**

Die übernommenen Seiten verweisen mit Wiki-Syntax aufeinander (`[[…]]`, relative Wiki-Namen). Diese Zusage findet, was dabei zerbricht:

```python
@pruefung
def pruefe_keine_toten_internen_verweise() -> None:
    for seite in seiten():
        for ziel in re.findall(r'href="([^"#?]+)', lies(seite)):
            if ziel.startswith(("http://", "https://", "mailto:", "data:", "//")):
                continue
            pfad = (seite.parent / ziel).resolve()
            if pfad.is_dir():
                pfad = pfad / "index.html"
            pruefe(
                pfad.exists(),
                f"{seite.relative_to(AUSGABE)}: toter Verweis auf {ziel}",
            )


@pruefung
def pruefe_keine_wiki_syntax_uebriggeblieben() -> None:
    """Doppelte eckige Klammern sind Wiki-Verweise, die MkDocs nicht aufloest."""
    for seite in seiten():
        inhalt = lies(seite)
        pruefe("[[" not in inhalt, f"{seite.relative_to(AUSGABE)}: enthaelt unaufgeloeste Wiki-Verweise")
```

- [ ] **Schritt 2: Fehlschlagen bestätigen** — geht erst nach Schritt 3, wenn Inhalt da ist. Zuerst die Zusagen einbauen, dann Schritt 3 ausführen und in Schritt 5 den Verstoß sehen.

- [ ] **Schritt 3: Seiten kopieren und umbenennen**

Ein Skript nach `werkzeug/uebernehmen.py` schreiben (nicht als Heredoc einspeisen), das die Zuordnung fest enthält und die Dateien kopiert. Die Zuordnung vollständig:

| Wiki-Datei | neuer Pfad |
|---|---|
| `1.-Hauptmenü.md` | `hauptmenue/index.md` |
| `2.-Schreibstube.md` | `schreibstube/index.md` |
| `2.1-Auf-ein-Amt-bewerben.md` | `schreibstube/auf-ein-amt-bewerben.md` |
| `2.1.1-Ämter.md` | `schreibstube/aemter.md` |
| `2.1.2-Privilegien.md` | `schreibstube/privilegien.md` |
| `2.2-Geldleiher-und-Kreditbuch.md` | `schreibstube/geldleiher-und-kreditbuch.md` |
| `2.3-Gesetze.md` | `schreibstube/gesetze.md` |
| `2.4-Kontrahenten.md` | `schreibstube/kontrahenten.md` |
| `2.5-Titel.md` | `schreibstube/titel.md` |
| `3.-Handel.md` | `handel/index.md` |
| `3.1-Grafschaften-und-Städte.md` | `handel/grafschaften-und-staedte.md` |
| `3.2-Stadtinformationen.md` | `handel/stadtinformationen.md` |
| `3.3-Städte,-Produktion-und-Wohnsitze.md` | `handel/staedte-produktion-und-wohnsitze.md` |
| `3.3.1-Wohnsitze.md` | `handel/wohnsitze.md` |
| `3.3.2-Produktion-von-Waren.md` | `handel/produktion-von-waren.md` |
| `3.3.3-Produktionsverhältnisse.md` | `handel/produktionsverhaeltnisse.md` |
| `3.3.4-Verkauf-und-Export-von-Waren.md` | `handel/verkauf-und-export-von-waren.md` |
| `4.-Hinterzimmer.md` | `hinterzimmer/index.md` |
| `5.-Kirche.md` | `kirche/index.md` |
| `6.-Söldner-&-Räuber.md` | `soeldner-raeuber/index.md` |
| `6.1-Räuberlager.md` | `soeldner-raeuber/raeuberlager.md` |
| `6.2-Zollburgen.md` | `soeldner-raeuber/zollburgen.md` |
| `999---Privilegien.md` | `schreibstube/privilegienliste.md` |
| `ReadMe.md` | → geht **nicht** 1:1 über, sondern in Task 8 (Kapitel „Der Client") auf |

Die neun Bilder aus `images/` wandern unverändert nach `docs/bilder/schreibstube/` (Ämtertafeln) und werden in Task 6 durch die Aufbereitung geschickt.

- [ ] **Schritt 4: Verweise umschreiben**

Im selben Skript: Wiki-Verweise (`[[2.3-Gesetze]]`, `[Titel](2.5-Titel)`) auf die neuen relativen Pfade umsetzen, anhand derselben Zuordnungstabelle. Vor jedem `replace` ein `assert alt in s`.

- [ ] **Schritt 5: Bauen, prüfen, Verstöße sehen und beheben**

```bash
mkdocs build --strict && python werkzeug/pruefe_ausgabe.py
```

Erwartet beim ersten Lauf: tote Verweise und/oder übriggebliebene Wiki-Syntax. Diese beheben, bis der Lauf 0 zurückgibt. **Das ist der Zweck der Zusagen aus Schritt 1** — ohne sie bliebe unbemerkt, welcher Verweis beim Umbenennen zerbrochen ist.

- [ ] **Schritt 6: `nav` in `mkdocs.yml` vollständig eintragen**

```yaml
nav:
  - Handbuch: index.md
  - 1 Hauptmenü:
      - hauptmenue/index.md
  - 2 Schreibstube:
      - schreibstube/index.md
      - Auf ein Amt bewerben: schreibstube/auf-ein-amt-bewerben.md
      - Ämter: schreibstube/aemter.md
      - Privilegien: schreibstube/privilegien.md
      - Privilegienliste: schreibstube/privilegienliste.md
      - Geldleiher und Kreditbuch: schreibstube/geldleiher-und-kreditbuch.md
      - Gesetze: schreibstube/gesetze.md
      - Kontrahenten: schreibstube/kontrahenten.md
      - Titel: schreibstube/titel.md
  - 3 Handel:
      - handel/index.md
      - Grafschaften und Städte: handel/grafschaften-und-staedte.md
      - Stadtinformationen: handel/stadtinformationen.md
      - Städte, Produktion und Wohnsitze: handel/staedte-produktion-und-wohnsitze.md
      - Wohnsitze: handel/wohnsitze.md
      - Produktion von Waren: handel/produktion-von-waren.md
      - Produktionsverhältnisse: handel/produktionsverhaeltnisse.md
      - Verkauf und Export von Waren: handel/verkauf-und-export-von-waren.md
  - 4 Hinterzimmer:
      - hinterzimmer/index.md
  - 5 Kirche:
      - kirche/index.md
  - 6 Söldner und Räuber:
      - soeldner-raeuber/index.md
      - Räuberlager: soeldner-raeuber/raeuberlager.md
      - Zollburgen: soeldner-raeuber/zollburgen.md
```

`mkdocs build --strict` schlägt fehl, wenn eine Datei in der `nav` fehlt oder eine Datei nicht in der `nav` steht — das ist die Vollständigkeitsprüfung der Gliederung und braucht keine eigene Zusage.

- [ ] **Schritt 7: Commit**

```bash
git add docs mkdocs.yml werkzeug/pruefe_ausgabe.py werkzeug/uebernehmen.py
git commit -F - <<'EOF'
Die 24 Seiten des bisherigen Wikis übernommen

Neue ASCII-Slugs, Gliederung in der nav, Wiki-Verweise auf relative Pfade
umgeschrieben. Zwei neue Zusagen finden tote Verweise und übriggebliebene
Wiki-Syntax.

Co-Authored-By: Claude Opus 5 <noreply@anthropic.com>
EOF
```

---

### Task 5: Ernte vervollständigen

Von 68 Dialogen sind 35 in `Conspiratio.Godot/docs/ansichten/` abgedeckt. Diese Aufgabe schließt die Lücke, soweit der Treiber sie schließen kann. **Arbeitsverzeichnis ist `C:\Projekte\Godot\Conspiratio.Godot`.**

**Files:**
- Modify: `docs/ansichten/` im Repo `Conspiratio.Godot` (neue PNG)

**Interfaces:**
- Consumes: den E2E-Treiber mit `--bilder` und `--zustaende`.
- Produces: PNG nach dem Muster `NNN_<Ansichtsname>_<n>.png` — die Quelle, aus der Task 6 schöpft.

- [ ] **Schritt 1: Fehlbestand feststellen**

```bash
cd "C:/Projekte/Godot/Conspiratio.Godot"
ls docs/ansichten/*.png | sed 's/.*[0-9]\{3\}_//; s/_[0-9]*\.png//' | sort -u > /tmp/vorhanden.txt
grep -o 'public [A-Za-z]* \([A-Za-z]*\);' assets/scripts/Main.cs | awk '{print $3}' | tr -d ';' | sort -u > /tmp/alle.txt
comm -13 /tmp/vorhanden.txt /tmp/alle.txt
```

Die Ausgabe ist die Arbeitsliste dieser Aufgabe. Sie in den Commit-Text übernehmen, damit später nachvollziehbar ist, was der Treiber nicht erreicht hat.

- [ ] **Schritt 2: Grundlauf mit Renderer**

Nicht headless — der Dummy-Treiber zeichnet nicht und schreibt schwarze Bilder.

```bash
"/c/Program Files (x86)/Godot_v4.7.1-stable_mono_win64/Godot_v4.7.1-stable_mono_win64.exe" \
  --path . "res://scenes/E2eTest.tscn" -- --jahre=25 --spieler=2 --bilder="$PWD/ernte"
```

Läuft er länger als erwartet oder hängt er: **nicht** die Ausgabe durch `head`/`grep` leiten (das blockiert und zeigt nichts), sondern das Anwendungslog lesen unter `%APPDATA%\Godot\app_userdata\Conspiratio.Godot\logs\conspiratio.log`.

- [ ] **Schritt 3: Zustandslauf**

```bash
"/c/Program Files (x86)/Godot_v4.7.1-stable_mono_win64/Godot_v4.7.1-stable_mono_win64.exe" \
  --path . "res://scenes/E2eTest.tscn" -- --jahre=14 --spieler=1 --zustaende --bilder="$PWD/ernte"
```

Das erreicht `GerichtDialog`, `WahlDialog`, `StuetzpunktVerwalten` und `AuftragSiegDialog`, die mehr Spieljahre allein nie erreichen.

- [ ] **Schritt 4: Ausbeute prüfen**

```bash
ls ernte/*.png | sed 's/.*[0-9]\{3\}_//; s/_[0-9]*\.png//' | sort -u | comm -13 /tmp/vorhanden.txt -
```

Erwartet: die vier Zustandsansichten und ein Teil der übrigen Liste aus Schritt 1. Was jetzt noch fehlt, ist die Arbeitsliste für Task 7 (Auffangregel des Specs).

- [ ] **Schritt 5: Neue Ansichten übernehmen und importieren**

Nur die Bilder übernehmen, die eine bisher nicht abgedeckte Ansicht zeigen — nicht die ganze Ernte, sonst wächst das Repo ohne Gewinn. Danach:

```bash
"/c/Program Files (x86)/Godot_v4.7.1-stable_mono_win64/Godot_v4.7.1-stable_mono_win64.exe" --headless --path . --import
git diff -w --stat CLAUDE.md
git checkout -- CLAUDE.md
```

Der `--import` erzeugt die `.import`-Dateien zu den neuen PNG und schreibt dabei reproduzierbar die Einrückung in `CLAUDE.md` um — diese Änderung wird verworfen, nicht committet.

- [ ] **Schritt 6: Commit im Godot-Repo**

```bash
git add docs/ansichten
git commit -F - <<'EOF'
Ernte des E2E-Treibers um die fehlenden Ansichten ergänzt

Grundlauf über 25 Jahre mit zwei Spielern, dazu ein Zustandslauf für
Gericht, Wahl, Stützpunktverwaltung und Auftragssieg.

Co-Authored-By: Claude Opus 5 <noreply@anthropic.com>
EOF
```

---

### Task 6: Bilder aufbereiten

**Files:**
- Create: `werkzeug/bilder_aufbereiten.py`, `werkzeug/test_bilder_aufbereiten.py`, `werkzeug/manifest.tsv`
- Modify: `werkzeug/pruefe_ausgabe.py` (Manifestzusage)

**Interfaces:**
- Consumes: `docs/ansichten/*.png` aus `Conspiratio.Godot` (Task 5); `pruefung`/`pruefe` aus Task 2.
- Produces: `finde_pergament(bild: Image.Image) -> tuple[int, int, int, int]` (Zuschnittkasten links/oben/rechts/unten), `bereite_auf(quelle: pathlib.Path, zielname: str, modus: str) -> tuple[int, int]` (Zielmaße), sowie `docs/bilder/<kapitel>/<name>.webp`.

- [ ] **Schritt 1: Den Test für den Zuschnitt schreiben**

Der Pergament-Zuschnitt ist das einzige Stück echte Logik in dieser Aufgabe und bekommt deshalb einen Unittest — mit einem synthetischen Bild, damit der Test ohne Spieldaten läuft.

```python
"""Unittests fuer den Pergament-Zuschnitt."""
from PIL import Image

from bilder_aufbereiten import finde_pergament


def test_findet_die_helle_flaeche_auf_dunklem_grund():
    bild = Image.new("RGB", (1600, 900), (10, 10, 12))
    bild.paste(Image.new("RGB", (800, 500), (240, 235, 220)), (400, 200))

    links, oben, rechts, unten = finde_pergament(bild)

    assert (links, oben, rechts, unten) == (400, 200, 1200, 700)


def test_gibt_das_ganze_bild_zurueck_wenn_nichts_hell_ist():
    bild = Image.new("RGB", (1600, 900), (10, 10, 12))

    assert finde_pergament(bild) == (0, 0, 1600, 900)
```

- [ ] **Schritt 2: Test laufen lassen und Fehlschlag sehen**

```bash
cd "D:/Projekte/C# Projekte/Conspiratio.Wiki/werkzeug"
python -m pytest test_bilder_aufbereiten.py -v
```

Erwartet: `ModuleNotFoundError: No module named 'bilder_aufbereiten'`.

- [ ] **Schritt 3: Das Skript schreiben**

`werkzeug/bilder_aufbereiten.py`. Aufbau und Konventionen nach dem Vorbild von `werkzeug/bilder_aufbereiten.py` im Website-Repo — insbesondere: Alternativtexte stehen **im Skript**, ein Motiv ohne Alternativtext wird nicht aufbereitet.

```python
#!/usr/bin/env python3
"""Bereitet die Aufnahmen des E2E-Treibers fuer das Handbuch auf.

Quelle: Conspiratio.Godot/docs/ansichten/*.png (Aufnahmen des E2E-Treibers)
Ziel:   docs/bilder/<kapitel>/<name>.webp, 1000 px breit

Gesteuert von werkzeug/manifest.tsv. Dialoge werden auf das Pergament
zugeschnitten, Bildschirme bleiben vollflaechig.

Ein Motiv ohne Alternativtext wird absichtlich NICHT aufbereitet.

Aufruf: python werkzeug/bilder_aufbereiten.py
"""
from __future__ import annotations

import csv
import pathlib
import sys

from PIL import Image

WURZEL = pathlib.Path(__file__).resolve().parent.parent
ANSICHTEN = pathlib.Path(r"C:\Projekte\Godot\Conspiratio.Godot\docs\ansichten")
ZIEL = WURZEL / "docs" / "bilder"
MANIFEST = WURZEL / "werkzeug" / "manifest.tsv"
BREITE = 1000
SCHWELLE = 110      # ab dieser Helligkeit gilt ein Bildpunkt als Pergament

ALTERNATIVTEXTE = {
    "kontor": "Das Kontor: der Schreibtisch, von dem aus alle Bereiche eines Zuges angesteuert werden",
    "stadt-produktion": "Der Stadtbildschirm mit dem Pergament zur Einstellung der Produktion",
    # ... je Zielname ein Eintrag; ohne Eintrag wird das Motiv uebersprungen
}


def finde_pergament(bild: Image.Image) -> tuple[int, int, int, int]:
    """Kasten um die helle Flaeche. Ist nichts hell, gilt das ganze Bild."""
    grau = bild.convert("L")
    maske = grau.point(lambda wert: 255 if wert >= SCHWELLE else 0)
    kasten = maske.getbbox()
    if kasten is None:
        return (0, 0, bild.width, bild.height)
    return kasten


def bereite_auf(quelle: pathlib.Path, zielname: str, modus: str) -> tuple[int, int]:
    """Schneidet zu (nur bei modus 'dialog'), skaliert, schreibt WebP."""
    with Image.open(quelle) as bild:
        bild = bild.convert("RGB")
        if modus == "dialog":
            bild = bild.crop(finde_pergament(bild))
        hoehe = round(bild.height * BREITE / bild.width)
        bild = bild.resize((BREITE, hoehe), Image.LANCZOS)
        ziel = ZIEL / f"{zielname}.webp"
        ziel.parent.mkdir(parents=True, exist_ok=True)
        bild.save(ziel, "WEBP", quality=82, method=6)
    return BREITE, hoehe
```

Dazu `main()`, das die beiden Fehlerfälle aus Kapitel 6.5 des Specs meldet:

```python
def main() -> int:
    with MANIFEST.open(encoding="utf-8", newline="") as datei:
        zeilen = list(csv.DictReader(datei, delimiter="\t"))

    fehler: list[str] = []
    for zeile in zeilen:
        zielname = zeile["Zielname"]
        if zielname not in ALTERNATIVTEXTE:
            fehler.append(f"{zielname}: kein Alternativtext im Skript - nicht aufbereitet")
            continue

        treffer = sorted(ANSICHTEN.glob(f"*_{zeile['Ansicht']}_*.png"))
        if not treffer:
            fehler.append(f"{zielname}: keine Aufnahme zur Ansicht {zeile['Ansicht']}")
            continue

        breite, hoehe = bereite_auf(treffer[0], zielname, zeile["Modus"])
        print(f"{zielname}: {breite}x{hoehe} aus {treffer[0].name}")

    for meldung in fehler:
        print("FEHLER: " + meldung)

    return 1 if fehler else 0


if __name__ == "__main__":
    sys.exit(main())
```

`sorted(...)[0]` nimmt die erste Aufnahme einer Ansicht. Genügt sie nicht, wird die gewünschte Nummer in einer weiteren Manifestspalte festgehalten — nicht im Skript.

- [ ] **Schritt 4: Test laufen lassen und Erfolg sehen**

```bash
python -m pytest test_bilder_aufbereiten.py -v
```

Erwartet: beide Tests bestehen.

- [ ] **Schritt 5: Das Manifest anlegen**

`werkzeug/manifest.tsv`, tabulatorgetrennt, mit Kopfzeile:

```
Ansicht	Zielname	Seite	Modus
Kontor	kontor/kontor	index.md	voll
Stadt	handel/stadt	handel/index.md	voll
Stadt_Verkauf	handel/verkauf	handel/verkauf-und-export-von-waren.md	voll
KreditbuchDialog	schreibstube/kreditbuch	schreibstube/geldleiher-und-kreditbuch.md	dialog
GesetzeDialog	schreibstube/gesetze	schreibstube/gesetze.md	dialog
```

Je dokumentierter Ansicht eine Zeile. Die Auswahl, **welches** der mehreren Bilder einer Ansicht genommen wird, ist eine Sichtungsentscheidung — sie steht danach fest im Manifest.

- [ ] **Schritt 6: Zusage über das Manifest schreiben**

```python
@pruefung
def pruefe_manifest_und_bilder_passen_zusammen() -> None:
    """Kein Manifesteintrag ohne Bild, kein Bild ohne Manifesteintrag."""
    import csv

    manifest = WURZEL / "werkzeug" / "manifest.tsv"
    with manifest.open(encoding="utf-8", newline="") as datei:
        zeilen = list(csv.DictReader(datei, delimiter="\t"))

    for zeile in zeilen:
        bild = WURZEL / "docs" / "bilder" / (zeile["Zielname"] + ".webp")
        pruefe(bild.is_file(), f"Manifest nennt {zeile['Zielname']}, das Bild fehlt")
        quelle = WURZEL / "docs" / zeile["Seite"]
        pruefe(quelle.is_file(), f"Manifest nennt Seite {zeile['Seite']}, die es nicht gibt")

    genannt = {z["Zielname"] for z in zeilen}
    for bild in (WURZEL / "docs" / "bilder").rglob("*.webp"):
        name = bild.relative_to(WURZEL / "docs" / "bilder").with_suffix("").as_posix()
        pruefe(name in genannt, f"Bild {name} steht in keinem Manifesteintrag")
```

- [ ] **Schritt 7: Aufbereiten, bauen, prüfen**

```bash
cd "D:/Projekte/C# Projekte/Conspiratio.Wiki"
python werkzeug/bilder_aufbereiten.py
mkdocs build --strict && python werkzeug/pruefe_ausgabe.py
```

- [ ] **Schritt 8: Zuschnitt mit eigenen Augen prüfen**

Drei der zugeschnittenen Dialogbilder ansehen. Erwartet: das Pergament füllt das Bild, kein breiter schwarzer Rand, nichts abgeschnitten. Sitzt die Schwelle falsch, `SCHWELLE` anpassen — und den Unittest aus Schritt 1 mit anpassen, falls sich das Verhalten ändert.

- [ ] **Schritt 9: Commit**

```bash
git add werkzeug/bilder_aufbereiten.py werkzeug/test_bilder_aufbereiten.py werkzeug/manifest.tsv werkzeug/pruefe_ausgabe.py docs/bilder
git commit -F - <<'EOF'
Bildaufbereitung: Pergament-Zuschnitt, 1000 px WebP, Manifest

Vorbild ist das gleichnamige Skript der Website. Alternativtexte stehen im
Skript; ein Motiv ohne Alternativtext wird nicht aufbereitet. Eine Zusage
hält Manifest und Bildbestand gegeneinander.

Co-Authored-By: Claude Opus 5 <noreply@anthropic.com>
EOF
```

---

### Task 7: Ansichten nachrendern, die der Treiber nicht erreicht

Die Auffangregel des Specs: Was nach beiden Ernteläufen fehlt, wird gezielt gerendert. **Arbeitsverzeichnis ist `C:\Projekte\Godot\Conspiratio.Godot`.**

**Files:**
- Create (temporär): `_preview_handbuch.cs`, `_preview_handbuch.tscn` im Godot-Repo — **nach Gebrauch gelöscht**
- Modify: `docs/ansichten/` im Godot-Repo, `werkzeug/manifest.tsv` im Wiki-Repo

**Interfaces:**
- Consumes: die Fehlliste aus Task 5 Schritt 4.
- Produces: PNG in derselben Benennung wie die Ernte, damit Task 6 sie ohne Sonderfall verarbeitet.

- [ ] **Schritt 1: Das Vorschauskript anlegen**

Nach dem Muster aus CLAUDE.md. Wichtig: **windowed laufen lassen**, nicht headless — headless hat keinen Renderserver und erzeugt leere Bilder. Ein Dialog, der an `Main` hängt, braucht `Main` selbst, weil er `_main` in `_Ready` auflöst:

```csharp
// Main instanziieren, ein paar Frames warten, Spiel aufsetzen, dann:
// main.OptionenDialog.ShowDialog(...);
// await ein paar ProcessFrames;
// GetViewport().GetTexture().GetImage().SavePng("user://ansicht_OptionenDialog.png");
```

Zustand, den ein echtes Spiel erst erarbeiten müsste, direkt setzen (`werkstatt.SetEnabled(true)`, `haus.SetHausID(…)`, `SetRohstoffrechteXZuY(…)`) statt ihn zu erspielen — die Kaufwege verlangen Wohnsitz, Rechte und Taler.

- [ ] **Schritt 2: Die fehlenden Ansichten rendern**

Erwartete Kandidaten laut Spec: `OptionenDialog`, `ProfilDialog`, `BestenlisteDialog`, `CreditsDialog`, `DiagnoseDialog`, `SaveGameDialog`, `LoadGameDialog` — die genaue Liste ist das Ergebnis von Task 5 Schritt 4.

Ein windowed Lauf endet nur, wenn das Skript `GetTree().Quit()` ruft. Hängt er, das Anwendungslog lesen statt die Ausgabe zu filtern.

- [ ] **Schritt 3: Kuratierte Zustände für die erklärenden Bilder**

Für diese Seiten wird der Zustand gezielt hergestellt, weil das Bild etwas zeigen soll statt irgendetwas: Produktion einstellen, Verkauf/Export, Lagerraum, Kreditbuch, Ämterbewerbung, Gerichtsverhandlung, Erpressen, Duell, Privilegien, Ahnentafel, Testament, Spiel-Auftrag, Stadtinformationen, Abrechnung, Jahresbuch.

Braucht ein Bild eine Eingabe, den Knopf programmatisch drücken: `button.EmitSignal(BaseButton.SignalName.Pressed)`.

- [ ] **Schritt 4: Bilder übernehmen, Vorschaudateien löschen**

```bash
rm _preview_handbuch.cs _preview_handbuch.tscn _preview_handbuch.cs.uid 2>/dev/null
git status --short
```

Erwartet: nur neue Dateien unter `docs/ansichten/`, keine `_preview_*` mehr.

- [ ] **Schritt 5: Manifest ergänzen, aufbereiten, prüfen**

```bash
cd "D:/Projekte/C# Projekte/Conspiratio.Wiki"
python werkzeug/bilder_aufbereiten.py
mkdocs build --strict && python werkzeug/pruefe_ausgabe.py
```

- [ ] **Schritt 6: Commits in beiden Repos**

Erst im Godot-Repo (die Aufnahmen), dann im Wiki-Repo (Manifest und WebP).

---

### Task 8: Die Godot-Neuerungen schreiben

Der eigentliche Zweck des Handbuchs. Sieben Themenblöcke, jeder mit mindestens einem Bild. Reihenfolge frei, aber **je Block ein Commit** — so bleibt jeder für sich prüfbar.

**Files:**
- Create: `docs/client/index.md`, `docs/client/optionen-und-ton.md`, `docs/client/speichern-und-laden.md`, `docs/client/steuerung.md`, `docs/client/fehler-melden.md`, `docs/hauptmenue/auftraege-und-bestenliste.md`, `docs/hauptmenue/profile-und-statistik.md`, `docs/schreibstube/gerichtsverhandlung.md`, `docs/hinterzimmer/erpressen.md`, `docs/hinterzimmer/ki-aggression.md`, `docs/kirche/testament-und-erbfolge.md`, `docs/kirche/grabinschrift.md`
- Modify: `docs/schreibstube/privilegien.md` (Ahnentafel, Mätresse, Fechtunterricht, Duell), `docs/handel/produktion-von-waren.md` (Produktionsfertigkeit), `docs/handel/verkauf-und-export-von-waren.md` (Sättigungsrabatt), `docs/schreibstube/kontrahenten.md` (Beweislast), `docs/soeldner-raeuber/index.md` (Stützpunktverwaltung), `mkdocs.yml` (`nav`)

**Interfaces:**
- Consumes: die Kapitelstruktur aus Task 4, die Bilder aus Task 6 und 7.
- Produces: die vollständige `nav`; danach ist das Handbuch inhaltlich fertig.

**Quellen für den Inhalt** — nicht aus dem Gedächtnis schreiben:

| Thema | Wo die Regeln stehen |
|---|---|
| Gerichtsverhandlung | `GerichtDialog.cs`, Lib: `SammleVorwuerfe`, `AktiveSpionagen.GetDelikte()`, `BeweisStaerkeText` |
| Erpressen | Lib-Gesetz ohne Migration, Privileg-IDs `10100 + opferId`, `GetAmtsPrivilegien` |
| Duelle und Fechtunterricht | `DuellDialog.cs`, Lib `FechtDuellManager`; Privilegien `10002`/`10003`, Personenkarte Modus `14` |
| Ahnentafel | `AhnentafelDialog.cs`, `HumSpieler.GetAhnentafelListe()`, Privileg `10000` |
| Mätresse | Privileg `10001` |
| Spiel-Aufträge und Bestenliste | `AuftragSiegDialog.cs`, `BestenlisteDialog.cs`, `HighscoreManager` |
| Profile und Statistik | `ProfilDialog.cs`, `StatistikDialog.cs` |
| KI-Aggression | Lib `AggressionManager`; Einstellung `--aggressivitaet`, Vorgabe 50 |
| Sättigungsrabatt | `Stadt.GetRohstoffPreisVonIDX`, `Stadt.MaxAbschlagProzent`, `docs/saettigungsrabatt-sichtbar-konzept.md` |
| Produktionsfertigkeit | `docs/produktionsfertigkeit-konzept.md` |
| Steuerung | Eingabeaktion `ui_next_or_close` (rechte Maustaste oder Esc), Esc im Kontor öffnet das Menü |
| Fehler melden | `DiagnoseManager`, `DiagnoseDialog.cs` |

- [ ] **Schritt 1: Kapitel 7 „Der Client" schreiben**

Die fünf Seiten unter `docs/client/`. Grundlage ist das `ReadMe.md` des alten Wikis — aber **geprüft**, nicht übernommen: Auflösung ist beim Godot-Client 1600×900 (nicht 1024×768), der Speicherort der Spielstände und die Cheatbox sind gegen den Godot-Client zu prüfen. Was sich nicht belegen lässt, fällt weg statt geraten zu werden.

- [ ] **Schritt 2: Bauen, prüfen, committen**

```bash
mkdocs build --strict && python werkzeug/pruefe_ausgabe.py
```

Erwartet 0. Dann Commit des Blocks.

- [ ] **Schritt 3 bis 8: Die übrigen sechs Blöcke**

Je Block: schreiben → Bild aus dem Manifest einbinden → `nav` ergänzen → `mkdocs build --strict && python werkzeug/pruefe_ausgabe.py` → Commit. Die Blöcke sind: Hauptmenü (Aufträge, Bestenliste, Profile) — Schreibstube (Gerichtsverhandlung, Beweislast) — Privilegien (Ahnentafel, Mätresse, Fechtunterricht, Duell) — Handel (Sättigungsrabatt, Produktionsfertigkeit) — Hinterzimmer (Erpressen, KI-Aggression) — Kirche und Söldner (Testament, Grabinschrift, Stützpunktverwaltung).

---

### Task 9: Vollständigkeit zusagen

Die Prüfung, die verhindert, dass ein künftiges Feature stillschweigend undokumentiert bleibt.

**Files:**
- Modify: `werkzeug/pruefe_ausgabe.py`, `.github/workflows/pages.yml`

**Interfaces:**
- Consumes: `werkzeug/manifest.tsv`, die Dialogliste aus `Conspiratio.Godot/assets/scripts/Main.cs`.
- Produces: die letzte Zusage; danach ist die Testsuite vollständig.

- [ ] **Schritt 1: Die Dialogliste beschaffbar machen**

`Main.cs` liegt in einem anderen Repo, das in CI nicht ausgecheckt ist. Die Liste wird deshalb als `werkzeug/ansichten.txt` mitgeführt und von einem Skript aus `Main.cs` erzeugt; die Zusage liest die Datei. Das hält CI unabhängig und macht die Änderung sichtbar, wenn ein Dialog hinzukommt.

- [ ] **Schritt 2: Zusage schreiben und fehlschlagen sehen**

```python
@pruefung
def pruefe_keine_undokumentierte_ansicht() -> None:
    """Ein Dialog, den es im Client gibt und im Handbuch nicht, ist fehlende Doku."""
    import csv

    liste = WURZEL / "werkzeug" / "ansichten.txt"
    alle = {z.strip() for z in lies(liste).splitlines() if z.strip() and not z.startswith("#")}

    with (WURZEL / "werkzeug" / "manifest.tsv").open(encoding="utf-8", newline="") as datei:
        dokumentiert = {z["Ansicht"] for z in csv.DictReader(datei, delimiter="\t")}

    for ansicht in sorted(alle - dokumentiert):
        pruefe(False, f"Ansicht {ansicht} kommt im Handbuch nicht vor")
```

```bash
mkdocs build --strict && python werkzeug/pruefe_ausgabe.py
```

Erwartet: eine Liste der noch nicht dokumentierten Ansichten.

- [ ] **Schritt 3: Die Lücken schließen oder begründet ausnehmen**

Nicht jede Ansicht gehört ins Handbuch — `CheatDialog`, `YesNoDialog`, `TextDialog`, `NaechsterSpielerDialog` sind Hilfsmittel ohne eigenen Erklärwert. Solche Ansichten kommen mit einem Kommentar (`# begründet ausgenommen: …`) in `werkzeug/ansichten.txt` und werden von der Zusage übersprungen. **Jede** Ausnahme braucht eine Begründung in der Datei — sonst ist die Zusage nur noch Dekoration.

- [ ] **Schritt 4: Prüfen und committen**

```bash
mkdocs build --strict && python werkzeug/pruefe_ausgabe.py
```

Erwartet 0.

---

### Task 10: Die Website auf das Handbuch zeigen lassen

**Files:**
- Modify: `_data/navigation.yml` im Repo `conspiratio.github.io`

**Interfaces:**
- Consumes: die veröffentlichte Adresse aus Task 1.
- Produces: nichts, worauf weitere Aufgaben aufsetzen — das ist der Abschluss.

- [ ] **Schritt 1: Das Repo auschecken und den Zweig anlegen**

Dort ist `main` geschützt: Ein eigener Pull Request lässt sich nicht selbst freigeben, gemergt wird mit `--admin`.

```bash
cd "D:/Projekte/C# Projekte"
git clone https://github.com/Conspiratio/conspiratio.github.io.git
cd conspiratio.github.io
git switch -c feature/handbuch-verlinken
```

- [ ] **Schritt 2: Den Menüpunkt umhängen**

In `_data/navigation.yml` steht bereits ein Eintrag „Handbuch", der aufs alte Wiki zeigt, samt Kommentar über die künftige Adresse. Ziel auf `https://conspiratio.github.io/Conspiratio.Wiki/` ändern, `extern: true` beibehalten, den nun überholten Kommentar durch einen ersetzen, der den Stand beschreibt — und, falls gewünscht, einen zweiten Eintrag für das WinForms-Handbuch. Diese Entscheidung trifft der Eigentümer; ohne seine Antwort nur den einen Eintrag umhängen.

- [ ] **Schritt 3: Örtlich bauen und prüfen**

Docker Desktop muss laufen.

```bash
powershell -File werkzeug/bauen.ps1
python werkzeug/pruefe_ausgabe.py
```

Erwartet: alle Zusagen der Website erfüllt.

- [ ] **Schritt 4: Pull Request und Merge**

```bash
git add _data/navigation.yml
git commit -F - <<'EOF'
Menüpunkt „Handbuch" auf das neue Godot-Handbuch gelegt

Co-Authored-By: Claude Opus 5 <noreply@anthropic.com>
EOF
git push -u origin feature/handbuch-verlinken
gh pr create --fill
```

Den Merge (`gh pr merge <n> --merge --admin`) dem Eigentümer überlassen oder ausdrücklich erbitten — es ist eine Änderung an der öffentlichen Website.

- [ ] **Schritt 5: Abnahme gegen die Erfolgskriterien des Specs**

Die acht Kriterien aus Kapitel 8 des Specs einzeln durchgehen und das Ergebnis berichten. Kein Kriterium als erfüllt melden, ohne es geprüft zu haben.

---

## Bekannte Stolpersteine

Aus CLAUDE.md beider Repos, hier gebündelt, weil jeder davon in dieser Arbeit schon einmal Zeit gekostet hat:

- **Der windowed Godot-Lauf endet nur, wenn das Skript `GetTree().Quit()` ruft.** Hängt er, die Ausgabe **nicht** durch `head`/`grep` leiten — das blockiert und zeigt nichts. Stattdessen `%APPDATA%\Godot\app_userdata\Conspiratio.Godot\logs\conspiratio.log` lesen. Hängengebliebene Läufe: `Get-Process -Name "Godot_v4.7.1-stable_mono_win64" | Stop-Process -Force`.
- **`godot --import` schreibt die Einrückung in `CLAUDE.md` um** — reproduzierbar, immer nur Leerraum. Mit `git diff -w --stat CLAUDE.md` bestätigen, dass nur Leerraum betroffen ist, dann `git checkout -- CLAUDE.md`.
- **Headless erzeugt keine Bilder.** Der Dummy-Treiber zeichnet nicht; jede Bildaufnahme braucht einen echten Renderer.
- **Zeilenenden sind gemischt**, auch innerhalb einer Dateiart. Mit `newline=""` lesen und schreiben; danach `git diff --stat` prüfen — ein Diff über die ganze Datei heißt, die Zeilenenden sind umgekippt.
- **Python-Skripte in eine Datei schreiben, nicht als Heredoc einspeisen**: Umlaute kommen zerlegt an, und ein einfacher Backslash wird eine Ebene gefressen.
- **`mkdocs build --strict`** ist die schärfste Waffe gegen tote Verweise und vergessene `nav`-Einträge — immer mit `--strict` bauen, auch örtlich.
