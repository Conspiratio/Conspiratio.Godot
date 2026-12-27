using System;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Conspiratio.Godot.assets.scripts.controls;
using Conspiratio.Godot.assets.scripts.managers;
using Conspiratio.Lib.Allgemein;
using Conspiratio.Lib.Gameplay.Spielwelt;
using Godot;
using JetBrains.Annotations;

namespace Conspiratio.Godot.assets.scripts;

public partial class Mainmenu : Control
{
	[Export]
	public NodePath LinkButtonVersionPath { get; set; }

	private Main _main;
	private LinkButtonWithSounds _linkButtonUpdate;
	
	// Called when the node enters the scene tree for the first time.
	public override void _Ready()
	{
		var linkButtonVersion = GetNode<LinkButtonWithSounds>(LinkButtonVersionPath);
		linkButtonVersion.Text = "Klicken für Changelog - Version " + ProjectSettings.GetSetting("application/config/version");

		_linkButtonUpdate = GetNode<LinkButtonWithSounds>("LinkButtonUpdate");

		_main = GetParent<Main>();

		// Im Hauptmenü lief bisher überhaupt keine Musik: Der Titelbildschirm startet die Introfanfare,
		// und weil Intro und Outro einmalige Stücke sind, verstummt die Musik an deren Ende – die erste
		// Hintergrundmusik kam erst im Kontor. Das Menü übernimmt das jetzt selbst.
		VisibilityChanged += StarteMenuemusik;
		SoundManager.Instance.EinmaligesStueckBeendet += StarteMenuemusik;

		StarteMenuemusik();

		BegruesseSpieler();
	}

	public override void _ExitTree()
	{
		// Der SoundManager ist ein Autoload und überlebt diese Szene; ohne das Abmelden hielte sein
		// Ereignis das entladene Menü am Leben und riefe später auf ein freigegebenes Objekt.
		if (SoundManager.Instance != null)
			SoundManager.Instance.EinmaligesStueckBeendet -= StarteMenuemusik;

		if (UpdateManager.Instance != null)
			UpdateManager.Instance.AngebotGefunden -= ZeigeUpdateHinweis;
	}

	/// <summary>
	/// Stellt die Fragen, die beim Öffnen des Menüs anstehen: zuerst die nach dem letzten Absturz, dann die
	/// nach einer neuen Version. Beide teilen sich den Ja/Nein-Dialog, deshalb strikt nacheinander.
	///
	/// Gewartet wird ein Frame, weil das Menü vor seinem Elternknoten <see cref="Main"/> fertig ist und erst
	/// der die Dialoge an <c>SW.UI</c> übergibt. Ohne das scheiterte die Absturzfrage bei jedem Start.
	/// </summary>
	private async void BegruesseSpieler()
	{
		await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

		if (!IsInstanceValid(this))
			return;

		await BieteCrashMeldungAn();

		if (!IsInstanceValid(this) || UpdateManager.Instance == null)
			return;

		UpdateManager.Instance.AngebotGefunden += ZeigeUpdateHinweis;
		ZeigeUpdateHinweis();
	}

	/// <summary>
	/// Zeigt die Zeile mit der neuen Version und fragt einmal je Version nach. Ist gerade etwas anderes
	/// offen oder läuft schon ein Spiel, bleibt es bei der Zeile, und gefragt wird beim nächsten Mal.
	/// </summary>
	private async void ZeigeUpdateHinweis()
	{
		var angebot = UpdateManager.Instance.Angebot;

		if (angebot == null)
			return;

		_linkButtonUpdate.Text = "Neue Version " + angebot.Kurzversion + " verfügbar";
		_linkButtonUpdate.Show();

		if (ClientSettings.ZuletztGefragteVersion == angebot.Version || !IstMenueFrei())
			return;

		ClientSettings.ZuletztGefragteVersion = angebot.Version;
		await FrageNachUpdate();
	}

	/// <summary>
	/// Liegt nichts über dem Menü? Es bleibt auch während eines Spiels sichtbar, verdeckt vom Kontor – die
	/// eigene Sichtbarkeit sagt darüber also nichts.
	/// </summary>
	private bool IstMenueFrei() =>
		_main.GetChildren().OfType<Control>().All(knoten => knoten == this || !knoten.Visible);

