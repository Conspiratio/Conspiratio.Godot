extends SceneTree

var test_dir := ""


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


func open_options() -> Node:
	change_scene_to_file("res://scenes/Main.tscn")
	await scene_changed
	await process_frame
	await click(current_scene.get_node("Mainmenu/VBoxContainer/ButtonOptions"))
	return current_scene.get_node("OptionenDialog/Rahmen")


func check_options() -> bool:
	var panel := await open_options()
	var ok := true
	for check in panel.get_node("VBoxChecks").get_children():
		if check.get_global_rect().end.x + 16 > panel.get_node("VBoxSlider").global_position.x:
			push_error("Option overlaps the volume controls: " + check.text)
			ok = false
		if check.get_global_rect().end.y > panel.get_node("LabelAgg").global_position.y:
			push_error("Option overlaps the AI aggression controls: " + check.text)
			ok = false
	if panel.get_node("SliderKiAggressivitaet").value != 50:
		push_error("AI aggression does not default to 50 percent")
		ok = false
	panel.get_node("SliderKiAggressivitaet").value = 73
	panel = await open_options()
	if panel.get_node("SliderKiAggressivitaet").value != 73 or not "73" in panel.get_node("LabelAgg").text:
		push_error("Reopening options did not restore the AI aggression")
		ok = false
	var updates := panel.get_node_or_null("VBoxChecks/CheckUpdates")
	if updates == null or not updates.button_pressed:
		push_error("Looking for updates is not on by default")
		return false
	updates.button_pressed = false
	panel = await open_options()
	if panel.get_node("VBoxChecks/CheckUpdates").button_pressed:
		push_error("Reopening options did not restore the update check")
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


func write_save(name: String) -> void:
	FileAccess.open(test_dir.path_join("saves").path_join(name + ".json"), FileAccess.WRITE).store_string("{}")
	await create_timer(0.05).timeout # The list is sorted by modification time.


func last_save() -> String:
	var config := ConfigFile.new()
	config.load("user://client.cfg")
	return config.get_value("spiel", "letzter_spielstand", "?")


func delete_selected_save(main: Node) -> void:
	await click(main.find_child("LinkButtonDelete", true, false))
	await click(main.get_node("YesNoDialog/Panel/NinePatchRect/LinkButtonYes"))
	# The answer reaches the menu one or two frames later.
	for i in 5:
		await process_frame


# Deleting the last used save makes Continue point to the newest remaining one, never to the profiles.
func check_deleting_saves() -> bool:
	for name in ["Alt", "Neu", "profile", "highscores"]:
		await write_save(name)
	var config := ConfigFile.new()
	config.set_value("spiel", "letzter_spielstand", "Neu")
	config.save("user://client.cfg")
	change_scene_to_file("res://scenes/Main.tscn")
	await scene_changed
	await process_frame
	var main := current_scene
	var local := main.get_node("LocalGameDialog/Panel/NinePatchRect")
	await click(main.get_node("Mainmenu/VBoxContainer/ButtonLocalGame"))
	await click(local.get_node("ButtonLoadGame"))
	var list: ItemList = main.get_node("LoadGameDialog").find_children("*", "ItemList", true, false)[0]
	if list.item_count != 2 or not list.get_item_text(0).begins_with("Neu"):
		push_error("The save list shows files that are not saves")
		return false
	await delete_selected_save(main)
	if last_save() != "Alt":
		push_error("Continue does not point to the newest remaining save but to: " + last_save())
		return false
	await delete_selected_save(main)
	if last_save() != "" or list.item_count != 0:
		push_error("Continue still points to a deleted save: " + last_save())
		return false
	for name in ["profile", "highscores"]:
		if not FileAccess.file_exists(test_dir.path_join("saves").path_join(name + ".json")):
			push_error("Deleting saves removed " + name)
			return false
	return true


func remove_test_dir() -> void:
	for dir in [test_dir.path_join("saves"), test_dir]:
		for file in DirAccess.get_files_at(dir):
			DirAccess.remove_absolute(dir.path_join(file))
		DirAccess.remove_absolute(dir)


func run() -> void:
	create_timer(40).timeout.connect(func(): push_error("Timed out during the menu checks"); quit(1))
	# Eigener Ordner fuer Einstellungen und Spielstaende: Ein Testlauf darf die echten nicht anfassen.
	var folder := "Conspiratio-Menuetest-%d-%d" % [OS.get_process_id(), Time.get_ticks_usec()]
	ProjectSettings.set_setting("application/config/custom_user_dir_name", folder)
	ProjectSettings.set_setting("application/config/use_custom_user_dir", true)
	test_dir = OS.get_user_data_dir()
	if test_dir.get_file() != folder or DirAccess.make_dir_recursive_absolute(test_dir.path_join("saves")) != OK:
		push_error("Cannot isolate test settings")
		quit(1)
		return
	OS.set_environment("CONSPIRATIO_SPIELSTAENDE", test_dir.path_join("saves"))

	var ok := await check_options()
	if not await check_save_menus():
		push_error("A save menu covered the active modal dialog")
		ok = false
	if not await check_deleting_saves():
		ok = false

	root.get_node("SoundManager").queue_free()
	await create_timer(0.25).timeout
	remove_test_dir()
	if ok:
		print("Main menu checks passed.")
	quit(0 if ok else 1)
