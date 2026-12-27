extends SceneTree

# Fragt das Hauptmenue nach dem letzten Absturz, und kommt die Update-Frage erst danach?
#
# Der Pfad der Absturzdatei steht schon beim Programmstart fest. Der Aufrufer lenkt deshalb den
# Benutzerordner um (Linux: XDG_DATA_HOME, Windows: APPDATA) und legt diagnose/crash/last-crash.txt dort an.
const CRASH_FILE := "user://diagnose/crash/last-crash.txt"


func _initialize() -> void:
	run.call_deferred()


func fail(message: String) -> void:
	push_error(message)
	quit(1)


func click(button: BaseButton) -> void:
	for down in [true, false]:
		var event := InputEventMouseButton.new()
		event.position = button.get_global_rect().get_center()
		event.global_position = event.position
		event.button_index = MOUSE_BUTTON_LEFT
		event.pressed = down
		root.push_input(event, true)
	for i in 10:
		await process_frame


func run() -> void:
	create_timer(20).timeout.connect(func(): fail("Timed out during the crash question"))
	if not FileAccess.file_exists(CRASH_FILE) or not OS.has_environment("CONSPIRATIO_SPIELSTAENDE"):
		return fail("The caller has to redirect the user folder and provide a crash file")
	root.get_node("UpdateManager").VerarbeiteAntwort(JSON.stringify([{"tag_name": "v99.0.0-godot-beta",
		"prerelease": true, "draft": false, "html_url": "http://127.0.0.1:9/", "assets": []}]))
	change_scene_to_file("res://scenes/Main.tscn")
	await scene_changed
	for i in 10:
		await process_frame

	var question := current_scene.get_node("YesNoDialog")
	var label: Label = question.get_node("Panel/NinePatchRect/LabelQuestion")
	if not question.visible or not label.text.begins_with("Beim letzten Start"):
		return fail("The crash question did not appear")
	await click(question.get_node("Panel/NinePatchRect/LinkButtonNo"))
	if FileAccess.file_exists(CRASH_FILE):
		return fail("Declining did not discard the crash")
	if not question.visible or not "99.0.0" in label.text or not "Downloadseite" in label.text:
		return fail("The update question did not follow the crash question")
	await click(question.get_node("Panel/NinePatchRect/LinkButtonNo"))

	root.get_node("SoundManager").queue_free()
	await create_timer(0.25).timeout
	print("Crash question checks passed.")
	quit(0)
