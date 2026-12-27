using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using Godot;

namespace Conspiratio.Godot.assets.scripts.managers;

/// <summary>
/// Wertet die Release-Liste von GitHub aus: Gibt es eine neuere Version, und welches Paket passt zu diesem
/// System? Kennt weder Netz noch Oberfläche. Die Antwort kommt von außen, deshalb überspringt die Suche
/// alles, was nicht die erwartete Form hat, und wirft nie.
/// </summary>
public partial class UpdateSuche : RefCounted
{
	private static readonly Regex Versionsmuster = new(@"^v?(\d+)\.(\d+)\.(\d+)(?:[-.](.*))?$");
	private static readonly Regex Stufenmuster = new(@"(alpha|beta|rc)[-.]?(\d*)");
	private static readonly Regex Pruefsummenmuster = new("^sha256:([0-9a-fA-F]{64})$");

	/// <summary>Stufe einer fertigen Version; darunter liegen alpha (0), beta (1) und rc (2).</summary>
	private const int Fertig = 3;

	public static bool IstLesbar(string version) => Zerlege(version) != null;

	/// <summary>
	/// Vergleicht zwei lesbare Versionen: −1, 0 oder 1. Zuerst zählen die drei Zahlen, dann die Stufe:
	/// alpha &lt; beta &lt; rc &lt; fertig, zuletzt deren Nummer: rc &lt; rc1 &lt; rc2.
	/// </summary>
	public static int Vergleiche(string a, string b)
	{
		int[] links = Zerlege(a);
		int[] rechts = Zerlege(b);

		return links.Zip(rechts, (l, r) => l.CompareTo(r)).FirstOrDefault(unterschied => unterschied != 0);
	}

	/// <summary>
	/// Sucht die höchste Version, die neuer ist als die eigene. Vorabversionen bekommt nur angeboten, wer
	/// selbst eine spielt.
	/// </summary>
	/// <param name="json">Antwort der GitHub-API auf die Frage nach den Releases.</param>
	/// <param name="eigeneVersion">Version des laufenden Spiels.</param>
	/// <param name="system">Betriebssystem, wie <c>OS.GetName()</c> es nennt.</param>
	/// <returns>Das Angebot, oder null, wenn es nichts Neues gibt.</returns>
	public static UpdateAngebot Finde(string json, string eigeneVersion, string system)
	{
		if (!IstLesbar(eigeneVersion))
			return null;

		try
		{
			using var dokument = JsonDocument.Parse(json);

			if (dokument.RootElement.ValueKind != JsonValueKind.Array)
				return null;

			JsonElement? bestes = null;
			string besteVersion = eigeneVersion;

			foreach (var release in dokument.RootElement.EnumerateArray())
			{
				string version = Text(release, "tag_name");

				if (!IstLesbar(version) || Schalter(release, "draft"))
					continue;

				bool vorab = Schalter(release, "prerelease") || IstVorabversion(version);

				if ((vorab && !IstVorabversion(eigeneVersion)) || Vergleiche(version, besteVersion) <= 0)
					continue;

				bestes = release;
				besteVersion = version;
			}

			return bestes.HasValue ? BaueAngebot(bestes.Value, besteVersion.TrimStart('v'), system) : null;
		}
		catch (JsonException)
		{
			return null;
		}
	}

	private static UpdateAngebot BaueAngebot(JsonElement release, string version, string system)
	{
		var angebot = new UpdateAngebot { Version = version, Seite = Text(release, "html_url") };

		// Diese Namen vergibt der Schritt „Verpacken“ in release.yml. Auf dem Mac gibt es kein Selbstupdate.
		string paketname = system switch
		{
			"Windows" => $"Conspiratio-{version}-Windows.zip",
			"Linux" => $"Conspiratio-{version}-Linux.tar.gz",
			_ => null
		};

		if (paketname == null || !release.TryGetProperty("assets", out var pakete) || pakete.ValueKind != JsonValueKind.Array)
			return angebot;

		foreach (var paket in pakete.EnumerateArray())
		{
			if (Text(paket, "name") != paketname)
				continue;

			var pruefsumme = Pruefsummenmuster.Match(Text(paket, "digest"));

			// Ohne Prüfsumme und Größe wird nichts eingespielt, dann bleibt es beim Verweis auf die Seite.
			if (!pruefsumme.Success || !paket.TryGetProperty("size", out var groesse) ||
			    groesse.ValueKind != JsonValueKind.Number || !groesse.TryGetInt64(out long bytes) || bytes <= 0)
				break;

			angebot.PaketUrl = Text(paket, "browser_download_url");
			angebot.Groesse = bytes;
			angebot.Pruefsumme = pruefsumme.Groups[1].Value.ToLowerInvariant();
			break;
		}

		return angebot;
	}

	private static bool IstVorabversion(string version) => Zerlege(version)[3] < Fertig;

	/// <summary>
	/// Zerlegt eine Version in ihre drei Zahlen, die Stufe und deren Nummer; null, wenn sie nicht lesbar ist.
	/// </summary>
	private static int[] Zerlege(string version)
	{
		var treffer = Versionsmuster.Match(version ?? "");

		if (!treffer.Success)
			return null;

		var teile = new int[5];

		for (int i = 0; i < 3; i++)
		{
			if (!int.TryParse(treffer.Groups[i + 1].Value, out teile[i]))
				return null;
		}

		var stufe = Stufenmuster.Match(treffer.Groups[4].Value.ToLowerInvariant());
		teile[3] = stufe.Groups[1].Value switch { "alpha" => 0, "beta" => 1, "rc" => 2, _ => Fertig };

		if (stufe.Groups[2].Length > 0 && !int.TryParse(stufe.Groups[2].Value, out teile[4]))
			return null;

		return teile;
	}

	private static string Text(JsonElement element, string name) =>
		element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var wert) &&
		wert.ValueKind == JsonValueKind.String
			? wert.GetString()
			: "";

	private static bool Schalter(JsonElement element, string name) =>
		element.TryGetProperty(name, out var wert) && wert.ValueKind == JsonValueKind.True;
}
