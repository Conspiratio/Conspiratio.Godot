using System.Text;
using System.Threading.Tasks;
using Godot;

namespace Conspiratio.Godot.assets.scripts.managers;

/// <summary>Woran das Selbstupdate gerade arbeitet.</summary>
public enum UpdateSchritt
{
	Ruhe,
	Laden,
	Pruefen,
	Entpacken,
	Tauschen
}

/// <summary>Ausgang eines Selbstupdates. Der Grund ist ein Satz für den Spieler.</summary>
public readonly record struct UpdateErgebnis(bool Erfolg, bool Abgebrochen, string Grund);

/// <summary>
/// Autoload-Singleton für das Selbstupdate: fragt beim Programmstart GitHub nach einer neueren Version, hält
/// das Ergebnis für das Hauptmenü bereit und spielt sie auf Wunsch ein. Die Regeln stehen in <see cref="UpdateSuche"/>, die
/// Dateiarbeit in <see cref="UpdateInstallation"/>.
///
/// <b>Außerhalb der ausgelieferten Fassung rührt diese Klasse keine Datei an:</b> Im Editor und in den Tests
/// ist die laufende Programmdatei Godot selbst.
/// </summary>
public partial class UpdateManager : Node
{
	/// <summary>
	/// Die ganze Liste statt <c>/releases/latest</c>: Jene Adresse übergeht Vorabversionen und findet nichts,
	/// solange es nur Betas gibt.
	/// </summary>
	public const string Standardquelle =
		"https://api.github.com/repos/Conspiratio/Conspiratio.Godot/releases?per_page=20";

	/// <summary>
	/// Projekteinstellung für die Adresse der Release-Liste. Eine <c>override.cfg</c> neben dem Spiel kann sie
	/// ändern (Probe im Release-Ablauf) oder leeren (dann wird nicht gesucht).
	/// </summary>
	private const string EinstellungQuelle = "conspiratio/update/quelle";

	private const double SucheZeitgrenzeSekunden = 10;

	/// <summary>
	/// So lange darf beim Laden kein Byte ankommen. Eine Grenze für den ganzen Download gäbe es bei
	/// <c>HttpRequest.Timeout</c>, sie träfe aber jeden mit langsamer Leitung.
	/// </summary>
	private const ulong StillstandMillisekunden = 30_000;

	/// <summary>
	/// Ohne eigenen Thread liest <c>HttpRequest</c> höchstens einen Block je Bild. Mit der Vorgabe von 64 KB
	/// blieben davon 4 MB/s, mit 1 MB bremst nur noch die Leitung. Einen Thread zu nehmen ist keine Lösung:
	/// Der ließ sich in der Messung nicht abbrechen, solange keine Daten kamen.
	/// </summary>
	private const int BlockgroesseBytes = 1024 * 1024;

	private const string VerbindungAbgerissen = "Die Verbindung ist abgerissen.";

	private const string LaeuftZweimal =
		"Conspiratio läuft noch ein zweites Mal. Schließt bitte zuerst das andere Fenster.";

	public static UpdateManager Instance { get; private set; }

	[Signal]
	public delegate void AngebotGefundenEventHandler();

	/// <summary>Die gefundene neuere Version; null, solange keine bekannt ist.</summary>
	public UpdateAngebot Angebot { get; private set; }

	/// <summary>Woran das Update gerade arbeitet; <see cref="UpdateSchritt.Ruhe"/>, solange keines läuft.</summary>
	public UpdateSchritt Schritt { get; private set; }

	/// <summary>Bisher geladene Bytes des Pakets.</summary>
	public long GeladeneBytes { get; private set; }

	private HttpRequest _suche;
	private HttpRequest _laden;

	/// <summary>
	/// Ausgang des Ladens: leer bei Erfolg, null bei Abbruch durch den Spieler, sonst der Grund. Eine eigene
	/// Quelle, weil <c>HttpRequest.CancelRequest</c> kein Ende meldet.
	/// </summary>
	private TaskCompletionSource<string> _ladeErgebnis;

	private ulong _letzterFortschritt;

	// Beim Start gemerkt: Unter Linux folgt OS.GetExecutablePath() der Datei, wenn sie umbenannt wird.
	private string _programm;
	private string _ladeOrdner;

	private static bool IstAusgeliefert => OS.HasFeature("template");

