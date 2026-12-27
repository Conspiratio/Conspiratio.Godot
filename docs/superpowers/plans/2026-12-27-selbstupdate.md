# Selbstupdate — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Das Spiel findet beim Start neue Versionen auf GitHub und spielt sie unter Windows und Linux auf Wunsch selbst ein; auf dem Mac verweist es auf die Downloadseite.

**Architecture:** Zwei Klassen ohne Szenenbezug tragen die Regeln: `UpdateSuche` (Release-Liste auswerten) und `UpdateInstallation` (Dateien prüfen, entpacken, tauschen). Das Autoload `UpdateManager` verbindet sie mit dem Netz und dem Neustart, `Mainmenu` und `UpdateDialog` zeigen das Ergebnis. Eine Probe im Release-Ablauf aktualisiert die fertigen Fassungen wirklich.

**Tech Stack:** Godot 4.7.1 (C#, .NET 8), GDScript-Tests in `tests/`, GitHub Actions, Bash und Python für die Probe.

**Spec:** [docs/superpowers/specs/2026-12-27-selbstupdate-design.md](../specs/2026-12-27-selbstupdate-design.md)

## Global Constraints

- UI-Texte, Kommentare, Bezeichner und Commits auf **Deutsch**. Die Lib bleibt unberührt.
- Branch `feature/selbstupdate` von `origin/main`. Ein Commit je Task, **nichts pushen**. Nachricht per Heredoc, letzte Zeile `Co-Authored-By: Claude Opus 5.6 <noreply@anthropic.com>`.
- **Außerhalb der exportierten Fassung wird nie eine Datei getauscht oder aufgeräumt.** `OS.GetExecutablePath()` zeigt im Editor auf Godot selbst. Schranke: `OS.HasFeature("template")`.
- Fehler bei der Suche nur mit `GD.Print`. Der Smoke-Test in `build.yml` schlägt bei jedem `ERROR:` an.
- HTTP und SHA-256 nur über Godot (`HttpRequest`, `FileAccess.GetSha256`), nicht über .NET.
- Zeilenenden je Datei vorher messen (`.tscn`, `project.godot`, Workflows: CRLF; `tests/*.gd`: LF). Neue `.cs.uid`-Dateien nach `--import` mit einchecken, die Einrückungsänderung an `CLAUDE.md` verwerfen.
- `$GODOT` steht für `"/c/Program Files (x86)/Godot_v4.7.1-stable_mono_win64/Godot_v4.7.1-stable_mono_win64_console.exe"`.

## Vorab gemessen (2026-12-27, Godot 4.7.1)

Diese Werte sind ausprobiert und müssen nicht neu entschieden werden:

| Frage | Ergebnis |
|---|---|
| Neustart | Windows: `OS.SetRestartOnExit`. Linux: `OS.CreateProcess` mit dem **vor** dem Umbenennen gemerkten Pfad |
| Startparameter in der exportierten Fassung | `OS.GetCmdlineArgs()` verschweigt verbrauchte wie `--rendering-method`. Windows: `Environment.GetCommandLineArgs()` ist vollständig. Linux: beide leer, nur `/proc/self/cmdline` stimmt |
| `HttpRequest` mit `UseThreads = true` | Abbruch wartet auf den nächsten Datenblock und meldet danach doch Erfolg; `Timeout` greift nicht. Nicht verwenden |
| Ohne Thread, `DownloadChunkSize = 1048576` | 240 MB in 4 s bei 60 Bildern/s (Vorgabe 65536: 4 MB/s). `Timeout` gilt für den **ganzen** Download. `CancelRequest()` wirkt sofort, meldet aber **kein** `RequestCompleted` |
| `override.cfg` neben dem Spiel | ändert Startszene, `config/version`, Benutzerordner und eigene Einstellungen |
| GDScript-Tests | können statische und normale C#-Methoden aufrufen und zurückgegebene `RefCounted`-Objekte lesen, aber keine Methoden mit `Task` |
| Hauptmenü | Von den Kindern von `Main` ist dort nur `Mainmenu` sichtbar |

## Review Focus

1. **Spiel liegt in einem schreibgeschützten Ordner** (etwa `C:\Programme`): Der Grund und die Downloadseite kommen, bevor ein Megabyte geladen ist. → Task 2
2. **Verbindung reißt ab oder hängt mitten im Laden**: nach spätestens 30 s Stillstand Schluss, alte Version unverändert. → Task 6
3. **Das Spiel läuft ein zweites Mal**: Unter Windows startet die neue Version dann nicht. Vor dem Laden ablehnen und das sagen. → Task 6
4. **Start mit `--rendering-method gl_compatibility`** (Rat aus den Release-Notizen): bleibt beim Neustart erhalten. → Tasks 2 und 6
5. **Umbenannte Programmdatei, Ordner mit Umlaut, Leerzeichen, Apostroph**: Name und Verknüpfungen bleiben gültig. → Task 2

---

### Task 1: Release-Liste auswerten

**Files:**
- Create: `assets/scripts/managers/UpdateAngebot.cs`, `assets/scripts/managers/UpdateSuche.cs`, `tests/update.gd`
- Modify: `.github/workflows/build.yml` (Schleife im Schritt „Menütests“)

**Interfaces — Produces** (Namespace `Conspiratio.Godot.assets.scripts.managers`):

```csharp
public partial class UpdateAngebot : RefCounted
{
	public string Version { get; set; }      // "0.9.2-godot-beta", ohne "v"
	public string Kurzversion { get; }        // "0.9.2"
	public string Seite { get; set; }        // html_url des Releases
	public string PaketUrl { get; set; }     // "" ohne passendes Paket
	public long Groesse { get; set; }        // Bytes
	public string Pruefsumme { get; set; }   // 64 Hex-Zeichen, klein, ohne "sha256:"
	public bool HatPaket { get; }
}

public partial class UpdateSuche : RefCounted
{
	public static bool IstLesbar(string version);
	public static int Vergleiche(string a, string b);   // -1, 0, 1; beide müssen lesbar sein
	public static UpdateAngebot Finde(string json, string eigeneVersion, string system); // null = kein Angebot
}
```

`system` ist der Wert von `OS.GetName()`. Regeln: führendes `v` ignorieren; drei Zahlen vergleichen, dann die Stufe aus dem Rest (enthält `alpha` < `beta` < `rc` < sonst). Vorabversion ist, was GitHub so markiert **oder** so heißt. Entwürfe übergehen. Paketname exakt `Conspiratio-<Version>-Windows.zip` bzw. `Conspiratio-<Version>-Linux.tar.gz`.

- [ ] **Step 1: Test schreiben.** `tests/update.gd` (`extends SceneTree`) nach dem Muster von `tests/main_menu.gd`: `Suche` per `load("res://assets/scripts/managers/UpdateSuche.cs")`, Hilfe `erwarte(bedingung: bool, was: String)` (meldet mit `push_error` und merkt den Fehler), eigener Benutzerordner, `CONSPIRATIO_SPIELSTAENDE`, Zeitgrenze 40 s, Exit-Code 1 bei Fehlern, sonst Ausgabe `Update checks passed.`

```gdscript
func paket(name: String, digest = "sha256:" + "a".repeat(64)) -> Dictionary:
	return {"name": name, "size": 243118034, "digest": digest, "browser_download_url": "https://example.invalid/" + name}

func release(tag: String, vorab := true, pakete := []) -> Dictionary:
	return {"tag_name": tag, "prerelease": vorab, "draft": false, "html_url": "https://example.invalid/" + tag, "assets": pakete}

func finde(releases: Array, eigene := "0.9.1-godot-beta", system := "Windows"):
	return Suche.Finde(JSON.stringify(releases), eigene, system)

func check_suche() -> void:
	erwarte(Suche.Vergleiche("0.9.10-godot-beta", "0.9.9-godot-beta") == 1, "0.9.10 ist neuer als 0.9.9")
	erwarte(Suche.Vergleiche("v0.9.1-godot-beta", "0.9.1-godot-beta") == 0, "Das v zaehlt nicht")
	erwarte(Suche.Vergleiche("1.0.0-godot", "1.0.0-godot-rc") == 1, "Fertig ist neuer als rc")
	erwarte(Suche.Vergleiche("1.0.0-godot-beta", "1.0.0-godot-rc") == -1, "beta ist aelter als rc")
	erwarte(Suche.Vergleiche("1.0.0-godot-alpha", "1.0.0-godot-beta") == -1, "alpha ist aelter als beta")

	erwarte(finde([release("v0.9.2-godot-beta"), release("v0.9.10-godot-beta"), release("v0.9.9-godot-beta")]).Version == "0.9.10-godot-beta", "Die hoechste Version zaehlt, nicht die erste")
	erwarte(finde([release("v0.9.1-godot-beta")]) == null, "Gleiche Version")
	erwarte(finde([release("v0.9.0-godot-beta")]) == null, "Aeltere Version")
	erwarte(finde([release("nightly"), release("v99999999999.0.0")]) == null, "Unlesbare Tags")
	erwarte(finde([release("v1.1.0-godot", true)], "1.0.0-godot") == null, "Markierte Vorabversion fuer fertige Version")
	erwarte(finde([release("v1.1.0-godot-beta", false)], "1.0.0-godot") == null, "Vorabversion dem Namen nach")
	erwarte(finde([release("v1.0.0-godot", false)]).Kurzversion == "1.0.0", "Beta-Spieler bekommen die fertige Version")
	var entwurf := release("v0.9.2-godot-beta")
	entwurf.draft = true
	erwarte(finde([entwurf]) == null, "Entwurf")

	var alle := [paket("Conspiratio-0.9.2-godot-beta-Windows.zip"), paket("Conspiratio-0.9.2-godot-beta-Linux.tar.gz"), paket("Conspiratio-0.9.2-godot-beta-macOS.zip")]
	var win = finde([release("v0.9.2-godot-beta", true, alle)])
	erwarte(win.HatPaket and win.PaketUrl.ends_with("-Windows.zip") and win.Groesse == 243118034 and win.Pruefsumme == "a".repeat(64), "Windows-Paket")
	erwarte(finde([release("v0.9.2-godot-beta", true, alle)], "0.9.1-godot-beta", "Linux").PaketUrl.ends_with("-Linux.tar.gz"), "Linux-Paket")
	erwarte(not finde([release("v0.9.2-godot-beta", true, alle)], "0.9.1-godot-beta", "macOS").HatPaket, "Kein Selbstupdate auf dem Mac")
	erwarte(not finde([release("v0.9.2-godot-beta")]).HatPaket, "Fehlendes Paket: nur Hinweis")
	for digest in [null, "", "md5:abc", "sha256:kurz"]:
		erwarte(not finde([release("v0.9.2-godot-beta", true, [paket("Conspiratio-0.9.2-godot-beta-Windows.zip", digest)])]).HatPaket, "Pruefsumme %s" % digest)

	for json in ["", "kaputt", "[]", "[1]", "{\"message\":\"API rate limit exceeded\"}"]:
		erwarte(Suche.Finde(json, "0.9.1-godot-beta", "Windows") == null, "Antwort: " + json)
```

- [ ] **Step 2: Fehlschlag prüfen.** `dotnet build && $GODOT --headless --path . --script tests/update.gd` → Fehler, `UpdateSuche.cs` fehlt.
- [ ] **Step 3: `UpdateAngebot` und `UpdateSuche` umsetzen** (`System.Text.Json.JsonDocument`; jede Abweichung von der erwarteten Form überspringt das Release oder ergibt `null`, nie eine Ausnahme).
- [ ] **Step 4: Test bestehen lassen.** Gleicher Befehl → `Update checks passed.`, Exit 0.
- [ ] **Step 5: `update` in die Testschleife von `build.yml` aufnehmen** (`for test in local_game_startup main_menu update; do`).
- [ ] **Step 6: Commit** „Selbstupdate: Release-Liste auswerten“, samt Entwurf und Plan.

---

### Task 2: Prüfen, entpacken, tauschen

**Files:**
- Create: `assets/scripts/managers/UpdateInstallation.cs`
- Test: `tests/update.gd`

**Interfaces — Produces:** alle Methoden statisch; Rückgabe `""` heißt Erfolg, sonst ein deutscher Satz für den Spieler. Keine wirft.

```csharp
public partial class UpdateInstallation : RefCounted
{
	public static string PruefeVoraussetzungen(string programm, string ladeOrdner, long paketGroesse);
	public static string Entpacke(string paket, string programm);  // schreibt programm + ".neu"
	public static string Tausche(string programm);                 // programm -> .alt, .neu -> programm
	public static void RaeumeAuf(string programm, string ladeOrdner);
	public static bool LaeuftMehrfach();
	public static string[] StarteParameter();                      // ohne den Programmpfad
}
```

- **Voraussetzungen:** Ladeordner anlegen, falls er fehlt. Probedatei im Spielordner anlegen und löschen; sonst Satz mit „nicht beschreibbar“. Freier Platz an **beiden** Orten mindestens `paketGroesse` + 1,1 × Größe der laufenden Programmdatei; sonst Satz mit „Speicherplatz“. Lässt sich der Platz nicht ermitteln (Netzlaufwerk), weitermachen.
- **Entpacken:** Die Endung des Pakets entscheidet. `.zip` → Eintrag `Conspiratio/Conspiratio.exe`, `.tar.gz` → `Conspiratio/Conspiratio.x86_64` (`System.Formats.Tar`). Sonst nichts schreiben. Unter Linux die Dateirechte der laufenden Datei übernehmen. Bei jedem Fehler `.neu` löschen.
- **Tauschen:** Vorhandene `.alt` zuerst löschen. Scheitert der zweite Umbenennungsschritt, den ersten zurücknehmen.
- **`LaeuftMehrfach`:** mehr als ein Prozess mit dem eigenen Prozessnamen.
- **`StarteParameter`:** Quellen siehe Messwerte.

- [ ] **Step 1: Test ergänzen.** Arbeitsordner `test_dir/Spiel mit Ümlaut & Leer'zeichen/`, Programmdatei `Mein Spiel.exe` mit Inhalt `alt`. ZIP mit `ZIPPacker`, tar.gz mit `OS.execute("tar", …)` in einem Ordner ohne Sonderzeichen bauen. Hilfen: `lies(pfad)` liefert den Text, `dateien(ordner)` die sortierten Dateinamen als `Array`; `zip_ohne_programm` enthält nur `LICENSE.txt`, `kein_zip` nur Text.

```gdscript
func check_installation() -> void:
	# ZIP mit: Conspiratio/Conspiratio.exe = "neu", Conspiratio/LICENSE.txt, ../boese.txt
	erwarte(Installation.Entpacke(zip, programm) == "", "ZIP entpacken")
	erwarte(lies(programm + ".neu") == "neu" and lies(programm) == "alt", "Entpackt wird daneben")
	erwarte(dateien(ordner) == ["Mein Spiel.exe", "Mein Spiel.exe.neu"], "Keine weiteren Dateien im Spielordner")
	erwarte(not FileAccess.file_exists(ordner.get_base_dir().path_join("boese.txt")), "Kein Ausbruch aus dem Ordner")
	erwarte(Installation.Tausche(programm) == "", "Tauschen")
	erwarte(lies(programm) == "neu" and lies(programm + ".alt") == "alt", "Name bleibt, alte Datei daneben")
	Installation.RaeumeAuf(programm, lade_ordner)
	erwarte(dateien(ordner) == ["Mein Spiel.exe"] and not DirAccess.dir_exists_absolute(lade_ordner), "Aufgeraeumt")
	Installation.RaeumeAuf(programm, lade_ordner) # Zweimal schadet nicht.

	erwarte(Installation.Tausche(programm) != "" and lies(programm) == "neu", "Ohne .neu bleibt die Datei an ihrem Platz")
	for kaputt in [zip_ohne_programm, kein_zip]:
		erwarte(Installation.Entpacke(kaputt, programm) != "" and dateien(ordner) == ["Mein Spiel.exe"], "Kaputtes Paket")
	erwarte(Installation.Entpacke(tar, programm) == "" and lies(programm + ".neu") == "neu", "tar.gz entpacken")

	erwarte(Installation.PruefeVoraussetzungen(programm, lade_ordner, 1000) == "", "Voraussetzungen erfuellt")
	erwarte("Speicherplatz" in Installation.PruefeVoraussetzungen(programm, lade_ordner, 1 << 60), "Zu wenig Platz")
	erwarte("--script" in Installation.StarteParameter(), "Startparameter vollstaendig")
	if OS.get_name() == "Linux":
		erwarte(FileAccess.get_unix_permissions(programm + ".neu") & 64 != 0, "Ausfuehrbar") # vorher programm auf 0755
		OS.execute("chmod", ["555", ordner])
		erwarte("nicht beschreibbar" in Installation.PruefeVoraussetzungen(programm, lade_ordner, 1000), "Schreibschutz")
		OS.execute("chmod", ["755", ordner])
	else:
		erwarte("nicht beschreibbar" in Installation.PruefeVoraussetzungen(ordner.path_join("fehlt/x.exe"), lade_ordner, 1000), "Ordner fehlt")
```

- [ ] **Step 2: Fehlschlag prüfen** (Befehl wie Task 1) → `UpdateInstallation.cs` fehlt.
- [ ] **Step 3: `UpdateInstallation` umsetzen.**
- [ ] **Step 4: Test bestehen lassen**, unter Windows lokal; den Linux-Zweig deckt die CI ab.
- [ ] **Step 5: Commit** „Selbstupdate: Paket entpacken und Programmdatei tauschen“.

---

### Task 3: Suche beim Start und Option

**Files:**
- Create: `assets/scripts/managers/UpdateManager.cs`, `scenes/managers/UpdateManager.tscn` (Muster `DiagnoseManager.tscn`)
- Modify: `project.godot` (`[autoload]`, nach `DiagnoseManager`), `assets/scripts/managers/ClientSettings.cs`, `assets/scripts/OptionenDialog.cs`, `scenes/dialogs/OptionenDialog.tscn`
- Test: `tests/update.gd`, `tests/main_menu.gd`

**Interfaces**
- Consumes: `UpdateSuche.Finde`, `UpdateInstallation.RaeumeAuf`
- Produces:

```csharp
// ClientSettings
public static bool NachUpdatesSuchen { get; set; }       // "optionen"/"nach_updates_suchen", Vorgabe true
public static string ZuletztGefragteVersion { get; set; } // "update"/"zuletzt_gefragt", Vorgabe ""

public partial class UpdateManager : Node
{
	public const string Standardquelle =
		"https://api.github.com/repos/Conspiratio/Conspiratio.Godot/releases?per_page=20";
	public static UpdateManager Instance { get; private set; }
	[Signal] public delegate void AngebotGefundenEventHandler();
	public UpdateAngebot Angebot { get; private set; }     // null = nichts Neues bekannt
	public void StarteSuche();                              // tut nichts bei leerer Quelle oder abgeschalteter Option
	public void VerarbeiteAntwort(string json);
}
```

Quelle ist die Projekteinstellung `conspiratio/update/quelle`. Fehlt sie, gilt in der exportierten Fassung `Standardquelle`, sonst `""`. `_Ready` merkt sich `OS.GetExecutablePath()`, räumt auf (nur exportiert) und ruft `StarteSuche()`. Anfrage: `Timeout = 10`, Kopfzeile `Accept: application/vnd.github+json`; alles außer Erfolg mit Code 200 nur protokollieren.

- [ ] **Step 1: Tests schreiben.** In `tests/update.gd`:

```gdscript
func check_manager() -> void:
	var manager := root.get_node("UpdateManager")
	erwarte(manager.Angebot == null, "Im Editor wird nicht gesucht")
	ProjectSettings.set_setting("conspiratio/update/quelle", "http://127.0.0.1:9/")
	manager.StarteSuche()
	await create_timer(3).timeout
	erwarte(manager.Angebot == null, "Ohne Netz bleibt es still")
	var gemeldet := [0]
	manager.AngebotGefunden.connect(func(): gemeldet[0] += 1)
	manager.VerarbeiteAntwort("kaputt")
	manager.VerarbeiteAntwort(JSON.stringify([release("v99.0.0-godot-beta")]))
	erwarte(gemeldet[0] == 1 and manager.Angebot.Version == "99.0.0-godot-beta", "Angebot gemeldet")
```

  In `tests/main_menu.gd`, `check_options()`: `CheckUpdates` ist beim ersten Öffnen an; nach `button_pressed = false` und erneutem Öffnen aus. Die vorhandenen Überlappungsprüfungen gelten ohne Änderung auch für das neunte Häkchen.
- [ ] **Step 2: Fehlschlag beider Tests prüfen.**
- [ ] **Step 3: `UpdateManager`, Autoload und `ClientSettings` umsetzen.**
- [ ] **Step 4: Option einbauen.** Letztes Häkchen in `VBoxChecks`: `CheckUpdates`, Text zweizeilig „Beim Start nach / neuer Version suchen“. Es braucht 76 px, frei sind 20. Deshalb: `Rahmen` `offset_top` −340 → −370, `offset_bottom` 343 → 373; `LabelAgg` 550/582 → 610/642; `SliderKiAggressivitaet` 594/622 → 654/682.
- [ ] **Step 5: `--import`, dann beide Tests und den Smoke-Test** (`$GODOT --headless --path . --quit "res://scenes/Main.tscn"`) → bestanden, keine `ERROR:`-Zeile.
- [ ] **Step 6: Commit** „Selbstupdate: Suche beim Start, abschaltbar in den Optionen“.

---

### Task 4: Hinweis im Hauptmenü

Behebt nebenbei einen vorhandenen Fehler: `Mainmenu._Ready` läuft vor `Main._Ready`, `SW.UI.YesNoQuestion` ist dort noch `null`. Die Frage nach dem letzten Absturz erscheint deshalb nie (nachgestellt: `NullReferenceException` in `BieteCrashMeldungAn`).

**Files:**
- Modify: `assets/scripts/Mainmenu.cs`, `scenes/Mainmenu.tscn`, `.github/workflows/build.yml`
- Create: `tests/crash_question.gd`
- Test: `tests/main_menu.gd`

**Interfaces**
- Consumes: `UpdateManager.Instance.Angebot`, `AngebotGefunden`, `ClientSettings.ZuletztGefragteVersion`
- Produces: Knoten `Mainmenu/LinkButtonUpdate`; `private async Task FrageNachUpdate()`, in die Task 5 den Dialog einhängt.

**Verhalten**
- `_Ready` ruft statt `BieteCrashMeldungAn()` ein `async void BegruesseSpieler()`: einen `ProcessFrame` warten, Absturzfrage abwarten, dann `ZeigeUpdateHinweis()`. Dieselbe Methode hängt an `AngebotGefunden`; in `_ExitTree` abmelden.
- `ZeigeUpdateHinweis()`: Mit Angebot die Zeile zeigen. Gefragt wird nur, wenn die Version noch nicht in `ZuletztGefragteVersion` steht **und** außer dem Menü kein Kind von `Main` sichtbar ist. Die Version erst merken, wenn die Frage wirklich erscheint.
- Zeile: `LinkButtonUpdate`, wie `LinkButtonVersion`, aber `offset_left = -7`, `offset_top = -67.2`, `offset_bottom = -40.2`, `visible = false`. Text „Neue Version 0.9.2 verfügbar“. Klick stellt die Frage erneut.
- Fragen (`MB` = Bytes / 1 000 000, gerundet):
  - mit Paket: „Conspiratio 0.9.2 ist erschienen (243 MB). Soll das Spiel die neue Version laden und danach neu starten?“ — „Ja, aktualisieren“ / „Später“
  - ohne Paket: „Conspiratio 0.9.2 ist erschienen. Wollt Ihr die Downloadseite öffnen?“ — „Ja, öffnen“ / „Später“, bei Ja `OS.ShellOpen(Seite)`

- [ ] **Step 1: Test `check_update_hint()` in `tests/main_menu.gd` schreiben.** Er übergibt `UpdateManager.VerarbeiteAntwort` ein Release `v99.0.0-godot-beta` mit Paketen für Windows und Linux und prüft der Reihe nach:
  1. Ohne Angebot ist `LinkButtonUpdate` unsichtbar.
  2. Offenes Optionsfenster beim Eintreffen: Zeile sichtbar, `YesNoDialog` nicht, `zuletzt_gefragt` leer.
  3. `Main.tscn` neu geladen: `YesNoDialog` sichtbar, Text enthält `99.0.0` und `243 MB`.
  4. „Später“, neu geladen: keine Frage, aber die Zeile; `zuletzt_gefragt` ist `99.0.0-godot-beta`.
  5. Klick auf die Zeile: Frage wieder da.
  6. `LinkButtonUpdate` überschneidet weder `LinkButtonVersion` noch `ButtonExit` (`Rect2.intersects`).
- [ ] **Step 2: Test `tests/crash_question.gd` schreiben.** Der Benutzerordner steht schon vor dem Skriptstart fest, deshalb legt ihn der Aufrufer an. Der Test bricht mit Fehler ab, wenn `user://diagnose/crash/last-crash.txt` fehlt. Sonst: Angebot übergeben, `Main.tscn` laden, die Absturzfrage („Beim letzten Start“) ist sichtbar; „Nein, verwerfen“ → Datei gelöscht, danach erscheint die Update-Frage.

```bash
# lokal unter Windows; in build.yml: XDG_DATA_HOME="$RUNNER_TEMP/absturz", Unterordner godot/app_userdata/…
D="$SCRATCH/absturz"; mkdir -p "$D/Godot/app_userdata/Conspiratio.Godot/diagnose/crash"
echo Test > "$D/Godot/app_userdata/Conspiratio.Godot/diagnose/crash/last-crash.txt"
APPDATA="$D" CONSPIRATIO_SPIELSTAENDE="$D" $GODOT --headless --path . --script tests/crash_question.gd
```

- [ ] **Step 3: Fehlschlag beider Tests prüfen** (`crash_question` mit `NullReferenceException`).
- [ ] **Step 4: `Mainmenu` umsetzen**, eigenen Schritt „Absturzfrage“ in `build.yml` ergänzen.
- [ ] **Step 5: Alle vier Menütests bestehen lassen**, dazu den E2E-Lauf `"res://scenes/E2eTest.tscn" -- --jahre=2 --spieler=1` → `E2E-Durchlauf bestanden`.
- [ ] **Step 6: Commit** „Selbstupdate: Hinweis im Hauptmenü, Absturzfrage erscheint wieder“.

---

### Task 5: Laden, einspielen, neu starten

**Files:**
- Create: `assets/scripts/UpdateDialog.cs`, `scenes/dialogs/UpdateDialog.tscn` (Gruppe `Dialogs`)
- Modify: `assets/scripts/managers/UpdateManager.cs`, `assets/scripts/Main.cs` (Feld), `scenes/Main.tscn` (Knoten, `load_steps`), `assets/scripts/Mainmenu.cs`
- Test: `tests/main_menu.gd`

**Interfaces — Produces:**

```csharp
public enum UpdateSchritt { Ruhe, Laden, Pruefen, Entpacken, Tauschen }
public readonly record struct UpdateErgebnis(bool Erfolg, bool Abgebrochen, string Grund);

// UpdateManager
public UpdateSchritt Schritt { get; private set; }
public long GeladeneBytes { get; }
public Task<UpdateErgebnis> LadeUndTausche(UpdateAngebot angebot);
public void BrecheAb();          // wirkt nur in Schritt Laden
public bool StarteNeu();         // false: neuer Prozess ließ sich nicht starten

// UpdateDialog : DialogBase
public Task ShowDialog(UpdateAngebot angebot);
```

**Ablauf von `LadeUndTausche`:** nicht exportiert → Grund „Das geht nur in der ausgelieferten Fassung.“ → `LaeuftMehrfach` → „Conspiratio läuft noch ein zweites Mal. Schließt bitte zuerst das andere Fenster.“ → `PruefeVoraussetzungen` → laden nach `user://update/paket.zip` bzw. `.tar.gz` → Prüfsumme → entpacken → tauschen. Prüfsumme und Entpacken in `Task.Run`. Nach jedem Fehler und Abbruch den Ladeordner und `.neu` löschen.

**Laden:** `UseThreads = false`, `DownloadChunkSize = 1048576`, `Timeout = 0`. Kommt 30 s lang kein Byte dazu, selbst abbrechen („Die Verbindung ist abgerissen.“). Weil `CancelRequest()` nichts meldet, wartet der Ablauf auf eine eigene `TaskCompletionSource`, die Signal, Abbruch und Stillstand gleichermaßen auflösen.

**`StarteNeu`:** Weg je System siehe Messwerte, Parameter aus `StarteParameter()`, dann `GetTree().Quit()`.

**Dialog:** Pergament 716 × 300, mittig; `LabelStatus`, `ProgressBar`, `LinkButtonAbbrechen`. Texte „Lade Conspiratio 0.9.2 … / 57 von 243 MB“, „Prüfe die Datei …“, „Entpacke …“, „Starte neu …“. Größe aus `Angebot.Groesse`. Rechtsklick und Esc wirken wie „Abbrechen“; nach dem Laden ist beides gesperrt. Bei Misserfolg fragt `SW.UI.YesNoQuestion`: „Das Update hat nicht geklappt: {Grund} / Eure Version ist unverändert. Wollt Ihr die Downloadseite öffnen?“ — „Ja, öffnen“ / „Nein“. Liefert `StarteNeu()` `false`: `ShowText` „Die neue Version ist installiert. Bitte startet Conspiratio neu.“

- [ ] **Step 1: Test ergänzen** (`check_update_hint`, Punkt 7): „Ja, aktualisieren“ klicken. Weil der Test im Editor läuft, erscheint die Misserfolgsfrage mit „ausgelieferten Fassung“ und „unverändert“; „Nein“ führt zurück ins bedienbare Menü. Die SHA-256 von `OS.get_executable_path()` ist vorher und nachher gleich.
- [ ] **Step 2: Fehlschlag prüfen.**
- [ ] **Step 3: Umsetzen** und `UpdateDialog` in `FrageNachUpdate()` aufrufen.
- [ ] **Step 4: Menütests, Smoke-Test und kurzen E2E-Lauf bestehen lassen.**
- [ ] **Step 5: Ansicht prüfen.** Vorschau nach dem Muster aus `CLAUDE.md` (`_preview_*`, mit Fenster) von Menüzeile, Frage, Optionsfenster und Fortschrittsfenster; PNGs ansehen, Vorschaudateien löschen.
- [ ] **Step 6: Commit** „Selbstupdate: Laden, einspielen und neu starten“.

---

### Task 6: Probe an der fertigen Fassung

**Files:**
- Create: `assets/scripts/UpdateTreiber.cs`, `scenes/UpdateTest.tscn` (Muster `E2eTest.tscn`), `.github/scripts/update-server.py`, `.github/scripts/update-probe.sh`
- Modify: `.github/workflows/release.yml`

**`UpdateTreiber`** schreibt nach `--protokoll=<Datei>` je Zeile:
`START <Programmpfad> | <Startparameter>` · `KEIN ANGEBOT` (nach 15 s) · `FEHLER <Grund>` · `TAUSCH` · `NEUSTART`.
Steht beim Start schon eine `START`-Zeile im Protokoll, folgt `NEUSTART` und Ende. So kann keine Schleife entstehen. Mit `--halten` wartet er nur 30 s.

**`update-server.py --paket <Datei> --fall <Fall> --port 8099`** liefert `/releases.json` (Tag `v99.0.0-godot-beta`, Paketname nach Endung, echte Größe und Prüfsumme) und das Paket. Fälle: `gut`, `falsche-pruefsumme`, `abriss` (Verbindung nach der Hälfte schließen), `haengt` (nach der Hälfte nichts mehr senden).

**`update-probe.sh <Spielordner> <Programmdatei> <Paket>`** kopiert das Spiel je Fall, legt diese `override.cfg` dazu und startet mit `--headless --rendering-method gl_compatibility -- --protokoll=…`:

```ini
[application]

run/main_scene="res://scenes/UpdateTest.tscn"
config/version="0.0.1-godot-beta"
config/use_custom_user_dir=true
config/custom_user_dir_name="Conspiratio-Updateprobe"

[conspiratio]

update/quelle="http://127.0.0.1:8099/releases.json"
```

| Fall | Erwartung |
|---|---|
| `gut` | Zwei `START`-Zeilen mit gleichem Pfad und gleichen Parametern, `TAUSCH`, binnen 60 s `NEUSTART`; Dateinummer (`stat -c %i`) geändert; keine `.alt`, keine `.neu` |
| `falsche-pruefsumme`, `abriss` | eine `START`-Zeile, `FEHLER`; Dateinummer und SHA-256 unverändert; keine `.neu` |
| `haengt` | wie oben, `FEHLER` nach 30 bis 45 s |
| zweite Instanz mit `--halten` | `FEHLER … zweites Mal`; unverändert |

- [ ] **Step 1: Treiber, Server und Skript schreiben.**
- [ ] **Step 2: Lokal unter Windows laufen lassen.** Fassung in den Scratchpad exportieren, wie in `release.yml` packen, Skript starten → alle fünf Fälle bestanden. Gegenprobe: `CreateProcess` statt `SetRestartOnExit` einsetzen → Fall `gut` muss scheitern; Änderung zurücknehmen.
- [ ] **Step 3: `release.yml` ergänzen.** Schritt „Selbstupdate proben“ im Job `bauen` nach „Verpacken“ und im Job `windows` nach dem Spieldurchlauf. In den drei `override.cfg` der Spieldurchläufe `[conspiratio]` mit `update/quelle=""` anhängen, sonst könnte ein alter Stand sich dort selbst aktualisieren. Kommentar bei „Verpacken“: Paketnamen, Ordner `Conspiratio/` und Name der Programmdatei sind verbindlich, ausgelieferte Versionen suchen danach.
- [ ] **Step 4: Commit** „Selbstupdate: Probe an der fertigen Fassung im Release-Ablauf“. Der Workflow läuft erst im Pull Request; das ist der Nachweis für Linux.

---

### Task 7: Doku und Abnahme am echten Spiel

**Files:** Modify `CHANGELOG.md` (`## [Unreleased]`, DE und EN), `CLAUDE.md` (Abschnitt „Conventions & patterns“)

- [ ] **Step 1: CHANGELOG** mit drei Punkten je Sprache: Selbstupdate samt Option und Mac-Hinweis; Absturzfrage erscheint wieder; ab der **darauffolgenden** Version geht es ohne Download von Hand.
- [ ] **Step 2: `CLAUDE.md`** (Englisch, wie der Rest): die Messwerte von oben, die Schranke `template`, die Projekteinstellung `conspiratio/update/quelle`, der Aufruf der Probe.
- [ ] **Step 3: Abnahme mit Fenster und echtem GitHub.** Windows-Fassung exportieren, `override.cfg` nur mit `config/version="0.0.1-godot-beta"`, im Vollbild mit `--rendering-method gl_compatibility` starten. Erwartet: Das Spiel bietet 0.9.1 an, lädt 243 MB, startet als 0.9.1. Auf Meldungen des Virenscanners achten. Dass die `.alt` liegen bleibt, ist hier richtig: 0.9.1 räumt noch nicht auf.
- [ ] **Step 4: Schreibschutz mit Fenster.** Dieselbe Fassung aus `C:\Program Files\` starten → Misserfolgsfrage mit „nicht beschreibbar“, bevor geladen wird. Den Ordner legt der Mensch an und löscht ihn, das braucht Administratorrechte.
- [ ] **Step 5: Alle Tests noch einmal, dann Commit** „Selbstupdate: Changelog und Projektdoku“.

**Vor dem Release, nicht Teil der Umsetzung:** Zwei-Faktor-Anmeldung in der GitHub-Organisation vorschreiben. In den nächsten Release-Notizen darauf hinweisen, dass diese Version letztmals von Hand geladen werden muss.
