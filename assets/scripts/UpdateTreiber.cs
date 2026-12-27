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

	private const string Marke = "Marke der Update-Probe";

	/// <summary>
	/// Godots Liste der ausgepackten .NET-Dateien. Nur wenn sie von der mitgelieferten abweicht, packt eine
	/// Fassung beim Start neu aus. In der Probe sind alte und neue Fassung gleich, bei einem echten Update nie –
	/// deshalb trägt die Probe vor dem Neustart eine Marke ein.
	/// </summary>
	private static readonly string Dateiliste =
		Path.Combine(Path.GetDirectoryName(typeof(UpdateTreiber).Assembly.Location) ?? "", ".dotnet-publish-manifest");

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
		{
			if (File.ReadAllText(Dateiliste).Contains(Marke))
				Schreibe("REST Die .NET-Dateien stammen noch von der alten Fassung.");

			MeldeLadeordner();
			Schreibe("NEUSTART");
		}
		else if (parameter.Contains("--halten"))
			await Warte(HaltenSekunden);
		else if (await Aktualisiere(parameter.Contains("--abbrechen")))
			return;

		GetTree().Quit();
	}

	/// <returns>true, wenn das Spiel sich gerade selbst beendet und neu startet.</returns>
	private async Task<bool> Aktualisiere(bool abbrechen)
	{
		ulong ende = Time.GetTicksMsec() + (ulong)(SucheSekunden * 1000);

		while (UpdateManager.Instance.Angebot == null && Time.GetTicksMsec() < ende)
			await Warte(0.1);

		if (UpdateManager.Instance.Angebot == null)
		{
			Schreibe("KEIN ANGEBOT");
			return false;
		}

		var update = UpdateManager.Instance.LadeUndTausche(UpdateManager.Instance.Angebot);

		if (abbrechen)
		{
			while (UpdateManager.Instance.GeladeneBytes == 0 && !update.IsCompleted)
				await Warte(0.1);

			UpdateManager.Instance.BrecheAb();
		}

		var ergebnis = await update;

		if (!ergebnis.Erfolg)
		{
			MeldeLadeordner();
			Schreibe(ergebnis.Abgebrochen ? "ABGEBROCHEN" : "FEHLER " + ergebnis.Grund);
			return false;
		}

		Schreibe("TAUSCH");
		File.AppendAllText(Dateiliste, Marke + "\n");

		if (UpdateManager.Instance.StarteNeu())
			return true;

		Schreibe("FEHLER Der Neustart ist gescheitert.");
		return false;
	}

	private void MeldeLadeordner()
	{
		if (DirAccess.DirExistsAbsolute("user://update"))
			Schreibe("REST Der Ordner mit dem Download ist noch da.");
	}

	private async Task Warte(double sekunden) =>
		await ToSignal(GetTree().CreateTimer(sekunden), SceneTreeTimer.SignalName.Timeout);

	private void Schreibe(string zeile) => File.AppendAllText(_protokoll, zeile + "\n");
}