	private static string Quelle =>
		(string)ProjectSettings.GetSetting(EinstellungQuelle, IstAusgeliefert ? Standardquelle : "");

	private static string EigeneVersion => (string)ProjectSettings.GetSetting("application/config/version");

	public override void _EnterTree()
	{
		Instance = this;
	}

	public override void _Ready()
	{
		_programm = OS.GetExecutablePath();
		_ladeOrdner = ProjectSettings.GlobalizePath("user://update");

		_suche = new HttpRequest { Timeout = SucheZeitgrenzeSekunden };
		_suche.RequestCompleted += OnSucheFertig;
		AddChild(_suche);

		if (IstAusgeliefert)
			RaeumeBeimStartAuf();

		StarteSuche();
	}

	/// <summary>
	/// Räumt auf, was ein früheres Update hinterlassen hat. Läuft das Spiel schon, lädt es vielleicht gerade
	/// eine neue Version; dann bleibt deren Download unangetastet.
	/// </summary>
	private void RaeumeBeimStartAuf()
	{
		if (UpdateInstallation.LaeuftMehrfach())
			UpdateInstallation.LoescheAlteFassung(_programm);
		else
			UpdateInstallation.RaeumeAuf(_programm, _ladeOrdner);
	}

	/// <summary>
	/// Fragt im Hintergrund nach neuen Versionen. Ein Fehler steht nur im Log: Wer ohne Netz spielt, soll
	/// davon nichts merken.
	/// </summary>
	public void StarteSuche()
	{
		if (Quelle.Length == 0 || !ClientSettings.NachUpdatesSuchen)
			return;

		var fehler = _suche.Request(Quelle, new[] { "Accept: application/vnd.github+json" });

		if (fehler != Error.Ok)
			GD.Print("Update: Die Suche ließ sich nicht starten (" + fehler + ").");
	}

	private void OnSucheFertig(long ergebnis, long code, string[] kopfzeilen, byte[] inhalt)
	{
		if (ergebnis == (long)HttpRequest.Result.Success && code == 200)
			VerarbeiteAntwort(Encoding.UTF8.GetString(inhalt));
		else
			GD.Print("Update: Die Suche blieb ohne Antwort (" + (HttpRequest.Result)ergebnis + ", Code " + code + ").");
	}

	/// <summary>Wertet die Release-Liste aus und meldet eine neuere Version.</summary>
	public void VerarbeiteAntwort(string json)
	{
		var angebot = UpdateSuche.Finde(json, EigeneVersion, OS.GetName());

		if (angebot == null)
			return;

		Angebot = angebot;
		GD.Print("Update: Version " + angebot.Version + " ist verfügbar.");
		EmitSignal(SignalName.AngebotGefunden);
	}

	/// <summary>
	/// Lädt das Paket, prüft es und setzt die neue Fassung an die Stelle der laufenden. Danach fehlt nur noch
	/// <see cref="StarteNeu"/>. Scheitert ein Schritt, ist die alte Fassung unverändert.
	/// </summary>
	public async Task<UpdateErgebnis> LadeUndTausche(UpdateAngebot angebot)
	{
		// Im Editor und in den Tests ist die laufende Programmdatei Godot selbst.
		if (!IstAusgeliefert)
			return new UpdateErgebnis(false, false, "Das geht nur in der ausgelieferten Fassung.");

		string grund = await FuehreSchritteAus(angebot);
		Schritt = UpdateSchritt.Ruhe;

		// Nach einem Erfolg nur den Download: Die alte Fassung läuft noch, um sie kümmert sich die neue.
		if (grund == "")
			UpdateInstallation.LoescheDownload(_ladeOrdner);
		else
			UpdateInstallation.RaeumeAuf(_programm, _ladeOrdner);

		return new UpdateErgebnis(grund == "", grund == null, grund);
	}

