#!/usr/bin/env bash
# Probt das Selbstupdate an der fertigen Fassung: einmal erfolgreich mit Neustart, sonst gescheitert. Nur hier
# faellt auf, wenn sich die laufende Programmdatei nicht tauschen laesst oder der Neustart ausbleibt -
# im Editor ist die laufende Programmdatei Godot selbst, dort ruehrt das Update sie nicht an.
#
# Aufruf: update-probe.sh <Spielordner> <Programmdatei> <Paket> [<Fall>...]
# Ohne Angabe laufen alle Faelle, siehe die Funktionen fall_* am Ende.
set -uo pipefail

spiel="$1"
programm="$2"
paket="$3"
shift 3
port=8099

hier="$(cd "$(dirname "$0")" && pwd)"
arbeit="$(mktemp -d)"
windows=""
if command -v cygpath > /dev/null; then
  windows=ja
  hier="$(cygpath -m "$hier")"
  arbeit="$(cygpath -m "$arbeit")"
  paket="$(cygpath -m "$paket")"
fi

# Der Name "python3" ist unter Windows oft nur ein Verweis auf den Store.
python=python3
"$python" -c "" 2> /dev/null || python=python

export CONSPIRATIO_SPIELSTAENDE="$arbeit/spielstaende"
gescheitert=0
server=""
trap '[ -n "$server" ] && kill "$server" 2> /dev/null; rm -rf "$arbeit"' EXIT

melde() {
  echo "::error::Selbstupdate, Fall $fall: $1"
  gescheitert=1
}

# Ohne Pipe: Mit pipefail gaelte sonst als Fehler, dass "ls" fremde Prozesse nicht lesen darf.
laeuft_noch() {
  local liste
  if [ -n "$windows" ]; then
    liste="$(tasklist)"
  else
    liste="$(ls -l /proc/[0-9]*/exe 2> /dev/null)"
  fi
  [[ "$liste" == *"$programm"* ]]
}

# Wartet bis zu $1 Sekunden, bis der Befehl dahinter gelingt.
warte_bis() {
  local ende=$((SECONDS + $1))
  shift
  until "$@"; do
    [ "$SECONDS" -lt "$ende" ] || return 1
    sleep 0.5
  done
}

ist_weg() { ! laeuft_noch; }

# Eigene Kopie je Fall, in einem Ordner, wie ihn Spieler anlegen: mit Leerzeichen und Umlaut.
bereite_vor() {
  fall="$1"
  ordner="$arbeit/$fall/Mein Spieleordner für Conspiratio"
  protokoll="$ordner/protokoll $fall.txt"
  mkdir -p "$arbeit/$fall"
  cp -r "$spiel" "$ordner"
  chmod +x "$ordner/$programm"
  cat > "$ordner/override.cfg" <<ENDE
[application]

run/main_scene="res://scenes/UpdateTest.tscn"
config/version="0.0.1-godot-beta"
config/use_custom_user_dir=true
config/custom_user_dir_name="Conspiratio-Updateprobe"

[conspiratio]

update/quelle="http://127.0.0.1:$port/releases.json"
ENDE
  nummer="$(stat -c %i "$ordner/$programm")"
  summe="$(sha256sum < "$ordner/$programm")"

  "$python" "$hier/update-server.py" --paket "$paket" --fall "$2" --port "$port" > "$arbeit/server.log" 2>&1 &
  server=$!
  warte_bis 30 grep -q bereit "$arbeit/server.log" || melde "Die Gegenstelle ist nicht gestartet: $(cat "$arbeit/server.log")"
}

# Weitere Angaben gehen an das Spiel. Der Rueckgabewert ist der des Spiels.
spiele() {
  timeout 120 "$ordner/$programm" --headless --rendering-method gl_compatibility -- \
    "--protokoll=$protokoll" "$@" > "$arbeit/$fall/ausgabe.log" 2>&1
}

pruefe_ende() { [ "$1" = 0 ] || melde "Das Spiel endete mit Code $1."; }

starte_zweite_instanz() {
  "$ordner/$programm" --headless -- "--protokoll=$arbeit/$fall/zweite.txt" --halten > /dev/null 2>&1 &
  zweite=$!
  warte_bis 30 test -s "$arbeit/$fall/zweite.txt" || melde "Die zweite Instanz ist nicht gestartet."
  laeuft_noch || melde "Die Abfrage der laufenden Programme findet das Spiel nicht."
}

beende_zweite_instanz() {
  kill "$zweite" 2> /dev/null
  wait "$zweite" 2> /dev/null
}

