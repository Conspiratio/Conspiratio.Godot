extends SceneTree

var test_dir := ""
var ok := true
var Suche
var Installation


func _initialize() -> void:
	run.call_deferred()


func erwarte(bedingung: bool, was: String) -> void:
	if not bedingung:
		push_error("Nicht erfuellt: " + was)
		ok = false


func paket(name: String, digest = "sha256:" + "a".repeat(64)) -> Dictionary:
	return {"name": name, "size": 243118034, "digest": digest, "browser_download_url": "https://example.invalid/" + name}


func release(tag: String, vorab := true, pakete := []) -> Dictionary:
	return {"tag_name": tag, "prerelease": vorab, "draft": false, "html_url": "https://example.invalid/" + tag, "assets": pakete}


func finde(releases: Array, eigene := "0.9.1-godot-beta", system := "Windows"):
	return Suche.Finde(JSON.stringify(releases), eigene, system)


func check_vergleich() -> void:
	erwarte(Suche.Vergleiche("0.9.10-godot-beta", "0.9.9-godot-beta") == 1, "0.9.10 ist neuer als 0.9.9")
	erwarte(Suche.Vergleiche("v0.9.1-godot-beta", "0.9.1-godot-beta") == 0, "Das v zaehlt nicht")
	erwarte(Suche.Vergleiche("1.0.0-godot", "1.0.0-godot-rc") == 1, "Fertig ist neuer als rc")
	erwarte(Suche.Vergleiche("1.0.0-godot-beta", "1.0.0-godot-rc") == -1, "beta ist aelter als rc")
	erwarte(Suche.Vergleiche("1.0.0-godot-alpha", "1.0.0-godot-beta") == -1, "alpha ist aelter als beta")
	erwarte(Suche.Vergleiche("1.0.0-godot-rc2", "1.0.0-godot-rc1") == 1, "rc2 ist neuer als rc1")
	erwarte(Suche.Vergleiche("1.0.0-godot-beta.10", "1.0.0-godot-beta.9") == 1, "beta.10 ist neuer als beta.9")
	erwarte(Suche.Vergleiche("1.0.0-godot-beta2", "1.0.0-godot-beta") == 1, "beta2 ist neuer als beta")
	erwarte(Suche.Vergleiche("1.0.0-godot-rc1", "1.0.0-godot-beta9") == 1, "Die Stufe zaehlt vor ihrer Nummer")
	erwarte(Suche.Vergleiche("1.0.0-godot", "1.0.0-godot-rc9") == 1, "Fertig ist neuer als jeder rc")


func check_auswahl() -> void:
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


func check_pakete() -> void:
	var alle := [paket("Conspiratio-0.9.2-godot-beta-Windows.zip"), paket("Conspiratio-0.9.2-godot-beta-Linux.tar.gz"), paket("Conspiratio-0.9.2-godot-beta-macOS.zip")]
	var win = finde([release("v0.9.2-godot-beta", true, alle)])
	erwarte(win.HatPaket and win.PaketUrl.ends_with("-Windows.zip") and win.Groesse == 243118034 and win.Pruefsumme == "a".repeat(64), "Windows-Paket")
	erwarte(win.Seite == "https://example.invalid/v0.9.2-godot-beta", "Seite des Releases")
	erwarte(finde([release("v0.9.2-godot-beta", true, alle)], "0.9.1-godot-beta", "Linux").PaketUrl.ends_with("-Linux.tar.gz"), "Linux-Paket")
	erwarte(not finde([release("v0.9.2-godot-beta", true, alle)], "0.9.1-godot-beta", "macOS").HatPaket, "Kein Selbstupdate auf dem Mac")
	erwarte(not finde([release("v0.9.2-godot-beta")]).HatPaket, "Fehlendes Paket: nur Hinweis")
	for digest in [null, "", "md5:abc", "sha256:kurz"]:
		erwarte(not finde([release("v0.9.2-godot-beta", true, [paket("Conspiratio-0.9.2-godot-beta-Windows.zip", digest)])]).HatPaket, "Pruefsumme %s" % digest)


func check_kaputte_antworten() -> void:
	for json in ["", "kaputt", "[]", "[1]", "[{}]", "{\"message\":\"API rate limit exceeded\"}"]:
		erwarte(Suche.Finde(json, "0.9.1-godot-beta", "Windows") == null, "Antwort: " + json)


func schreibe(pfad: String, text: String) -> void:
	DirAccess.make_dir_recursive_absolute(pfad.get_base_dir())
	var datei := FileAccess.open(pfad, FileAccess.WRITE)
	datei.store_string(text)
	datei.close()


