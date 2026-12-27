using System.Threading.Tasks;
using Conspiratio.Godot.assets.scripts.managers;
using Conspiratio.Lib.Allgemein;
using Conspiratio.Lib.Gameplay.Spielwelt;
using Godot;

namespace Conspiratio.Godot.assets.scripts;

/// <summary>
/// Zeigt den Fortschritt des Selbstupdates und erklärt, wenn es nicht geklappt hat. Die Arbeit selbst macht
/// der <see cref="UpdateManager"/>. Abbrechen lässt sich nur das Laden: Danach dauert es Sekunden, und ein
/// halb ausgetauschtes Spiel will niemand.
/// </summary>
public partial class UpdateDialog : DialogBase
{
	private const double BytesJeMegabyte = 1_000_000;

	private Label _labelStatus;
	private ProgressBar _fortschritt;
	private controls.LinkButtonWithSounds _linkButtonAbbrechen;

	private UpdateAngebot _angebot;

	protected override void OnReady()
	{
		_labelStatus = GetNode<Label>("Rahmen/LabelStatus");
		_fortschritt = GetNode<ProgressBar>("Rahmen/Fortschritt");
		_linkButtonAbbrechen = GetNode<controls.LinkButtonWithSounds>("Rahmen/LinkButtonAbbrechen");

		_linkButtonAbbrechen.Pressed += () => UpdateManager.Instance.BrecheAb();
		SetProcess(false);
	}

	/// <summary>Lädt die neue Version, spielt sie ein und startet das Spiel neu.</summary>
	public async Task ShowDialog(UpdateAngebot angebot)
	{
		_angebot = angebot;
		ZeigeFortschritt();
		_ = ShowAndAwait();
		SetProcess(true);

		var ergebnis = await UpdateManager.Instance.LadeUndTausche(angebot);

		SetProcess(false);

		// Gelingt der Neustart, bleibt das Fenster bis zum Ende stehen, damit niemand mehr etwas anklickt.
		if (ergebnis.Erfolg && UpdateManager.Instance.StarteNeu())
			return;

		Close(ergebnis.Erfolg ? DialogResultGame.OK : DialogResultGame.Cancel);

		if (ergebnis.Erfolg)
		{
			await SW.UI.ShowText.ShowDialog("Die neue Version ist installiert. Bitte startet Conspiratio neu.");
			return;
		}

		if (!ergebnis.Abgebrochen &&
		    await SW.UI.YesNoQuestion.ShowDialogText(
			    "Das Update hat nicht geklappt: " + ergebnis.Grund +
			    "\n\nEure Version ist unverändert. Wollt Ihr die Downloadseite öffnen?",
			    "Ja, öffnen", "Nein") == DialogResultGame.Yes)
			OS.ShellOpen(angebot.Seite);
	}

	public override void _Process(double delta)
	{
		ZeigeFortschritt();
	}

	private void ZeigeFortschritt()
	{
		var schritt = UpdateManager.Instance.Schritt;
		long geladen = UpdateManager.Instance.GeladeneBytes;

		_labelStatus.Text = schritt switch
		{
			UpdateSchritt.Pruefen => "Prüfe die Datei …",
			UpdateSchritt.Entpacken => "Entpacke …",
			UpdateSchritt.Tauschen => "Starte neu …",
			_ => "Lade Conspiratio " + _angebot.Kurzversion + " …\n" + Mathf.Round(geladen / BytesJeMegabyte) +
			     " von " + Mathf.Round(_angebot.Groesse / BytesJeMegabyte) + " MB"
		};

		bool laedt = schritt is UpdateSchritt.Ruhe or UpdateSchritt.Laden;
		_fortschritt.Value = laedt ? 100d * geladen / _angebot.Groesse : 100;
		_linkButtonAbbrechen.Visible = laedt;
	}

	protected override void OnNextOrClose()
	{
		GetViewport().SetInputAsHandled();

		if (UpdateManager.Instance.Schritt != UpdateSchritt.Laden)
			return;

		SoundManager.Instance.PlayRightClick();
		UpdateManager.Instance.BrecheAb();
	}
}
