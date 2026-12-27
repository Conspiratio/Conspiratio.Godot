extends SceneTree

var test_dir := ""
var ok := true
var Suche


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


func remove_test_dir() -> void:
	for dir in [test_dir.path_join("saves"), test_dir]:
		for file in DirAccess.get_files_at(dir):
			DirAccess.remove_absolute(dir.path_join(file))
		DirAccess.remove_absolute(dir)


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
	if Suche == null:
		push_error("UpdateSuche.cs is missing")
		remove_test_dir()
		quit(1)
		return
	check_vergleich()
	check_auswahl()
	check_pakete()
	check_kaputte_antworten()

	root.get_node("SoundManager").queue_free()
	await create_timer(0.25).timeout
	remove_test_dir()
	if ok:
		print("Update checks passed.")
	quit(0 if ok else 1)