func lies(pfad: String) -> String:
	return FileAccess.get_file_as_string(pfad) if FileAccess.file_exists(pfad) else "(fehlt)"


func dateien(ordner: String) -> Array:
	var namen := Array(DirAccess.get_files_at(ordner))
	namen.sort()
	return namen


func baue_zip(pfad: String, inhalt: Dictionary) -> String:
	var zip := ZIPPacker.new()
	zip.open(pfad)
	for name in inhalt:
		zip.start_file(name)
		zip.write_file(inhalt[name].to_utf8_buffer())
		zip.close_file()
	zip.close()
	return pfad


# GDScript kann kein tar.gz schreiben. Unter Windows ausdruecklich das mitgelieferte tar: Das der Git-Bash
# haelt "C:" fuer einen Rechnernamen.
func baue_tar(pfad: String, quelle: String) -> String:
	schreibe(quelle.path_join("Conspiratio/Conspiratio.x86_64"), "neu")
	schreibe(quelle.path_join("Conspiratio/LICENSE.txt"), "Lizenz")
	var tar := OS.get_environment("SystemRoot").path_join("System32/tar.exe") if OS.get_name() == "Windows" else "tar"
	erwarte(OS.execute(tar, ["-czf", pfad, "-C", quelle, "Conspiratio"]) == 0, "tar.gz fuer den Test gebaut")
	return pfad


func check_installation() -> void:
	var ordner := test_dir.path_join("Spiel mit Ümlaut & Leer'zeichen")
	var programm := ordner.path_join("Mein Spiel.exe")
	var lade_ordner := test_dir.path_join("update")
	schreibe(programm, "alt")
	schreibe(lade_ordner.path_join("rest.zip"), "rest")
	var zip := baue_zip(test_dir.path_join("gut.zip"), {"Conspiratio/Conspiratio.exe": "neu", "Conspiratio/LICENSE.txt": "Lizenz", "../boese.txt": "boese"})
	var zip_ohne_programm := baue_zip(test_dir.path_join("leer.zip"), {"Conspiratio/LICENSE.txt": "Lizenz"})
	var kein_zip := test_dir.path_join("kein.zip")
	schreibe(kein_zip, "kein Archiv")
	var tar := baue_tar(test_dir.path_join("gut.tar.gz"), test_dir.path_join("tarquelle"))

	erwarte(Installation.Entpacke(zip, programm) == "", "ZIP entpacken")
	erwarte(lies(programm + ".neu") == "neu" and lies(programm) == "alt", "Entpackt wird daneben")
	erwarte(dateien(ordner) == ["Mein Spiel.exe", "Mein Spiel.exe.neu"], "Keine weiteren Dateien im Spielordner")
	erwarte(not FileAccess.file_exists(test_dir.path_join("boese.txt")), "Kein Ausbruch aus dem Ordner")
	schreibe(programm + ".alt", "uralt")
	erwarte(Installation.Tausche(programm) == "", "Tauschen")
	erwarte(lies(programm) == "neu" and lies(programm + ".alt") == "alt", "Name bleibt, alte Datei daneben")
	Installation.RaeumeAuf(programm, lade_ordner)
	erwarte(dateien(ordner) == ["Mein Spiel.exe"] and not DirAccess.dir_exists_absolute(lade_ordner), "Aufgeraeumt")
	Installation.RaeumeAuf(programm, lade_ordner) # Zweimal schadet nicht.
	erwarte(lies(programm) == "neu", "Aufraeumen laesst das Spiel in Ruhe")
	DirAccess.rename_absolute(programm, programm + ".alt")
	Installation.RaeumeAuf(programm, lade_ordner)
	erwarte(lies(programm + ".alt") == "neu", "Das einzige Exemplar des Spiels wird nie geloescht")
	DirAccess.rename_absolute(programm + ".alt", programm)

	erwarte(Installation.Tausche(programm) != "", "Ohne .neu gibt es nichts zu tauschen")
	erwarte(dateien(ordner) == ["Mein Spiel.exe"] and lies(programm) == "neu", "Der erste Schritt wird zurueckgenommen")
	for kaputt in [zip_ohne_programm, kein_zip, test_dir.path_join("fehlt.zip")]:
		erwarte(Installation.Entpacke(kaputt, programm) != "" and dateien(ordner) == ["Mein Spiel.exe"], "Kaputtes Paket " + kaputt.get_file())

	if OS.get_name() != "Windows":
		OS.execute("chmod", ["755", programm])
	erwarte(Installation.Entpacke(tar, programm) == "" and lies(programm + ".neu") == "neu", "tar.gz entpacken")

	erwarte(Installation.PruefeVoraussetzungen(programm, lade_ordner, 1000) == "", "Voraussetzungen erfuellt")
	erwarte(dateien(ordner) == ["Mein Spiel.exe", "Mein Spiel.exe.neu"], "Die Probe hinterlaesst nichts")
	erwarte("Speicherplatz" in Installation.PruefeVoraussetzungen(programm, lade_ordner, 1 << 60), "Zu wenig Platz")
	if OS.get_name() == "Windows":
		erwarte("nicht beschreibbar" in Installation.PruefeVoraussetzungen(ordner.path_join("fehlt/x.exe"), lade_ordner, 1000), "Ordner fehlt")
	else:
		erwarte(FileAccess.get_unix_permissions(programm + ".neu") & 64 != 0, "Neue Datei ist ausfuehrbar")
		OS.execute("chmod", ["555", ordner])
		erwarte("nicht beschreibbar" in Installation.PruefeVoraussetzungen(programm, lade_ordner, 1000), "Schreibschutz")
		OS.execute("chmod", ["755", ordner])


