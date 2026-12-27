# Selbstupdate für Windows und Linux, Hinweis auf dem Mac

**Stand:** 2026-12-27 · **Status:** freigegeben am 2026-12-27 · **Betrifft:** nur Conspiratio.Godot,
die Lib und die Spielstände bleiben unberührt

## Ziel

Spieler erfahren beim Start von einer neuen Version und bekommen sie auf Wunsch geladen und eingespielt,
ohne GitHub zu besuchen oder etwas zu entpacken.

**Nicht enthalten:** Updates ohne Nachfrage, Teil-Downloads, Rückkehr zu älteren Versionen, Selbstupdate auf
dem Mac, Signierung der Programme.

**Darf nicht passieren:** Ein gescheitertes Update hinterlässt ein Spiel, das nicht mehr startet. Oder der
Start verzögert sich, weil GitHub nicht erreichbar ist.

## Wege

| Weg | Vorteil | Nachteil |
|---|---|---|
| 1. Nur Hinweis mit Link | wenig Aufwand, läuft überall | Entpacken bleibt beim Spieler |
| **2. Selbstupdate für Windows und Linux, Hinweis auf dem Mac** | bequem, wo es verlässlich geht | zwei Abläufe |
| 3. Selbstupdate überall | einheitlich | macOS startet nicht registrierte Apps oft aus einer schreibgeschützten Kopie |

Gewählt: **Weg 2**.

## Was der Spieler sieht

1. Das Hauptmenü erscheint wie immer, die Suche läuft im Hintergrund.
2. Gibt es eine neue Version, kommt **einmal je Version** eine Frage:

   > Conspiratio 0.9.2 ist erschienen (243 MB). Soll das Spiel die neue Version laden und danach neu starten?
   >
   > **Ja, aktualisieren** · **Später**

   Auf dem Mac heißt es stattdessen „Wollt Ihr die Downloadseite öffnen?“.
3. Solange die neue Version aussteht, steht **über** der Versionszeile eine eigene Zeile „Neue Version 0.9.2
   verfügbar“. Ein Klick stellt die Frage erneut. Die Versionszeile führt weiter zum Changelog, damit man
   vorher nachlesen kann, was neu ist.
4. Beim Laden zeigt ein Pergament den Fortschritt und einen Knopf „Abbrechen“. Danach startet das Spiel neu.

Gefragt wird nur, wenn das Hauptmenü sichtbar und kein anderer Dialog offen ist. Die Absturzmeldung hat Vorrang,
und wer schon im Spiel ist, wird nicht unterbrochen. In diesen Fällen erscheint nur die Zeile.

Neue Option, ab Werk an: **„Beim Start nach neuer Version suchen“**. GitHub erfährt bei der Suche die
IP-Adresse, sonst sendet das Spiel nichts über den Spieler.

## Suche

- **Quelle:** die Release-Liste der GitHub-API. `/releases/latest` antwortet mit 404, weil beide Betas als
  Vorabversion markiert sind.
- **Vergleich:** erst die drei Zahlen als Zahlen (0.9.10 ist neuer als 0.9.9), bei Gleichstand
  alpha < beta < rc < fertig. Unlesbare Tags werden übergangen.
- **Vorabversionen** bekommt nur angeboten, wer selbst eine spielt.
- **Paket:** `Conspiratio-<version>-Windows.zip` oder `-Linux.tar.gz`. Fehlt es oder seine Prüfsumme, bleibt es
  beim Link zur Downloadseite.
- **Fehler** (kein Netz, Zeitüberschreitung, unerwartete Antwort) stehen nur im Log.
- Gesucht wird einmal je Programmstart und nur in der exportierten Fassung, nicht im Editor und nicht in den
  Tests unter `tests/`.

## Einspielen

1. **Vorab prüfen:** Ist der Spielordner beschreibbar, reicht der Platz? Nötig sind rund 250 MB für das Paket
   und 375 MB für die entpackte Datei.
2. **Laden** nach `user://update/`, dann SHA-256 mit der Angabe von GitHub vergleichen.
3. **Entpacken:** nur die Programmdatei, als `<Programmdatei>.neu` neben das laufende Spiel.
   Andere Einträge des Archivs werden nicht geschrieben.
4. **Tauschen:** laufende Datei in `.alt` umbenennen, `.neu` an ihren Platz. Scheitert der zweite Schritt, wird
   der erste zurückgenommen. Der vom Spieler gewählte Dateiname bleibt, Verknüpfungen funktionieren weiter.
5. **Neu starten**, siehe unten.
6. **Aufräumen** beim nächsten Start: `.alt`, `.neu` und `user://update/` löschen.

