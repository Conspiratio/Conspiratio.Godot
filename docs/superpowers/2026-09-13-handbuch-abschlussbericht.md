# Godot-Spielerhandbuch — Abschlussbericht

Sitzung vom 12./13.09.2026. Plan: [`plans/2026-09-12-godot-handbuch-pages.md`](plans/2026-09-12-godot-handbuch-pages.md),
Entwurf: [`specs/2026-09-12-godot-handbuch-pages-design.md`](specs/2026-09-12-godot-handbuch-pages-design.md).

## Das Ergebnis

**<https://conspiratio.net/Conspiratio.Wiki/>** — das Spielerhandbuch zum Godot-Client, live.

- **36 Seiten** in sieben Kapiteln, **49 Bilder** aus dem laufenden Spiel
- Im Aussehen der Website: dieselben Farben, dieselben Schriften, Hell/Dunkel-Umschalter
- Volltextsuche über 207 Einträge, Seitenbaum über alle Kapitel
- **Zehn Zusagen** als Testsuite, die in CI die Veröffentlichung blockiert, wenn eine verletzt ist

Das Wiki zum WinForms-Client ist unverändert und weiterhin erreichbar.

### Was neu geschrieben wurde

Das alte Wiki beschrieb den WinForms-Client. Übernommen wurden 23 Seiten; neu entstanden sind die
Kapitel zu allem, was es dort nicht gab:

| Kapitel | Inhalt |
|---|---|
| 7 Der Client (neu) | Steuerung, Optionen und Ton, Speichern und Laden, Fehler melden |
| 1 Hauptmenü | Spiel-Aufträge und Bestenliste, Profile und spielübergreifende Statistik |
| 2 Schreibstube | Gerichtsverhandlung, Beweislast, Ahnentafel, Mätresse, Fechtunterricht, Duell |
| 3 Handel | Sättigungsrabatt, Produktionsfertigkeit |
| 4 Hinterzimmer | Erpressen, KI-Aggression (Sabotage, Anschwärzen) |
| 5 Kirche | Testament und Erbfolge, Grabinschrift |
| 6 Söldner und Räuber | Stützpunktverwaltung |

### Drei Lücken des alten Wikis, geschlossen

Beim Überführen fiel auf, dass das alte Wiki seit Jahren mit Löchern ausgeliefert wurde:

- „Die Vergabe der Titel ist abhängig von **XXX**." — jetzt aus der Lib belegt.
- „die geltende Umsatzsteuer (muss auf **XXX** je Runde entrichtet werden)" — jetzt belegt.
- „die Kriminaliät ( macht **XXX**)" — jetzt belegt, samt Tippfehler.
- Dazu eine stehengebliebene Autorennotiz „**--> richtig???**" und eine **verstümmelte Titelliste**,
  die vier Einträge führte, darunter wörtlich ein „x". Sie hat jetzt zehn Stufen mit Talerschwellen,
  Wohnsitz- und Stützpunktbedingungen, alle einzeln gegen die Lib geprüft.

## Was du entscheiden musst

1. **Pull Request #18 an der Website** — <https://github.com/Conspiratio/conspiratio.github.io/pull/18>
   Hängt den Menüpunkt „Handbuch" vom alten Wiki auf das neue Handbuch um. **Bewusst nicht gemergt**:
   Es ist eine Änderung an der öffentlichen Website. Offene Frage darin: ob zusätzlich ein zweiter
   Menüpunkt auf das alte Wiki zeigen soll, als Anleitung zum WinForms-Client.
2. **Sechs Befunde am Client** (siehe unten) — teils Einzeiler, einer eine Gestaltungsfrage.
3. **Der `.gitignore`-Eintrag `ernte/`** auf `feature/spielrunden-feedback`. `docs/ansichten/` ist dort
   längst ignoriert; nur der Ordner des dokumentierten Ernte-Aufrufs fehlt. Der Auto-Mode-Classifier
   hat mir `git switch` verweigert, deshalb offen. Einzeiler.

## Sechs Befunde am Client, gefunden beim Belegen

