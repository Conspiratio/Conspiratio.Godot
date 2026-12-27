using System;
using System.Diagnostics;
using System.Formats.Tar;
using System.IO;
using System.IO.Compression;
using System.Linq;
using Godot;

namespace Conspiratio.Godot.assets.scripts.managers;

/// <summary>
/// Die Dateiarbeit des Selbstupdates: prüfen, entpacken, tauschen, aufräumen. Alle Methoden, die scheitern
/// können, liefern eine leere Zeichenkette bei Erfolg und sonst einen Satz für den Spieler; keine wirft.
///
/// <b>Warum umbenannt statt überschrieben wird:</b> Windows und Linux sperren die Datei eines laufenden
/// Programms gegen Überschreiben, erlauben aber das Umbenennen. Die laufende Fassung weicht deshalb nach
/// <c>.alt</c> aus und wird erst von der neuen gelöscht.
/// </summary>
public partial class UpdateInstallation : RefCounted
{
	private const string EndungNeu = ".neu";
	private const string EndungAlt = ".alt";

	// Aufbau der Pakete, siehe Schritt „Verpacken“ in release.yml.
	private const string SpielImZip = "Conspiratio/Conspiratio.exe";
	private const string SpielImTar = "Conspiratio/Conspiratio.x86_64";

	/// <summary>
	/// Prüft vor dem Laden, ob das Einspielen gelingen kann. Sonst merkte der Spieler erst nach einem
	/// Download von über 200 MB, dass sein Spielordner schreibgeschützt ist.
	/// </summary>
	public static string PruefeVoraussetzungen(string programm, string ladeOrdner, long paketGroesse)
	{
		try
		{
			string probe = programm + ".probe";
			File.WriteAllText(probe, "");
			File.Delete(probe);
		}
		catch (Exception e)
		{
			return Melde("Der Ordner des Spiels ist nicht beschreibbar.", e);
		}

		try
		{
			Directory.CreateDirectory(ladeOrdner);

			// Die entpackte Größe steht erst nach dem Laden fest. Die laufende Fassung ist ein guter Maßstab,
			// ein Zehntel Zuschlag deckt ihr Wachstum.
			long bedarf = paketGroesse + (long)(new FileInfo(programm).Length * 1.1);

			if (HatZuWenigPlatz(Path.GetDirectoryName(programm), bedarf) || HatZuWenigPlatz(ladeOrdner, bedarf))
				return "Es ist zu wenig Speicherplatz frei.";
		}
		catch (Exception e)
		{
			return Melde("Der Ordner für den Download ließ sich nicht anlegen.", e);
		}

		return "";
	}

	private static bool HatZuWenigPlatz(string ordner, long bedarf)
	{
		try
		{
			string laufwerk = OS.GetName() == "Windows" ? Path.GetPathRoot(Path.GetFullPath(ordner)) : ordner;
			return new DriveInfo(laufwerk).AvailableFreeSpace < bedarf;
		}
		catch (Exception)
		{
			// Netzlaufwerke geben den freien Platz nicht immer preis. Dann entscheidet der Versuch.
			return false;
		}
	}

	/// <summary>
	/// Holt die Programmdatei aus dem Paket und legt sie als <c>.neu</c> neben die laufende. Alles andere im
	/// Paket bleibt liegen, damit kein Archiv Dateien an fremde Stellen schreiben kann.
	/// </summary>
	public static string Entpacke(string paket, string programm)
	{
		string neu = programm + EndungNeu;

		try
		{
			bool gefunden = paket.EndsWith(".zip") ? EntpackeZip(paket, neu) : EntpackeTar(paket, neu);

			if (!gefunden)
				return "Im Paket fehlt das Spiel.";

			if (!OperatingSystem.IsWindows())
				File.SetUnixFileMode(neu, File.GetUnixFileMode(programm));

			return "";
		}
		catch (Exception e)
		{
			LoescheDatei(neu);
			return Melde("Das Paket ließ sich nicht entpacken.", e);
		}
	}

	private static bool EntpackeZip(string paket, string ziel)
	{
		using var archiv = ZipFile.OpenRead(paket);
		var eintrag = archiv.GetEntry(SpielImZip);
		eintrag?.ExtractToFile(ziel, true);
		return eintrag != null;
	}

