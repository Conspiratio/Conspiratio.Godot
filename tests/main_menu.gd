extends SceneTree


func _initialize() -> void:
	run.call_deferred()


func click(button: BaseButton) -> void:
	for down in [true, false]:
		var event := InputEventMouseButton.new()
		event.position = button.get_global_rect().get_center()
		event.global_position = event.position
		event.button_index = MOUSE_BUTTON_LEFT
		event.pressed = down
		root.push_input(event, true)
	await process_frame


func open_options() -> Array[Node]:
	change_scene_to_file("res://scenes/Main.tscn")
	await scene_changed
	await process_frame
	await click(current_scene.get_node("Mainmenu/VBoxContainer/ButtonOptions"))
	return current_scene.get_node("OptionenDialog/Rahmen/HBoxAgg").get_children()


func selected(buttons: Array[Node], index: int) -> bool:
	for i in buttons.size():
		if buttons[i].button_pressed != (i == index):
			return false
	return true


func check_options() -> bool:
	var buttons := await open_options()
	var ok := selected(buttons, 1)
	var panel := current_scene.get_node("OptionenDialog/Rahmen")
	for check in panel.get_node("VBoxChecks").get_children():
		if check.get_global_rect().end.x + 16 > panel.get_node("VBoxSlider").global_position.x:
			push_error("Option overlaps the volume controls: " + check.text)
			ok = false
		if check.get_global_rect().end.y > panel.get_node("LabelAgg").global_position.y:
			push_error("Option overlaps the AI aggression controls: " + check.text)
			ok = false
	for index in [2, 1, 0, 0]:
		await click(buttons[index])
		if not selected(buttons, index):
			push_error("Incorrect KI aggression selection after clicking " + buttons[index].text)
			ok = false
			break
	if ok and not selected(await open_options(), 0):
		push_error("Reopening options did not restore Niedrig")
		ok = false
	return ok


func check_save_menus() -> bool:
	var config := ConfigFile.new()
	config.set_value("spiel", "letzter_spielstand", OS.get_user_data_dir().path_join("missing"))
	if config.save("user://client.cfg") != OK:
		return false
	change_scene_to_file("res://scenes/Main.tscn")
	await scene_changed
	await process_frame
	var main := current_scene
	var local := main.get_node("LocalGameDialog/Panel/NinePatchRect")
	await click(main.get_node("Mainmenu/VBoxContainer/ButtonLocalGame"))
	await click(local.get_node("ButtonContinueGame"))
	var message := main.get_node("TextDialog")
	if not message.visible:
		return false
	await click(message.get_node("Panel/NinePatchRect/LinkButtonClose"))
	if message.visible or not local.is_visible_in_tree():
		return false
	await click(local.get_node("ButtonLoadGame"))
	var saves := main.get_node("LoadGameDialog")
	if not saves.visible:
		return false
	# Exercise the shared confirmation over the real save list without touching a user's saves.
	main.get_node("Mainmenu/VBoxContainer/ButtonExit").pressed.emit()
	var confirm := main.get_node("YesNoDialog")
	if not confirm.visible:
		return false
	await click(confirm.get_node("Panel/NinePatchRect/LinkButtonNo"))
	return not confirm.visible and saves.visible


func run() -> void:
	var folder := "Conspiratio-Menutest-%d-%d" % [OS.get_process_id(), Time.get_ticks_usec()]
	ProjectSettings.set_setting("application/config/custom_user_dir_name", folder)
	ProjectSettings.set_setting("application/config/use_custom_user_dir", true)
	var path := OS.get_user_data_dir()
	if path.get_file() != folder or DirAccess.make_dir_absolute(path) != OK:
		push_error("Cannot isolate test settings")
		quit(1)
		return

	var ok := await check_options()
	if not await check_save_menus():
		push_error("A save menu covered the active modal dialog")
		ok = false

	DirAccess.remove_absolute(path.path_join("client.cfg"))
	DirAccess.remove_absolute(path)
	root.get_node("SoundManager").queue_free()
	await create_timer(0.25).timeout
	if ok:
		print("Main menu checks passed.")
	quit(0 if ok else 1)
