using System.Text;
using Godot;

namespace Conspiratio.Godot.assets.scripts.managers;

/// <summary>
/// Autoload-Singleton für das Selbstupdate: fragt beim Programmstart GitHub nach einer neueren Version und
/// hält das Ergebnis für das Hauptmenü bereit. Die Regeln stehen in <see cref="UpdateSuche"/>, die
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

	public static UpdateManager Instance { get; private set; }

	[Signal]
	public delegate void AngebotGefundenEventHandler();

	/// <summary>Die gefundene neuere Version; null, solange keine bekannt ist.</summary>
	public UpdateAngebot Angebot { get; private set; }

	private HttpRequest _suche;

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
			UpdateInstallation.RaeumeAuf(_programm, _ladeOrdner);

		StarteSuche();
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
}
