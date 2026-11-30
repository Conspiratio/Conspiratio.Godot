extends SceneTree


class ErrorCapture extends Logger:
	var errors: Array[String] = []

	func _log_error(_function: String, _file: String, _line: int, code: String, rationale: String,
			_editor_notify: bool, error_type: int, _backtraces: Array[ScriptBacktrace]) -> void:
		if error_type == ERROR_TYPE_ERROR:
			errors.append(code + " " + rationale)


func _initialize() -> void:
	run.call_deferred()


func click(control: Control) -> void:
	var position := control.get_global_rect().get_center()
	for down in [true, false]:
		var event := InputEventMouseButton.new()
		event.position = position
		event.global_position = position
		event.button_index = MOUSE_BUTTON_LEFT
		event.pressed = down
		root.push_input(event, true)
	await process_frame


func close_dialog() -> void:
	for down in [true, false]:
		var event := InputEventKey.new()
		event.physical_keycode = KEY_ESCAPE
		event.pressed = down
		Input.parse_input_event(event)
		Input.flush_buffered_events()
		await process_frame


func fail(message: String) -> void:
	push_error(message)
	quit(1)


func run() -> void:
	create_timer(20).timeout.connect(func(): fail("Timed out during local game startup"))
	change_scene_to_file("res://scenes/Title.tscn")
	await scene_changed
	await close_dialog()
	if current_scene == null or current_scene.name != "Main":
		await scene_changed
	var main := current_scene
	var game := main.get_node("NewLocalGameMenu")
	var player := main.get_node("NewPlayerMenu")
	await click(main.get_node("Mainmenu/VBoxContainer/ButtonLocalGame"))
	if not main.get_node("LocalGameDialog").visible:
		return fail("Lokales Spiel did not open the local game dialog")
	await click(main.get_node("LocalGameDialog/Panel/NinePatchRect/ButtonStartGame"))
	await click(game.get_node("ButtonCreateGame"))
	if not main.get_node("TextDialog").visible:
		return fail("Empty game name was not rejected")
	await close_dialog()
	if main.get_node("YesNoDialog").visible or not game.visible:
		return fail("Closing the validation message also canceled the setup")

	game.get_node("LineEditGameName").text = "Testspiel"
	var ninth := game.get_node_or_null("CheckBox9Player")
	if not ninth:
		return fail("Cannot select nine local players")
	await click(ninth)
	await click(game.get_node("ButtonCreateGame"))
	# No banner belongs to the player yet. A missing texture logs an error but does not close the map.
	var capture := ErrorCapture.new()
	OS.add_logger(capture)
	await click(player.get_node("ButtonCity"))
	OS.remove_logger(capture)
	if not capture.errors.is_empty():
		return fail("Error opening the home-city map: " + "; ".join(capture.errors))
	var map := main.get_node("Weltkarte")
	if not map.visible:
		return fail("Home-city map did not open")
	var motion := InputEventMouseMotion.new()
	motion.position = Vector2(518, 50) # Center of the first city at the design resolution.
	motion.global_position = motion.position
	root.push_input(motion, true)
	var city := map.get_node("HoverRect")
	if not city.visible:
		return fail("Home city could not be targeted")
	await click(city)
	if map.visible or not player.is_processing_input():
		return fail("Selecting a home city did not return to player setup")

	for i in range(1, 10):
		var name := "Spieler%d" % i
		if not player.visible or player.get_node("LabelTitle").text != "Spieler %d von 9 erstellen" % i:
			return fail("Incorrect setup slot for " + name)
		player.get_node("LineEditPlayerName").text = name
		await click(player.get_node("GridContainerBanner/CheckBoxBanner%d" % i))
		await click(player.get_node("ButtonCreatePlayer"))
		if not main.get_node("TextDialog").visible:
			return fail("Missing confirmation for " + name)
		await click(main.get_node("TextDialog/Panel/NinePatchRect/LinkButtonClose"))

	# Stop at handoff, before the first turn writes an autosave or changes the user's settings.
	var announcement := main.get_node("NaechsterSpielerDialog")
	if not announcement.visible or not "Spieler1" in announcement.get_node("LabelSpieler").text:
		return fail("The first turn was not handed to player one")
	if not main.get_node("Kontor").visible or not "1600" in main.get_node("Kontor/LabelPlaceDate").text:
		return fail("The Kontor did not open in the starting year")
	# Let the audio driver release the intro and click sounds before shutting down.
	root.get_node("SoundManager").queue_free()
	await create_timer(0.25).timeout
	print("Local game startup passed.")
	quit()