Keiner davon war Gegenstand des Auftrags; alle sind im Code verifiziert, keiner ist behoben.
Sie liegen als Aufgabenvorschlag `task_81a2fc7a` bereit.

1. **Die Erpressung ist im Spiel nicht auslösbar.** `ErpressungManager`, `ErpressungDialog`, der
   Kartenbildschirm und der Privilegienschalter existieren; `KontrahentenManager.PersonWasMachen` hat
   einen funktionsfähigen `case 5`. Aber `Hinterzimmer.cs` kennt nur fünf `Area*`-Einträge (Modi 0–4),
   und repo-weit ruft niemand den Modus 5 auf. Ein vollständig gebautes Feature ohne Eingang.
2. **Duelle über die Schaltfläche „Liste" kommen nie zustande.** `KontrahentenDialog.ModusUebersicht`
   ist `14` — dieselbe Zahl wie der Duellmodus. `Weltkarte.OnListePressed` reicht den Modus weiter,
   `OnKontrahentPressed` biegt bei `14` in die Detailanzeige ab, statt `PersonWasMachen(id, 14)` zu
   rufen. Der Weg über die Ämterebene ist nicht betroffen.
3. **Ein Werkstattplatz, den niemand sehen kann.** `Stadt.cs:277-285` blendet einen Platz aus, wenn
   `rohstoffId > MaxRohstoffIcons` (20). Crowbrigdes sechster Platz hat ID 21 — er existiert nach
   `AnzahlWerkstaetten = 6`, wird aber nie angezeigt.
4. **Die Beweislast wird nirgends angezeigt.** `GerichtsverhandlungManager.GetBeweise()` existiert in
   der Lib und wird von `GerichtDialog.cs` nie aufgerufen, obwohl die Beweispunkte über Schuldspruch
   und Strafmaß mitbestimmen.
5. **Der E2E-Treiber schießt bei `StuetzpunktVerwalten` kein Bild.** `OeffneStuetzpunktVerwaltung`
   (`E2eTreiber.Zustaende.cs`, ~440–472) wartet auf die Ansicht und protokolliert sie, ruft aber nie
   `Schiesse(...)` — anders als der generische Pfad in `E2eTreiber.Bereiche.cs:379`. Die Ansicht fehlt
   deshalb auch im `ansichten`-Artefakt von CI.
6. **Ein veralteter Kommentar, der in die Irre führt.** Der XML-Kommentar über
   `Kontor.ZeigeFamilienereignisse()` (Zeile 1023) sagt „Zeigt **zu Zugbeginn** die Familienereignisse";
   die Aufrufkette läuft aber `BeendeZug()` → `ZeigeZugnachrichten()` → `ZeigeFamilienereignisse()`.
   Ein Prüfer hat dem Kommentar geglaubt und sich geirrt.

Dazu ein siebter, kleinerer: Der Hilfe-Knopf im Hauptmenü (`Mainmenu.cs:95`) verlinkt weiterhin das
alte Wiki. Und ein Layoutfehler: In `BauwerkStiftenDialog` überlappt der Erklärtext den Knopf
„Stadt: &lt;Name&gt;", unabhängig vom Spielzustand.

## Entscheidungen, die ich in deiner Abwesenheit getroffen habe

Jede mit dem, was sie kostet, falls sie falsch war.

