"""Spielt fuer update-probe.sh die Gegenstelle: eine Release-Liste wie die von GitHub und ein Paket.

Die Faelle: "gut", "falsche-pruefsumme", "abriss" (die Verbindung endet nach der Haelfte), "haengt" (nach der
Haelfte kommt nichts mehr, die Verbindung bleibt aber offen) und "langsam" (nach der Haelfte eine Pause, kuerzer
als die Geduld des Spiels).
"""
import argparse
import hashlib
import json
import os
import time
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer

VERSION = "99.0.0-godot-beta"

parser = argparse.ArgumentParser()
parser.add_argument("--paket", required=True)
parser.add_argument("--fall", required=True, choices=["gut", "falsche-pruefsumme", "abriss", "haengt", "langsam"])
parser.add_argument("--port", type=int, default=8099)
args = parser.parse_args()

system = "Windows.zip" if args.paket.endswith(".zip") else "Linux.tar.gz"
name = f"Conspiratio-{VERSION}-{system}"
groesse = os.path.getsize(args.paket)

if args.fall == "falsche-pruefsumme":
    pruefsumme = "0" * 64
else:
    # Ohne hashlib.file_digest, das gibt es erst ab Python 3.11.
    rechner = hashlib.sha256()
    with open(args.paket, "rb") as datei:
        while block := datei.read(1 << 20):
            rechner.update(block)
    pruefsumme = rechner.hexdigest()

adresse = f"http://127.0.0.1:{args.port}"
liste = json.dumps([{
    "tag_name": "v" + VERSION, "draft": False, "prerelease": True, "html_url": adresse,
    "assets": [{"name": name, "size": groesse, "digest": "sha256:" + pruefsumme,
                "browser_download_url": f"{adresse}/{name}"}],
}]).encode()


class Antwort(BaseHTTPRequestHandler):
    def do_GET(self):
        if self.path == "/releases.json":
            self.kopf(len(liste))
            self.wfile.write(liste)
        elif self.path == "/" + name:
            self.kopf(groesse)
            self.sende_paket()
        else:
            self.send_error(404)

    def kopf(self, laenge):
        self.send_response(200)
        self.send_header("Content-Length", str(laenge))
        self.end_headers()

    def sende_paket(self):
        with open(args.paket, "rb") as datei:
            self.sende(datei, groesse // 2)
            if args.fall == "abriss":
                return
            if args.fall == "haengt":
                time.sleep(120)
                return
            if args.fall == "langsam":
                time.sleep(15)
            self.sende(datei, groesse - groesse // 2)

    def sende(self, datei, rest):
        while rest > 0:
            block = datei.read(min(1 << 20, rest))
            self.wfile.write(block)
            rest -= len(block)


server = ThreadingHTTPServer(("127.0.0.1", args.port), Antwort)
server.daemon_threads = True
print("bereit", flush=True)
server.serve_forever()