Scheitert ein Schritt, bleibt die alte Version unverändert, und das Spiel bietet die Downloadseite an.
Geladen und geprüft wird mit Godots eigenen Mitteln (`HttpRequest`, `FileAccess.GetSha256`). Die
.NET-Gegenstücke brauchen unter Linux das OpenSSL des Systems.

### Der Neustart muss je System anders laufen

Ausprobiert am 2026-12-27 mit einem Wegwerf-Projekt (Godot 4.7.1, gleiche Export-Einstellungen, ohne Fenster):

| | Windows 10 | Linux (Debian 13 im Container) |
|---|---|---|
| Laufende Datei überschreiben | gesperrt | gesperrt |
| Laufende Datei umbenennen und ersetzen | geht | geht |
| `OS.SetRestartOnExit` | **geht**, 6 von 6 Läufen | startet die **alte** Version |
| Neue Version sofort starten, alte läuft noch | neue Version **startet nicht** | **geht**, 1 Lauf |

- **Windows:** `OS.SetRestartOnExit(true)`, dann beenden. Der Sofortstart scheitert vermutlich, weil sich beide
  Versionen den Ordner `%LOCALAPPDATA%\data_Conspiratio.Godot_windows_x86_64` teilen und die alte dessen DLLs
  noch benutzt. Der nächste Start von Hand gelang wieder.
- **Linux:** Pfad **vor** dem Umbenennen merken, `OS.CreateProcess` mit diesem Pfad, dann beenden. Nach dem
  Umbenennen meldet `OS.GetExecutablePath()` die `.alt`-Datei.

## Tests

- **Suche** gegen vorbereitete Release-Listen: neuer, gleich, älter, 0.9.10 gegen 0.9.9, Vorabversion gegen
  fertige Version, fehlendes Paket, fehlende Prüfsumme, unlesbare Antwort.
- **Einspielen** im Release-Ablauf: Die fertige Windows- und die fertige Linux-Fassung aktualisieren sich von
  einem lokalen Server und müssen danach laufen. Dazu je ein Lauf mit falscher Prüfsumme, nach dem die alte
  Version unverändert sein muss. Ein kaputtes Selbstupdate ließe sich nicht mehr per Update reparieren.
- Dafür wird die Adresse der Release-Liste eine Projekteinstellung, die eine `override.cfg` neben dem Spiel
  ändern kann. Das öffnet keine neue Lücke: Wer dort schreiben darf, kann auch das Spiel selbst austauschen.
- **Optionen:** `tests/main_menu.gd` prüft bereits, ob das neunte Häkchen noch über die KI-Aggressivität passt.

## Folgen und Risiken

- **Erst das übernächste Release kommt auf diesem Weg an.** Das nächste bringt die Funktion mit und muss noch von
  Hand geladen werden.
- **Paketnamen und Aufbau der Archive werden verbindlich.** Ein Kommentar in `release.yml` hält das fest.
- **Wer das GitHub-Konto übernimmt, kann Schadsoftware verteilen.** Die Prüfsumme kommt aus derselben Quelle und
  hilft dagegen nicht. Zwei-Faktor-Anmeldung für alle mit Schreibrecht ist deshalb Pflicht; die
  GitHub-Organisation schreibt sie bisher nicht vor (Stand 2026-12-27).
- **Noch offen:** Virenscanner könnten den Tausch der unsignierten Datei beanstanden. Außerdem fehlt die Probe mit
  dem echten Spiel im Fenster. Beides gehört vor das Release.

## Nachtrag aus der Planung (2026-12-27)

Beim Nachmessen für den Umsetzungsplan kamen vier Punkte hinzu:

- **Läuft das Spiel ein zweites Mal, wird das Update abgelehnt**, mit der Bitte, das andere Fenster zu schließen.
  Unter Windows startete die neue Version sonst nicht.
- **Startparameter bleiben beim Neustart erhalten.** Wer das Spiel wegen Grafikproblemen mit
  `--rendering-method gl_compatibility` startet, stünde sonst nach dem Update vor demselben Problem.
- **`LICENSE.txt` wird nicht angefasst.** Der Text ändert sich nicht, und liegt das Spiel lose in einem anderen
  Ordner, träfe es womöglich eine fremde Datei.
- **Die Frage nach dem letzten Absturz erscheint heute nie**, weil das Hauptmenü sie stellt, bevor die Dialoge
  bereitstehen. Die Update-Frage braucht dieselbe Stelle, deshalb wird das gleich mitbehoben.

## Dem Umsetzungsplan überlassen

Aufteilung der Klassen, genaue Maße des Fortschrittsfensters, Wortlaut der Fehlermeldungen. Vorgabe ist nur, dass
Suche und Einspielen getrennt bleiben und das Fenster wie die übrigen Dialoge auf `DialogBase` aufbaut.