	/// <returns>Leer bei Erfolg, null bei Abbruch, sonst der Grund des Scheiterns.</returns>
	private async Task<string> FuehreSchritteAus(UpdateAngebot angebot)
	{
		if (UpdateInstallation.LaeuftMehrfach())
			return LaeuftZweimal;

		string grund = UpdateInstallation.PruefeVoraussetzungen(_programm, _ladeOrdner, angebot.Groesse);

		if (grund != "")
			return grund;

		string paket = _ladeOrdner + "/paket" + (angebot.PaketUrl.EndsWith(".zip") ? ".zip" : ".tar.gz");
		Schritt = UpdateSchritt.Laden;
		grund = await Lade(angebot.PaketUrl, paket);

		if (grund != "")
			return grund;

		// Nebenläufig, damit das Fenster beim Rechnen und Entpacken nicht einfriert. Die Prüfsumme kommt von
		// Godot: Die von .NET braucht unter Linux das OpenSSL des Systems.
		Schritt = UpdateSchritt.Pruefen;

		if (await Task.Run(() => FileAccess.GetSha256(paket)) != angebot.Pruefsumme)
			return "Der Download ist beschädigt.";

		Schritt = UpdateSchritt.Entpacken;
		grund = await Task.Run(() => UpdateInstallation.Entpacke(paket, _programm));

		if (grund != "")
			return grund;

		// Noch einmal: Während des Ladens vergehen Minuten, in denen leicht jemand das Spiel erneut startet.
		if (UpdateInstallation.LaeuftMehrfach())
			return LaeuftZweimal;

		Schritt = UpdateSchritt.Tauschen;
		return UpdateInstallation.Tausche(_programm);
	}

	private async Task<string> Lade(string url, string ziel)
	{
		GeladeneBytes = 0;
		_letzterFortschritt = Time.GetTicksMsec();
		_ladeErgebnis = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);

		_laden = new HttpRequest { DownloadFile = ziel, DownloadChunkSize = BlockgroesseBytes };
		_laden.RequestCompleted += OnLadenFertig;
		AddChild(_laden);

		if (_laden.Request(url) != Error.Ok)
			_ladeErgebnis.TrySetResult(VerbindungAbgerissen);

		string grund = await _ladeErgebnis.Task;

		_laden.CancelRequest();
		_laden.QueueFree();
		_laden = null;
		return grund;
	}

	private void OnLadenFertig(long ergebnis, long code, string[] kopfzeilen, byte[] inhalt)
	{
		bool geladen = ergebnis == (long)HttpRequest.Result.Success && code == 200;

		if (!geladen)
			GD.Print("Update: Das Laden ist gescheitert (" + (HttpRequest.Result)ergebnis + ", Code " + code + ").");

		_ladeErgebnis.TrySetResult(geladen ? "" : VerbindungAbgerissen);
	}

	public override void _Process(double delta)
	{
		if (_laden == null)
			return;

		long geladen = _laden.GetDownloadedBytes();

		if (geladen != GeladeneBytes)
		{
			GeladeneBytes = geladen;
			_letzterFortschritt = Time.GetTicksMsec();
		}
		else if (Time.GetTicksMsec() - _letzterFortschritt > StillstandMillisekunden)
		{
			GD.Print("Update: Seit " + StillstandMillisekunden / 1000 + " s kommen keine Daten mehr.");
			_ladeErgebnis.TrySetResult(VerbindungAbgerissen);
		}
	}

	/// <summary>Bricht das Laden ab. In den Schritten danach ohne Wirkung.</summary>
	public void BrecheAb()
	{
		if (Schritt == UpdateSchritt.Laden)
			_ladeErgebnis.TrySetResult(null);
	}

	/// <summary>
	/// Beendet das Spiel und startet die neue Fassung mit denselben Startparametern. Der Weg hängt am System:
	/// <list type="bullet">
	/// <item>Windows: Die neue darf erst starten, wenn die alte beendet ist. Beide teilen sich den Ordner mit
	/// den ausgepackten .NET-Dateien, und Windows sperrt die benutzten; die neue startet dann je nach Tempo gar
	/// nicht. Auch ließe sich die alte Datei noch nicht löschen.</item>
	/// <item>Linux: Dort riefe <c>SetRestartOnExit</c> die alte Fassung auf, weil Godot den Pfad erst beim
	/// Beenden nachschlägt und das System der umbenannten Datei folgt. Also gleich mit dem gemerkten Pfad.</item>
	/// </list>
	/// </summary>
	/// <returns>false, wenn sich die neue Fassung nicht starten ließ; dann läuft die alte weiter.</returns>
	public bool StarteNeu()
	{
		string[] parameter = UpdateInstallation.StarteParameter();

		if (OS.GetName() == "Windows")
			OS.SetRestartOnExit(true, parameter);
		else if (OS.CreateProcess(_programm, parameter) < 0)
			return false;

		GetTree().Quit();
		return true;
	}
}
