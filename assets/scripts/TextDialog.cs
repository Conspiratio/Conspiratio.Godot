using System.Threading.Tasks;
using Conspiratio.Lib.Allgemein;
using Godot;

namespace Conspiratio.Godot.assets.scripts;

/// <summary>
/// Kleiner Pergament-Dialog für generische Text- und Fehlermeldungen (implementiert <see cref="IShowText"/>).
/// Ein Rechtsklick/Esc oder der "Verstanden"-Button schließt ihn.
/// </summary>
public partial class TextDialog : DialogBase, IShowText
{
	[Export]
	public NodePath LabelTextPath { get; set; }

	private Label _labelText;
	private controls.LinkButtonWithSounds _linkButtonClose;

	protected override void OnReady()
	{
		_labelText = GetNode<Label>(LabelTextPath);
		_linkButtonClose = GetNode<controls.LinkButtonWithSounds>("Panel/NinePatchRect/LinkButtonClose");
	}

	public Task ShowDialog(string text)
	{
		_labelText.Text = text;

		// Erst einblenden, dann fokussieren: Ein unsichtbarer Knopf nimmt den Tastaturfokus nicht an.
		// Der Fokus bleibt unsichtbar, bis jemand die Tastatur benutzt – sonst wäre der Knopf eingefärbt.
		var geschlossen = ShowAndAwait();
		_linkButtonClose.GrabFocus(hideFocus: true);
		return geschlossen;
	}

	private void _on_link_button_close_pressed()
	{
		Close(DialogResultGame.OK);
	}
}