| | Entscheidung | Kosten, falls falsch |
|---|---|---|
| A | `conspiratio.css` schon in Aufgabe 1 anlegen, damit `--strict` nicht an der fehlenden Datei scheitert | ein Commit einer fast leeren Datei |
| B | Die neun Ämtertafeln laufen durch dieselbe Bildaufbereitung; Manifest bekommt eine Spalte `Quelle` | eine Spalte zu viel im Manifest |
| C | Die 134 MB Screenshot-Ernte **nicht** ins Godot-Repo committen, sondern ignorieren | wer neu aufbereiten will, muss den Treiber selbst laufen lassen |
| C2 | Den `--import`-Lauf weglassen, da die Ernte nicht versioniert wird | einmal importieren, falls die PNG doch im Editor gebraucht werden |
| D | Die Alternativtext-Zusage bleibt streng; `aria-hidden` als zweiter Ausweg | ein dekoratives Bild braucht eine Rolle statt nur leerem `alt` |
| E | Die Zusage gegen externe Verweise sucht nur in `<link>`, `<script>`, `@import` | ein Verweis in einem anderen Element entginge ihr |
| F | Die Ämtertafeln vorübergehend als PNG übernehmen, damit jede Aufgabe grün baut | die PNG liegen zwei Aufgaben lang doppelt im Repo |
| G | Der Verweisprüfer liest den Basispfad aus `site_url` statt ihn fest einzutragen | ein Verweis auf eine fremde Basis würde gemeldet |
| H | Die `XXX`-Lücken des alten Wikis **jetzt** schließen statt später | eine inhaltliche Änderung fällt zwei Aufgaben früher an |
| I | `site_url` auf `conspiratio.net/Conspiratio.Wiki/` (kanonisch laut Pages-API) | Canonical-Verweise zeigen auf einen Host, der ohnehin weiterleitet |
| J | Ein Push gehört ab sofort zur Fertigstellung jeder Aufgabe | nichts; `main` ist dort ungeschützt |
| K | Die Ernte in einer **losgelösten Arbeitskopie** laufen lassen statt per Branchwechsel | 300 MB Scratch, danach entfernt |
| L | Pillow in dieselbe `requirements.txt` statt in eine zweite Datei | CI installiert eine Abhängigkeit, die es zum Bauen nicht braucht |
| M | Aufgabe 7 schlägt Manifestzeilen nur vor; eingetragen werden sie mit den Seiten | die Zuordnung entsteht eine Aufgabe später |
| N | Die Erpressen-Seite rein beschreibend, **ohne** den Hinweis, dass die Mechanik unerreichbar ist | ein Leser erfährt nicht, dass er sie heute nicht auslösen kann |
| O | Der ungeplant hinzugekommene Text bekommt dieselbe Belegprüfung wie die Kapitel | eine zusätzliche Prüfrunde |

**Die wichtigste davon ist N.** Dass die Erpressung nicht erreichbar ist, steht **nicht** im Handbuch.
Ob dein Handbuch einen Fehler deines Spiels ausweist, gehört dir — die beschreibende Fassung stimmt in
beiden Fällen. Wenn du den Eingang nachrüstest, bleibt die Seite richtig, wie sie ist.

## Was die Prüfungen gefunden haben

Jede Aufgabe lief durch eine zweite Instanz, die Belege im Code nachlas statt sie zu glauben. Das hat
sich gelohnt:

- **Zwei falsche Regelaussagen** in Text, der bereits live stand: eine erfundene Taler-Voraussetzung
  beim Faktor (`FaktorManager.StelleAn()` kennt gar keine) und eine richtungsverkehrte Zeitangabe zur
  Jahresabrechnung („zu Beginn des Jahres" statt am Zugende).
- **Eine Handlungsanweisung ins Leere**: Die Erpressen-Seite forderte den Leser auf, über die Landkarte
  ein Ziel zu wählen — auf einem Weg, den es nicht gibt.
- **Ein Test, der die falsche Frage stellte**: Zehn Zusagen liefen grün, während **24 von 49 Bildern**
  auf keiner Seite erschienen. Die Zusage prüfte, ob Bild und Seite existieren, nicht ob die Seite das
  Bild zeigt. Beides ist behoben.
- **Eine Zahl, die niemand nachgezählt hatte**: „sechs Kästchen" in einer Bildunterschrift, während das
  Bild fünf zeigt — woraus sich Befund 3 oben ergab.

## Aufräumen

Die losgelöste Arbeitskopie im Scratchpad (~300 MB) und der lokale Vorschauserver sind entfernt.
Die Screenshot-Ernte (`docs/ansichten/`, 126 PNG) bleibt unversioniert im Arbeitsbaum liegen —
sie ist Zwischenmaterial und jederzeit neu erzeugbar.
