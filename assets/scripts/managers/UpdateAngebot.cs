using Godot;

namespace Conspiratio.Godot.assets.scripts.managers;

/// <summary>Eine neuere Version des Spiels, wie <see cref="UpdateSuche"/> sie auf GitHub gefunden hat.</summary>
public partial class UpdateAngebot : RefCounted
{
	/// <summary>Vollständige Version ohne führendes „v“, etwa „0.9.2-godot-beta“.</summary>
	public string Version { get; set; } = "";

	/// <summary>Nur die Zahlen („0.9.2“), für Texte an den Spieler.</summary>
	public string Kurzversion => Version.Split('-')[0];

	/// <summary>Die Seite des Releases, auf der sich alles von Hand herunterladen lässt.</summary>
	public string Seite { get; set; } = "";

	/// <summary>Adresse des Pakets für dieses System; leer, wenn es keines gibt.</summary>
	public string PaketUrl { get; set; } = "";

	/// <summary>Größe des Pakets in Bytes.</summary>
	public long Groesse { get; set; }

	/// <summary>SHA-256 des Pakets: 64 Hex-Zeichen, klein geschrieben.</summary>
	public string Pruefsumme { get; set; } = "";

	/// <summary>Kann das Spiel sich selbst aktualisieren? Sonst bleibt nur der Verweis auf <see cref="Seite"/>.</summary>
	public bool HatPaket => PaketUrl.Length > 0;
}