raeume_auf() {
  warte_bis 30 ist_weg || melde "Das Spiel laeuft noch."
  kill "$server" 2> /dev/null
  wait "$server" 2> /dev/null
  server=""
  if [ "$gescheitert" = 1 ]; then
    echo "--- Protokoll"; cat "$protokoll"
    echo "--- Ausgabe"; cat "$arbeit/$fall/ausgabe.log"
    echo "--- Ordner"; ls -la "$ordner"
    exit 1
  fi
  echo "Fall $fall bestanden: $(tail -1 "$protokoll")"
  rm -rf "${arbeit:?}/$fall"
}

# Mit -a, weil der Pfad einen Umlaut enthaelt: Ohne UTF-8-Umgebung haelt grep das Protokoll fuer binaer.
starts() { grep -ac "^START " "$protokoll"; }

pruefe_reste() {
  local rest
  for rest in alt neu probe; do
    [ ! -e "$ordner/$programm.$rest" ] || melde "$programm.$rest ist liegen geblieben."
  done
  grep -aq "^REST" "$protokoll" && melde "$(grep -a "^REST" "$protokoll")"
}

# Nach einem gescheiterten Update ist das Spiel unberuehrt. $1 ist die erwartete Zeile im Protokoll.
pruefe_unveraendert() {
  [ "$(starts)" = 1 ] || melde "Das Spiel ist neu gestartet."
  grep -aq "$1" "$protokoll" || melde "Die Zeile \"$1\" fehlt."
  [ "$(stat -c %i "$ordner/$programm")" = "$nummer" ] || melde "Die Programmdatei wurde ausgetauscht."
  [ "$(sha256sum < "$ordner/$programm")" = "$summe" ] || melde "Die Programmdatei hat sich veraendert."
  pruefe_reste
}

fall_gut() {
  bereite_vor gut gut
  spiele; pruefe_ende $?
  warte_bis 60 grep -aq "^NEUSTART" "$protokoll" || melde "Der Neustart blieb aus."
  grep -aq "^TAUSCH" "$protokoll" || melde "Es wurde nichts getauscht."
  [ "$(starts)" = 2 ] || melde "Erwartet sind zwei Starts."
  [ "$(grep -a "^START " "$protokoll" | sort -u | wc -l)" = 1 ] || melde "Pfad oder Startparameter haben sich geaendert."
  [ "$(stat -c %i "$ordner/$programm")" != "$nummer" ] || melde "Es laeuft noch die alte Datei."
  pruefe_reste
  raeume_auf
}

fall_falsche-pruefsumme() {
  bereite_vor falsche-pruefsumme falsche-pruefsumme
  spiele; pruefe_ende $?
  pruefe_unveraendert "^FEHLER .*beschädigt"
  raeume_auf
}

fall_abriss() {
  bereite_vor abriss abriss
  spiele; pruefe_ende $?
  pruefe_unveraendert "^FEHLER .*abgerissen"
  raeume_auf
}

# Nach 30 Sekunden ohne ein Byte gibt das Spiel auf. Gezaehlt wird ab dem Start im Protokoll.
fall_haengt() {
  local spieler beginn dauer
  bereite_vor haengt haengt
  spiele &
  spieler=$!
  warte_bis 30 test -s "$protokoll" || melde "Das Spiel ist nicht gestartet."
  beginn=$SECONDS
  wait "$spieler"; pruefe_ende $?
  dauer=$((SECONDS - beginn))
  pruefe_unveraendert "^FEHLER .*abgerissen"
  if [ "$dauer" -lt 30 ] || [ "$dauer" -gt 45 ]; then
    melde "Aufgegeben nach $dauer statt nach 30 bis 45 Sekunden."
  fi
  raeume_auf
}

# Der Spieler bricht das Laden selbst ab.
fall_abbruch() {
  bereite_vor abbruch haengt
  spiele --abbrechen; pruefe_ende $?
  pruefe_unveraendert "^ABGEBROCHEN"
  raeume_auf
}

fall_zweite-instanz() {
  bereite_vor zweite-instanz gut
  starte_zweite_instanz
  spiele; pruefe_ende $?
  pruefe_unveraendert "^FEHLER .*zweites Mal"
  beende_zweite_instanz
  raeume_auf
}

# Wie eben, aber das zweite Spiel startet erst, waehrend das erste schon laedt.
fall_zweitstart() {
  local spieler
  bereite_vor zweitstart langsam
  spiele &
  spieler=$!
  warte_bis 30 grep -q "GET /Conspiratio" "$arbeit/server.log" || melde "Das Laden hat nicht begonnen."
  starte_zweite_instanz
  wait "$spieler"; pruefe_ende $?
  pruefe_unveraendert "^FEHLER .*zweites Mal"
  beende_zweite_instanz
  raeume_auf
}

[ $# -gt 0 ] || set -- gut falsche-pruefsumme abriss haengt abbruch zweite-instanz zweitstart
for name in "$@"; do
  "fall_$name"
done

echo "Selbstupdate-Probe bestanden."
