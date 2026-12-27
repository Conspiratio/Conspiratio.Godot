using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Conspiratio.Godot.assets.scripts.managers;
using Godot;

namespace Conspiratio.Godot.assets.scripts;

/// <summary>
/// Spielt in der fertigen Fassung einmal das Selbstupdate durch, ohne Menü und ohne Rückfrage. Gestartet
/// wird die Szene von <c>.github/scripts/update-probe.sh</c>, das auch die Gegenstelle stellt und das
/// Ergebnis prüft. Was geschieht, steht zeilenweise in der Datei aus <c>--protokoll=</c>, denn die Ausgabe
/// der neu gestarteten Fassung sieht der Aufrufer nicht.
/// </summary>
public partial class UpdateTreiber : Node
{
	private const string Protokoll = "--protokoll=";
	private const double SucheSekunden = 15;
	private const double HaltenSekunden = 30;

	private string _protokoll;

	public override async void _Ready()
	{
		string[] parameter = OS.GetCmdlineUserArgs();
		_protokoll = parameter.FirstOrDefault(p => p.StartsWith(Protokoll))?[Protokoll.Length..];

		if (string.IsNullOrEmpty(_protokoll))
		{
			GD.PrintErr("Es fehlt " + Protokoll + "<Datei>.");
			GetTree().Quit(1);
			return;
		}

		// Steht schon ein Start im Protokoll, ist dies die neu gestartete Fassung. Sie aktualisiert sich
		// nicht noch einmal, sonst liefe die Probe im Kreis.
		bool neuGestartet = File.Exists(_protokoll);
		Schreibe("START " + OS.GetExecutablePath() + " | " + string.Join(" ", UpdateInstallation.StarteParameter()));

		if (neuGestartet)
			Schreibe("NEUSTART");
		else if (parameter.Contains("--halten"))
			await Warte(HaltenSekunden);
		else if (await Aktualisiere())
			return;

		GetTree().Quit();
	}

	/// <returns>true, wenn das Spiel sich gerade selbst beendet und neu startet.</returns>
	private async Task<bool> Aktualisiere()
	{
		ulong ende = Time.GetTicksMsec() + (ulong)(SucheSekunden * 1000);

		while (UpdateManager.Instance.Angebot == null && Time.GetTicksMsec() < ende)
			await Warte(0.1);

		if (UpdateManager.Instance.Angebot == null)
		{
			Schreibe("KEIN ANGEBOT");
			return false;
		}

		var ergebnis = await UpdateManager.Instance.LadeUndTausche(UpdateManager.Instance.Angebot);

		if (!ergebnis.Erfolg)
		{
			Schreibe("FEHLER " + ergebnis.Grund);
			return false;
		}

		Schreibe("TAUSCH");

		if (UpdateManager.Instance.StarteNeu())
			return true;

		Schreibe("FEHLER Der Neustart ist gescheitert.");
		return false;
	}

	private async Task Warte(double sekunden) =>
		await ToSignal(GetTree().CreateTimer(sekunden), SceneTreeTimer.SignalName.Timeout);

	private void Schreibe(string zeile) => File.AppendAllText(_protokoll, zeile + "\n");
}
