using System;
using Myra.Graphics2D.UI;
using PathfinderQuest.Model;

namespace PathfinderQuest.UI
{
	public partial class DialogueScreen
	{
		private readonly DialogueDefinition _definition;
		private int _pageIndex;

		public DialogueScreen(DialogueDefinition definition)
		{
			ArgumentNullException.ThrowIfNull(definition);
			_definition = definition;
			BuildUI();

			_portrait.ResizeMode = ImageResizeMode.KeepAspectRatio;
			_buttonBack.Click += (_, _) => GoToPreviousPage();
			_buttonNext.Click += (_, _) => Advance();
			_buttonLeave.Click += (_, _) => PQ.GameView.CloseOverlay();

			Refresh();
		}

		public void Advance()
		{
			if (_definition.Lines.Length == 0)
			{
				PQ.GameView.CloseOverlay();
				return;
			}

			if (_pageIndex < _definition.Lines.Length - 1)
			{
				_pageIndex++;
				Refresh();
				return;
			}

			PQ.GameView.CloseOverlay();
		}

		private void GoToPreviousPage()
		{
			if (_pageIndex <= 0)
				return;

			_pageIndex--;
			Refresh();
		}

		private void Refresh()
		{
			var lines = _definition.Lines;
			if (lines.Length == 0)
			{
				_labelSpeaker.Text = string.Empty;
				_labelText.Text = string.Empty;
				_labelPage.Text = string.Empty;
				_portrait.Renderable = null;
				_buttonBack.Enabled = false;
				_buttonNext.Enabled = true;
				SetNextButtonText("Done");
				return;
			}

			var line = lines[_pageIndex];
			_labelSpeaker.Text = line.Speaker;
			_labelText.Text = line.Text;
			_labelPage.Text = $"{_pageIndex + 1} / {lines.Length}";
			if (PQ.PortraitAtlas is not null && PQ.PortraitAtlas.Regions.TryGetValue(line.PortraitId, out var region))
				_portrait.Renderable = region;
			else
				_portrait.Renderable = null;

			_buttonBack.Enabled = _pageIndex > 0;
			_buttonNext.Enabled = true;
			SetNextButtonText(_pageIndex < lines.Length - 1 ? "Next" : "Done");
		}

		private void SetNextButtonText(string text)
		{
			_buttonNext.Content = new Label { Text = text };
		}
	}
}
