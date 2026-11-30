using Conspiratio.Godot.assets.scripts.controls;
using Conspiratio.Godot.assets.scripts.managers;
using Conspiratio.Lib.Allgemein;
using Conspiratio.Lib.Gameplay.Einstellungen;
using Conspiratio.Lib.Gameplay.Spielwelt;
using Godot;

namespace Conspiratio.Godot.assets.scripts;

public partial class NewLocalGameMenu : Control
{
	private LineEdit _lineEditGameName;
	private CheckBoxWithSounds _checkBox1Player;
	private CheckBoxWithSounds _checkBoxCheatmodus;
	private CheckBoxWithSounds _checkBoxTestmodus;
	private CheckBoxWithSounds _checkBoxShowDeaths;
	private NewGameManager _newGameManager;
	private Main _main;

	[Export]
	public NodePath LineEditGameNamePath { get; set; }

	[Export]
	public NodePath CheckBox1PlayerPath { get; set; }

	[Export]
	public NodePath CheckBoxCheatmodusPath { get; set; }

	[Export]
	public NodePath CheckBoxTestmodusPath { get; set; }

	[Export]
	public NodePath CheckBoxShowDeathsPath { get; set; }

	// Called when the node enters the scene tree for the first time.
	public override void _Ready()
	{
		_newGameManager = new NewGameManager(ClientSettings.SavegamePath);

		_lineEditGameName = GetNode<LineEdit>(LineEditGameNamePath);
		_lineEditGameName.MaxLength = _newGameManager.MaxLengthOfGameName;

		_checkBox1Player = GetNode<CheckBoxWithSounds>(CheckBox1PlayerPath);
		_checkBoxCheatmodus = GetNode<CheckBoxWithSounds>(CheckBoxCheatmodusPath);
		_checkBoxTestmodus = GetNode<CheckBoxWithSounds>(CheckBoxTestmodusPath);
		_checkBoxShowDeaths = GetNode<CheckBoxWithSounds>(CheckBoxShowDeathsPath);

		_main = GetParent<Main>();

		// Godot aktiviert die Input-Verarbeitung automatisch, sobald _Input überschrieben ist. Da dieses
		// Menü beim direkten Laden eines Spielstands nie angezeigt wird, muss die Verarbeitung hier
		// ausgeschaltet werden – sonst fängt das versteckte Menü Rechtsklicks im Kontor ab.
		SetProcessInput(false);
	}

	// Called every frame. 'delta' is the elapsed time since the previous frame.
	public override void _Process(double delta)
	{
	}

	public override async void _Input(InputEvent @event)
	{
		if (!@event.IsActionPressed("ui_next_or_close"))
			return;

		GetViewport().SetInputAsHandled();
		SetProcessInput(false);

		if (await SW.UI.YesNoQuestion.ShowDialogText("Wollt Ihr die Erstellung eines neuen Spiels wirklich abbrechen?") !=
		    DialogResultGame.Yes)
		{
			SetProcessInput(true);
			return;
		}

		HideAndDisableInput();
	}

	private void HideAndDisableInput()
	{
		Hide();
		SetProcessInput(false);
	}

	public void ShowAndEnableInput()
	{
		_lineEditGameName.Clear();
		_checkBox1Player.ButtonPressed = true;
		_checkBoxCheatmodus.ButtonPressed = false;
		_checkBoxTestmodus.ButtonPressed = false;
		_checkBoxShowDeaths.ButtonPressed = false;
		Show();
		SetProcessInput(true);
		_lineEditGameName.GrabFocus();
	}

	private async void _on_button_create_game_pressed()
	{
		if (!IsProcessingInput())
			return;

		SetProcessInput(false);
		_lineEditGameName.Text = _newGameManager.SanitizeName(_lineEditGameName.Text);

		if (!_newGameManager.CreateNewGame(_lineEditGameName.Text, GetSelectedPlayerCount(),
			    _checkBoxCheatmodus.ButtonPressed, _checkBoxShowDeaths.ButtonPressed,
			    _checkBoxTestmodus.ButtonPressed, out string error))
		{
			await SW.UI.ShowText.ShowDialog(error);
			SetProcessInput(true);
			_lineEditGameName.GrabFocus();
			return;
		}

		// Die in den Optionen gewählte KI-Aggressivität als Vorgabe für dieses Spiel übernehmen
		SW.Dynamisch.Spielstand.Einstellungen.AggressivitaetKISpieler = (EnumSchwierigkeitsgrad)ClientSettings.KiAggressivitaet;

		HideAndDisableInput();
		_main.NewPlayerMenu.StartPlayerSetup();
	}

	private void _on_line_edit_game_name_text_submitted(string newText)
	{
		_on_button_create_game_pressed();
	}

	private int GetSelectedPlayerCount()
	{
		if (_checkBox1Player.ButtonGroup.GetPressedButton() is Button pressedButton)
			return int.Parse(pressedButton.Text);

		return 1;
	}
}