func check_startparameter() -> void:
	erwarte("--script" in Installation.StarteParameter(), "Startparameter vollstaendig")


func check_manager() -> void:
	var manager := root.get_node_or_null("UpdateManager")
	if manager == null:
		erwarte(false, "Autoload UpdateManager vorhanden")
		return
	erwarte(manager.Angebot == null, "Im Editor wird nicht gesucht")
	# Niemand lauscht an Port 9. Das darf weder stoeren noch als Fehler im Log stehen.
	ProjectSettings.set_setting("conspiratio/update/quelle", "http://127.0.0.1:9/")
	var gescheitert := [false]
	var anfrage: HTTPRequest = manager.get_child(0)
	anfrage.request_completed.connect(func(ergebnis, _code, _kopf, _inhalt): gescheitert[0] = ergebnis != HTTPRequest.RESULT_SUCCESS, CONNECT_ONE_SHOT)
	manager.StarteSuche()
	var frist := Time.get_ticks_msec() + 12000
	while not gescheitert[0] and Time.get_ticks_msec() < frist:
		await process_frame
	erwarte(gescheitert[0], "Die Suche ohne Gegenstelle endet von selbst")
	erwarte(manager.Angebot == null, "Ohne Netz bleibt es still")
	var gemeldet := [0]
	manager.AngebotGefunden.connect(func(): gemeldet[0] += 1)
	manager.VerarbeiteAntwort("kaputt")
	erwarte(gemeldet[0] == 0 and manager.Angebot == null, "Eine kaputte Antwort ist kein Angebot")
	manager.VerarbeiteAntwort(JSON.stringify([release("v99.0.0-godot-beta")]))
	erwarte(gemeldet[0] == 1 and manager.Angebot != null and manager.Angebot.Version == "99.0.0-godot-beta", "Angebot gemeldet")


func remove_dir(dir: String) -> void:
	for unterordner in DirAccess.get_directories_at(dir):
		remove_dir(dir.path_join(unterordner))
	for datei in DirAccess.get_files_at(dir):
		DirAccess.remove_absolute(dir.path_join(datei))
	DirAccess.remove_absolute(dir)


func remove_test_dir() -> void:
	remove_dir(test_dir)


func run() -> void:
	create_timer(40).timeout.connect(func(): push_error("Timed out during the update checks"); quit(1))
	# Eigener Ordner fuer Einstellungen und Spielstaende: Ein Testlauf darf die echten nicht anfassen.
	var folder := "Conspiratio-Updatetest-%d-%d" % [OS.get_process_id(), Time.get_ticks_usec()]
	ProjectSettings.set_setting("application/config/custom_user_dir_name", folder)
	ProjectSettings.set_setting("application/config/use_custom_user_dir", true)
	test_dir = OS.get_user_data_dir()
	if test_dir.get_file() != folder or DirAccess.make_dir_recursive_absolute(test_dir.path_join("saves")) != OK:
		push_error("Cannot isolate test settings")
		quit(1)
		return
	OS.set_environment("CONSPIRATIO_SPIELSTAENDE", test_dir.path_join("saves"))

	Suche = load("res://assets/scripts/managers/UpdateSuche.cs")
	Installation = load("res://assets/scripts/managers/UpdateInstallation.cs")
	if Suche == null or Installation == null:
		push_error("The update classes are missing")
		remove_test_dir()
		quit(1)
		return
	check_vergleich()
	check_auswahl()
	check_pakete()
	check_kaputte_antworten()
	check_installation()
	check_startparameter()
	await check_manager()

	root.get_node("SoundManager").queue_free()
	await create_timer(0.25).timeout
	remove_test_dir()
	if ok:
		print("Update checks passed.")
	quit(0 if ok else 1)