	private static bool EntpackeTar(string paket, string ziel)
	{
		using var datei = File.OpenRead(paket);
		using var entpackt = new GZipStream(datei, CompressionMode.Decompress);
		using var archiv = new TarReader(entpackt);

		while (archiv.GetNextEntry() is { } eintrag)
		{
			if (eintrag.Name != SpielImTar || eintrag.EntryType is not (TarEntryType.RegularFile or TarEntryType.V7RegularFile))
				continue;

			eintrag.ExtractToFile(ziel, true);
			return true;
		}

		return false;
	}

	/// <summary>
	/// Setzt die entpackte Fassung an die Stelle der laufenden. Der Dateiname bleibt, wie der Spieler ihn
	/// gewählt hat, damit Verknüpfungen weiter funktionieren.
	/// </summary>
	public static string Tausche(string programm)
	{
		string alt = programm + EndungAlt;

		try
		{
			File.Move(programm, alt, true);
		}
		catch (Exception e)
		{
			return Melde("Die Programmdatei ließ sich nicht austauschen.", e);
		}

		try
		{
			File.Move(programm + EndungNeu, programm);
			return "";
		}
		catch (Exception e)
		{
			return NimmZurueck(alt, programm) + Melde("Die Programmdatei ließ sich nicht austauschen.", e);
		}
	}

	/// <summary>Gibt der alten Fassung ihren Namen zurück; scheitert auch das, muss der Spieler es wissen.</summary>
	private static string NimmZurueck(string alt, string programm)
	{
		try
		{
			File.Move(alt, programm);
			return "";
		}
		catch (Exception e)
		{
			return Melde("Euer Spiel heißt jetzt „" + Path.GetFileName(alt) + "“, bitte benennt es wieder um. ", e);
		}
	}

	/// <summary>
	/// Löscht, was ein Update hinterlassen hat: die alte Fassung, halbfertige Dateien, den Download. Die alte
	/// Fassung bleibt, wenn keine neue an ihrer Stelle liegt – dann wäre sie das einzige Exemplar des Spiels.
	/// </summary>
	public static void RaeumeAuf(string programm, string ladeOrdner)
	{
		LoescheAlteFassung(programm);
		LoescheDatei(programm + EndungNeu);
		LoescheDownload(ladeOrdner);
	}

	public static void LoescheAlteFassung(string programm)
	{
		if (File.Exists(programm))
			LoescheDatei(programm + EndungAlt);
	}

	public static void LoescheDownload(string ladeOrdner)
	{
		try
		{
			if (Directory.Exists(ladeOrdner))
				Directory.Delete(ladeOrdner, true);
		}
		catch (Exception e)
		{
			GD.Print("Update: Der Download-Ordner bleibt bis zum nächsten Start liegen. " + e.Message);
		}
	}

	/// <summary>
	/// Läuft das Spiel noch ein zweites Mal? Beide teilen sich den Ordner, in den Godot die .NET-Dateien
	/// auspackt. Unter Windows hält die andere Fassung sie fest, und die neue startet dann nicht.
	/// </summary>
	public static bool LaeuftMehrfach()
	{
		using var eigener = Process.GetCurrentProcess();
		var gleichnamige = Process.GetProcessesByName(eigener.ProcessName);

		foreach (var prozess in gleichnamige)
			prozess.Dispose();

		return gleichnamige.Length > 1;
	}

	/// <summary>
	/// Die vollständigen Startparameter ohne den Programmpfad, damit der Neustart sie behält (etwa
	/// <c>--rendering-method gl_compatibility</c>). <c>OS.GetCmdlineArgs</c> taugt dafür nicht: Es verschweigt
	/// alles, was Godot selbst verarbeitet hat. Unter Linux ist in der exportierten Fassung auch der Weg über
	/// .NET leer, dort kennt sie nur der Kernel.
	/// </summary>
	public static string[] StarteParameter()
	{
		if (!OperatingSystem.IsLinux())
			return System.Environment.GetCommandLineArgs().Skip(1).ToArray();

		// Jeder Parameter endet mit einem Nullzeichen, nach dem letzten bleibt also ein leerer Rest.
		return File.ReadAllText("/proc/self/cmdline").Split('\0').SkipLast(1).Skip(1).ToArray();
	}

	private static void LoescheDatei(string pfad)
	{
		try
		{
			File.Delete(pfad);
		}
		catch (Exception e)
		{
			GD.Print("Update: " + Path.GetFileName(pfad) + " bleibt bis zum nächsten Start liegen. " + e.Message);
		}
	}

	/// <summary>Schreibt die technische Ursache ins Log und gibt den Satz für den Spieler zurück.</summary>
	private static string Melde(string satz, Exception ursache)
	{
		GD.Print("Update: " + satz + " " + ursache.Message);
		return satz;
	}
}