	private async Task FrageNachUpdate()
	{
		var angebot = UpdateManager.Instance.Angebot;
		string frage = "Conspiratio " + angebot.Kurzversion + " ist erschienen";

		if (angebot.HatPaket)
			frage += " (" + Math.Round(angebot.Groesse / 1_000_000d) + " MB). Soll das Spiel die neue Version laden und danach neu starten?";
		else
			frage += ". Wollt Ihr die Downloadseite öffnen?";

		if (await SW.UI.YesNoQuestion.ShowDialogText(frage,
			    angebot.HatPaket ? "Ja, aktualisieren" : "Ja, öffnen", "Später") != DialogResultGame.Yes)
			return;

		if (angebot.HatPaket)
			await _main.UpdateDialog.ShowDialog(angebot);
		else
			OS.ShellOpen(angebot.Seite);
	}

	/// <summary>
	/// Schaltet auf die Hintergrundmusik um, sobald das Menü sichtbar ist – aber erst, wenn die
	/// Introfanfare ausgespielt hat: Sie sofort zu überblenden wäre schlechter als die Stille, die es
	/// zu beheben gilt. Nach dem Ende der Fanfare ruft der SoundManager hier noch einmal an.
	/// Die Sichtbarkeitsprüfung ist nötig, weil das Ereignis auch eintrifft, während längst ein Spiel
	/// läuft – dort bestimmt der jeweilige Bildschirm die Musik (Kirche, Hinterzimmer, Kampf).
	/// </summary>
	private void StarteMenuemusik()
	{
		if (!Visible || SoundManager.Instance.SpieltEinmaligesStueck())
			return;

		SoundManager.Instance.SpieleMusik(SoundManager.MusikKategorie.Standard);
	}

	/// <summary>
	/// Wurde beim letzten Lauf ein Absturz erfasst, bietet das Hauptmenü einmalig an, ihn zu melden.
	/// Bei Zustimmung öffnet sich der Melde-Dialog im Fehlermodus; sonst wird der Absturz quittiert.
	/// </summary>
	private async Task BieteCrashMeldungAn()
	{
		if (DiagnoseManager.Instance == null || !DiagnoseManager.Instance.LiegtCrashVor())
			return;

		if (await SW.UI.YesNoQuestion.ShowDialogText(
			    "Beim letzten Start ist ein Fehler aufgetreten. Möchtet Ihr ihn an die Entwickler melden?",
			    "Ja, melden", "Nein, verwerfen") == DialogResultGame.Yes)
			await _main.DiagnoseDialog.ShowDialog(true);
		else
			DiagnoseManager.Instance.CrashQuittieren();
	}

	// Called every frame. 'delta' is the elapsed time since the previous frame.
	public override void _Process(double delta)
	{
	}

	private void _on_button_local_game_pressed()
	{
		_main.LocalGameDialog.ShowAndEnableInput();
		
		SW.Statisch.Initialisieren();
		GD.Print("Das Spiel startet im Jahr: " + SW.Statisch.StartJahr);
	}

	private async void _on_button_help_pressed()
	{
		if (await SW.UI.YesNoQuestion.ShowDialogText("Wollt Ihr unsere Hilfeseite in Eurem Standard-Browser öffnen?",
			    "Auf jeden Fall", "Lieber nicht") != DialogResultGame.Yes)
			return;

		Process.Start( new ProcessStartInfo { FileName = "https://conspiratio.net/Conspiratio.Wiki/", UseShellExecute = true } );
	}
	
	private void _on_button_profile_pressed()
	{
		_main.ProfilDialog.ShowDialog();
	}

	private void _on_button_options_pressed()
	{
		_main.OptionenDialog.ShowDialog();
	}

	private void _on_button_credits_pressed()
	{
		_main.CreditsDialog.ShowDialog();
	}

	private void _on_button_bestenliste_pressed()
	{
		_main.BestenlisteDialog.ShowDialog();
	}

	private void _on_button_feedback_pressed()
	{
		_main.DiagnoseDialog.ShowDialog();
	}

	private async void _on_link_button_update_pressed()
	{
		await FrageNachUpdate();
	}

	private async void _on_link_button_version_pressed()
	{
		if (await SW.UI.YesNoQuestion.ShowDialogText("Wollt Ihr den Changelog in Eurem Standard-Browser öffnen?", 
			    "Auf jeden Fall", "Lieber nicht") != DialogResultGame.Yes)
			return;

		Process.Start( new ProcessStartInfo { FileName = "https://github.com/Conspiratio/Conspiratio.Godot/blob/main/CHANGELOG.md", UseShellExecute = true } );
	}

	[PublicAPI]
	public async void _on_button_exit_pressed()
	{
		if (await SW.UI.YesNoQuestion.ShowDialogText("Wollt Ihr Conspiratio wirklich beenden?",
			    "Auf jeden Fall", "Lieber nicht") == DialogResultGame.Yes)
		{
			GetTree().Quit();
		}
	}
}