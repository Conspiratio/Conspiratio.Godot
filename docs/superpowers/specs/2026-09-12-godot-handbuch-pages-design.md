# Spielerhandbuch zum Godot-Client als GitHub-Pages-Seite

Stand: 2026-09-12

## 1. Ziel und Abgrenzung

Das bestehende Spielerwiki (<https://github.com/Conspiratio/Conspiratio.Wiki/wiki>) beschreibt den
WinForms-Client. Es bleibt unverändert bestehen. Daneben entsteht ein **zweites, eigenständiges
Handbuch für den Godot-Client** als statische Webseite: mit Screenshots aus dem laufenden Client und
Kapiteln zu allen Neuerungen, die es im WinForms-Client nicht gibt.

Beide sind dauerhaft parallel erreichbar und werden getrennt gepflegt. Bewusst in Kauf genommen wird
die Redundanz der reinen Regelseiten — Produktion, Ämter, Gesetze und Titel gelten in beiden Clients
gleichermaßen und stehen künftig doppelt.

**Nicht Gegenstand dieses Spec:**

- Das Wiki des Repos `Conspiratio.Godot`. Es bleibt der **Entwicklerdokumentation** vorbehalten,
  wie beim WinForms-Client.
- Eine Umstellung oder Migration des bestehenden WinForms-Wikis.
- Eine englische Fassung.
- Ein Versionsumschalter zwischen beiden Handbüchern (technisch später über `mike` nachrüstbar,
  jetzt nicht gebaut).

## 2. Warum GitHub Pages und nicht ein zweites Wiki

Ein GitHub-Wiki rendert ausschließlich den Default-Branch seines Repos. Es gibt weder einen
Branch-Umschalter in der Oberfläche noch eine Einstellung, den Default-Branch des Wikis zu wechseln
— parallele Fassungen über Branches sind also grundsätzlich nicht möglich. Das Wiki des
Godot-Repos wäre technisch ein Weg gewesen, ist aber für die Entwicklerdokumentation reserviert.
Pages ist damit der einzig verbleibende und zugleich der leistungsfähigere Weg: Volltextsuche,
Seitenbaum, freie Gestaltung, und Versionierung später nachrüstbar.

## 3. Ort und Veröffentlichung

| | |
|---|---|
| Repo | `Conspiratio/Conspiratio.Wiki` (Beschreibung: „Enthält die Dokumentation für die Spieler") |
| Default-Branch | `main` |
| Pages-Quelle | GitHub Actions (nicht „Deploy from a branch") |
| Quellverzeichnis | `docs/` im Repo-Root |
| URL | `https://conspiratio.github.io/Conspiratio.Wiki/` |
| Lizenz | GPL-3.0, wie das Repo |

Im selben Repo liegen dann nebeneinander: das WinForms-Handbuch als **Wiki**
(`Conspiratio.Wiki.wiki.git`, unangetastet) und das Godot-Handbuch als **Pages-Seite**. Kein neues
Repo nötig.

Eine spätere Umstellung auf eine eigene Domain (z. B. `handbuch.conspiratio.net`) ist ein CNAME-Eintrag
plus DNS und wird hier nicht mitgebaut.

### Verknüpfung mit der Website

In `_data/navigation.yml` des Repos `conspiratio.github.io` steht bereits ein Menüpunkt **„Handbuch"**,
der derzeit aufs alte Wiki zeigt; der Kommentar daneben nennt genau diese künftige Adresse. Sobald das
Handbuch steht, wird das Ziel auf `https://conspiratio.github.io/Conspiratio.Wiki/` umgehängt. Das ist
eine Einzeiler-Änderung in einem anderen Repo — dort ist `main` geschützt, also über einen Pull Request
(`gh pr merge <n> --merge --admin`). Ob zusätzlich das alte Wiki als „Handbuch zum bisherigen Client"
daneben verlinkt wird, entscheidet der Eigentümer.

### Manuelle Voraussetzungen

Zwei Schritte kann nur der Repo-Eigentümer ausführen, beide einmalig:

1. In `Conspiratio.Wiki` → Settings → Pages → Source auf **„GitHub Actions"** stellen.
2. Prüfen, dass Actions für das Repo aktiviert sind und Schreibrechte auf Pages haben
   (`permissions: pages: write, id-token: write` im Workflow deckt das ab).

## 4. Gliederung

Die Nummerierung des bestehenden Wikis wird übernommen — sie bildet bereits die Kontor-Bereiche ab und
entspricht damit genau den Bereichen, die der Client kennt (`AreaSchreibstube`, `AreaHandel`,
`AreaHinterzimmer`, `AreaKirche`, `AreaKampf`). Die Godot-Neuerungen werden in die bestehenden Kapitel
eingeordnet statt in einen Anhang gedrängt:

| Kapitel | übernommen | neu für Godot |
|---|---|---|
| 1 Hauptmenü | Spielstart, Spieleranlage | Spiel-Aufträge und Bestenliste, Profile / spielübergreifende Statistik |
| 2 Schreibstube | Ämter, Bewerbung, Gesetze, Kredite, Titel | Gerichtsverhandlung (Beweise, Aussage, Zeugen, Bestechung, Plädoyers), Kontrahenten-Übersicht mit Beweislast |
| 2.1.2 Privilegien | Privilegienliste | Ahnentafel, Mätresse, Fechtunterricht, Duell, „Eigene Privilegien" |
| 3 Handel | Städte, Produktion, Wohnsitze, Verkauf/Export | Sättigungsrabatt, Lagerraum, Produktionsfertigkeit |
| 4 Hinterzimmer | Beziehungen, Spionage | Erpressen, Beweisstärken, KI-Aggression (Sabotage, Anschwärzen) |
| 5 Kirche | Kirchgang, Stiftungen | Testament und Erbfolge, Grabinschrift |
| 6 Söldner & Räuber | Räuberlager, Zollburgen | Stützpunktverwaltung |
| **7 Der Client** (neu) | — | Optionen und Ton, Speichern/Laden, Steuerung (Rechtsklick / `ui_next_or_close`, Esc), Fehlermeldung, Auflösung 1600×900 |

Kapitel 7 ist der einzige strukturelle Zuwachs. Dorthin wandert alles, was im WinForms-`ReadMe.md`
steht und im Godot-Client anders ist.

**Tonfall bleibt:** Ihr-Anrede, mittelalterliches Register, ein Zitat am Seitenanfang — wie in den
bestehenden Seiten.

### Dateinamen

Die Wiki-Dateinamen (`3.3.2-Produktion-von-Waren.md`) enthalten Umlaute und Punkte und taugen nicht als
URL-Slugs. Im Pages-Verzeichnis daher ASCII-Slugs ohne Nummernpräfix
(`handel/produktion-von-waren.md`); die Reihenfolge und die sichtbaren Titel stehen in der `nav` der
`mkdocs.yml`, nicht im Dateinamen. Das entkoppelt Gliederung von Dateiumbenennungen.

## 5. Technik

**Generator: MkDocs mit dem Material-Theme.** Begründung: Die bestehenden Markdown-Seiten sind fast
unverändert übernehmbar, Volltextsuche und Seitenbaum kommen mit — bei über 30 Seiten der eigentliche
Gewinn gegenüber dem Wiki — und eine spätere Versionierung ist über `mike` nachrüstbar, ohne die
Quellen anzufassen.

### Verzeichnisstruktur im Repo `Conspiratio.Wiki`

```
mkdocs.yml
.github/workflows/pages.yml
docs/
  index.md
  hauptmenue/…
  schreibstube/…
  handel/…
  hinterzimmer/…
  kirche/…
  soeldner-raeuber/…
  client/…
  bilder/<kapitel>/<name>.png
  stylesheets/conspiratio.css
werkzeug/
  manifest.tsv
  bilder_aufbereiten.py
```

### Build

Ein Actions-Workflow auf Push nach `main`: `actions/checkout` → `actions/setup-python` →
`pip install mkdocs-material` → `mkdocs build` → `actions/upload-pages-artifact` →
`actions/deploy-pages`. Version von `mkdocs-material` wird gepinnt, damit ein Theme-Update die Seite
nicht unbemerkt umbaut.

### Aussehen

Maßgabe ist die **seit dem 12.09.2026 neu gebaute Website** conspiratio.net (Repo
`conspiratio.github.io`): eine Jekyll-Seite ohne Framework, deren gesamte Gestaltung über Custom
Properties auf `:root` in `assets/css/conspiratio.css` läuft. Das Handbuch übernimmt diese Werte
unverändert, damit der Wechsel von der Website ins Handbuch keinen Bruch ergibt.

**Farben** (aus der Website übernommen, nicht neu erfunden):

| Rolle | hell | dunkel |
|---|---|---|
| Grund | `#f7f3e9` | `#1b1a18` |
| Grund erhoben | `#fdfbf5` | `#252320` |
| Schrift | `#2b2822` | `#e9e6df` |
| Schrift leise | `#5d574c` | `#aba79f` |
| Akzent | `#8a5a12` | `#e0a84a` |
| Linie | `#e2dccc` | `#3a3733` |

**Schriften:** Zier (Überschriften) *Grenze Gotisch*, Fließtext *EB Garamond* — beide SIL OFL und im
Website-Repo bereits als woff2 vorhanden (`assets/schriften/`, geholt von
`werkzeug/schriften_holen.ps1`). Sie werden ins Handbuch-Repo kopiert und **selbst ausgeliefert**;
in der `mkdocs.yml` daher `theme.font: false`, damit Material keine Google Fonts nachlädt. Das ist
auf der Website eine bewusste Entscheidung (Datenschutzseite) und wird hier nicht unterlaufen.

**Umsetzung:** `docs/stylesheets/conspiratio.css` bildet die obigen Werte auf die Material-Variablen
ab (`--md-default-bg-color`, `--md-typeset-color`, `--md-primary-fg-color`, `--md-accent-fg-color`,
`--md-typeset-a-color`). Material bringt mit `theme.palette` bereits einen Hell/Dunkel-Umschalter
mit; die beiden Schemata (`default` und `slate`) bekommen je einen der beiden Spaltenwerte oben.

**Nicht übernommen:** der Schriftschalter der Website (`[data-schrift="lesbar"]`, Atkinson
Hyperlegible). Material hat dafür keine Entsprechung, und der Nutzen steht nicht im Verhältnis zum
Aufwand einer eigenen Umschaltung. Falls er später gewünscht ist, ist es eine CSS-Regel plus ein
kleiner Umschalter — die Schrift läge ohnehin im Repo.

## 6. Bilder

### 6.1 Ausgangslage

Im Godot-Repo liegen unter `docs/ansichten/` bereits **91 Screenshots aus 35 Ansichten**, erzeugt vom
E2E-Treiber. Sie sind der Grundstock. Die 35 abgedeckten Ansichten sind im Wesentlichen der reguläre
Spielablauf (Mainmenu, Kontor, Stadt, Schreibstube, Kirche, Hinterzimmer, Weltkarte, Ämter,
Kredite, Häuser, Privilegien, Ahnentafel, Testament, Söldnerkarte …).

Es fehlen rund 30 Dialoge, darunter alle vier, die einen Spielzustand statt mehr Spieljahren brauchen
(`GerichtDialog`, `WahlDialog`, `StuetzpunktVerwalten`, `AuftragSiegDialog`), sowie Duell, Erpressung,
Kirchgang, Geburt, Hochzeit, Spieler- und Kindestod, Brautwerbung, Statistik, Profil, Optionen,
Bestenliste, Kartenspiel, Faktor, Rohstoffpreise, Stadtinformationen, Handelszertifikat, Schuldturm,
Schuldenprozess, Amtsenthebung, Untergebene, Beziehungen pflegen, Hofhaltung, Bauwerk stiften,
Konfessionslos, Speichern/Laden, Credits, Diagnose, Ämterebene.

### 6.2 Ernte

Zwei Läufe mit Renderer — **nicht headless**, der Dummy-Treiber zeichnet nicht und liefert schwarze
Bilder:

```bash
# Grundlauf: langer Ablauf, damit auch seltene Ereignisse auftreten
godot --path . "res://scenes/E2eTest.tscn" -- --jahre=25 --spieler=2 --bilder="$PWD/ernte"

# Zustandslauf: die vier Ansichten, die einen Spielzustand brauchen
godot --path . "res://scenes/E2eTest.tscn" -- --jahre=14 --spieler=1 --zustaende --bilder="$PWD/ernte"
```

Der Treiber benennt nach Knotennamen (`037_KreditbuchDialog_1.png`), die Zuordnung zur Handbuchseite
ist damit mechanisch.

### 6.3 Kuratierte Zustände

Was der Treiber liefert, ist echt, aber zufällig: leere Listen, Nullbeträge, beliebige Namen. Für die
Seiten, auf denen das Bild etwas **erklären** soll, wird der Zustand gezielt hergestellt — Spiel über
die Lib-Manager aufsetzen, Werte direkt setzen (`werkstatt.SetEnabled(true)`, `haus.SetHausID(…)`),
Dialog öffnen, PNG schreiben; das `_preview_*`-Muster aus CLAUDE.md, die temporären Dateien danach
gelöscht.

Vorgesehen für: Produktion einstellen, Verkauf/Export, Lagerraum, Kreditbuch, Ämterbewerbung,
Gerichtsverhandlung, Erpressen, Duell, Privilegien, Ahnentafel, Testament, Spiel-Auftrag,
Stadtinformationen, Abrechnung, Jahresbuch. Für alle übrigen genügt die Ernte.

**Auffangregel:** Manche Ansichten erreicht der Treiber von sich aus nie, weil sie nicht im
Spielablauf liegen (Optionen, Profil, Bestenliste, Credits, Diagnose, Speichern/Laden). Was nach
beiden Ernteläufen fehlt, wird ebenfalls per `_preview_*`-Render erzeugt. Damit gilt ausnahmslos:
jede dokumentierte Ansicht hat ein Bild, entweder aus der Ernte oder aus einem Render.

### 6.4 Aufbereitung

`werkzeug/bilder_aufbereiten.py`, gesteuert durch `werkzeug/manifest.tsv` mit den Spalten
`Ansichtsname`, `Zielname`, `Seite`, `Modus`:

- **Modus `voll`** — Bildschirme (Kontor, Stadt, Weltkarte, Kirche, Schreibstube, Hinterzimmer,
  Söldnerkarte) bleiben vollflächig.
- **Modus `dialog`** — Dialoge werden auf das Pergament beschnitten, ermittelt über die Bounding-Box
  der hellen Fläche. Ohne das schwimmt ein kleiner Dialog in viel schwarzem Hintergrund.
- Anschließend Skalierung auf **1000 px Breite und Ausgabe als WebP** (Qualität 82) — dieselben Werte
  wie auf der Website, damit Handbuch und Galerie gleich aussehen und gleich wiegen. 68 Bilder in
  1600×900 als PNG wären sonst zweistellige Megabyte im Repo.

**Vorlage ist ein bereits vorhandenes Skript.** Im Website-Repo leistet
`werkzeug/bilder_aufbereiten.py` genau das schon für die Galerie — und speist sich dabei bereits aus
`Conspiratio.Godot/docs/ansichten/`: Aufnahmen werden nach Motiv benannt in `rohbilder/godot/` gelegt
(in `.gitignore`), auf 1000 px WebP gebracht und nach `_data/bilder.yml` geschrieben. Das
Handbuch-Skript übernimmt Aufbau und Konventionen dieses Skripts, ergänzt um den Pergament-Zuschnitt
und das Manifest. Insbesondere übernommen wird die Regel: **Alternativtexte stehen im Skript, und ein
Motiv ohne Alternativtext wird absichtlich nicht aufbereitet.**

Pillow ist dafür ausreichend und in der Umgebung vorhanden.

### 6.5 Erneuerung und Prüfung

Bei Layoutänderungen: Ernte wiederholen, Skript erneut laufen lassen — alle Bilder sind aktuell.

Dasselbe Skript meldet zwei Fälle als Fehler und macht damit die Vollständigkeitsprüfung aus Kapitel 4
ausführbar:

1. **Manifest-Eintrag ohne Quellbild** — Ansicht umbenannt, verschwunden oder vom Treiber nicht mehr
   erreicht. Das Handbuch zeigt sonst ein veraltetes Bild.
2. **Geschossene Ansicht ohne Manifest-Eintrag** — ein Dialog existiert im Client und kommt im
   Handbuch nicht vor. Das ist der Regelfall bei neuen Features und der eigentliche Zweck der Prüfung.

Nicht automatisiert wird die Auswahl, *welches* der mehreren Bilder einer Ansicht genommen wird. Das
ist eine Sichtungsentscheidung; sie wandert einmal ins Manifest und steht dann.

## 7. Abgrenzung der Repos

| Was | Wo |
|---|---|
| Handbuchtexte, Bilder, `mkdocs.yml`, Pages-Workflow, Manifest, Aufbereitungsskript | `Conspiratio.Wiki` |
| E2E-Treiber und seine `--bilder`-Ernte, `_preview_*`-Skripte | `Conspiratio.Godot` |
| WinForms-Handbuch | Wiki von `Conspiratio.Wiki` (unverändert) |
| Entwicklerdokumentation zum Godot-Client | Wiki von `Conspiratio.Godot` |

Die Ernte wird also im Godot-Repo erzeugt und als aufbereitete Bilder ins Wiki-Repo übernommen. Eine
automatische Kopplung zwischen den Repos gibt es bewusst nicht — der Schritt ist selten und soll
gesichtet werden.

## 8. Erfolgskriterien

1. `https://conspiratio.github.io/Conspiratio.Wiki/` ist erreichbar, hat Suche und einen Seitenbaum
   über alle sieben Kapitel.
2. Jedes Kapitel aus Kapitel 4 dieses Spec existiert, die übernommenen Inhalte sind vollständig
   überführt.
3. Jede Godot-Neuerung aus der Tabelle hat einen eigenen Abschnitt mit mindestens einem Bild.
4. Das Prüfskript meldet keine undokumentierte Ansicht und keinen toten Manifest-Eintrag.
5. Das WinForms-Wiki ist unverändert und weiterhin erreichbar.
6. Jedes Bild hat einen Alternativtext; ohne einen solchen wird es gar nicht erst aufbereitet.
7. Beide Themen (hell und dunkel) erfüllen den WCAG-Kontrast — dieselbe Zusage, die das Prüfskript der
   Website für deren Farben macht.
8. Der Menüpunkt „Handbuch" auf conspiratio.net zeigt auf das neue Handbuch.

## 9. Offene Punkte

- Die Reihenfolge der Umsetzung (erst Gerüst und Übernahme, dann Neuerungen, dann Bilder — oder
  kapitelweise vollständig) wird im Implementierungsplan festgelegt.
- Ob das Handbuch von conspiratio.net aus verlinkt wird, ist eine Änderung am Repo
  `conspiratio.github.io` und nicht Teil dieses Spec.
