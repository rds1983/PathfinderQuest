using System;
using Microsoft.Xna.Framework.Input;
using Myra.Graphics2D;
using Myra.Graphics2D.UI;
using PathfinderQuest.Model;

namespace PathfinderQuest.UI
{
	public partial class SceneScreen
	{
		private readonly ScriptedSceneDefinition _scene;
		private readonly ScriptedSceneRunner _runner;
		private readonly GameView _returnTo;
		private KeyboardState _previousKeyboardState;
		private bool _finished;

		public SceneScreen(
			ScriptedSceneDefinition scene,
			GameView returnTo,
			StoryState storyState = null,
			QuestLog questLog = null)
		{
			ArgumentNullException.ThrowIfNull(scene);
			ArgumentNullException.ThrowIfNull(returnTo);
			_scene = scene;
			_returnTo = returnTo;
			BuildUI();

			HorizontalAlignment = HorizontalAlignment.Stretch;
			VerticalAlignment = VerticalAlignment.Stretch;
			_portrait.ResizeMode = ImageResizeMode.KeepAspectRatio;
			_buttonContinue.Click += (_, _) => Advance();
			_buttonSkip.Click += (_, _) => Skip();
			_labelText.TouchDown += (_, _) => Advance();
			_labelSpeaker.TouchDown += (_, _) => Advance();
			_labelTitle.TouchDown += (_, _) => Advance();
			_labelPage.TouchDown += (_, _) => Advance();
			_portrait.TouchDown += (_, _) => Advance();

			_runner = new ScriptedSceneRunner(scene, storyState ?? PQ.StoryState, questLog ?? PQ.QuestLog);
			_previousKeyboardState = Keyboard.GetState();
			if (_runner.IsComplete)
				Finish();
			else
				Refresh();
		}

		public override void InternalRender(RenderContext context)
		{
			if (_finished)
			{
				base.InternalRender(context);
				return;
			}

			var keyboard = Keyboard.GetState();
			foreach (var key in keyboard.GetPressedKeys())
			{
				if (_previousKeyboardState.IsKeyDown(key))
					continue;
				if (key == Keys.Enter || key == Keys.Space || key == Keys.E)
				{
					Advance();
					break;
				}
			}
			_previousKeyboardState = keyboard;
			base.InternalRender(context);
		}

		private void Advance()
		{
			if (_finished)
				return;

			if (_runner.IsComplete)
			{
				Finish();
				return;
			}

			_runner.Advance();
			if (_runner.IsComplete)
			{
				Finish();
				return;
			}

			Refresh();
		}

		private void Skip()
		{
			if (_finished)
				return;
			_runner.SkipToEnd();
			Finish();
		}

		private void Refresh()
		{
			var step = _runner.CurrentVisualStep;
			if (step is null)
				return;

			_labelTitle.Text = _scene.Name;
			_labelPage.Text = $"{_runner.CurrentVisualNumber} / {_runner.VisualStepCount}";
			if (step.Kind == SceneStepKind.Dialogue)
			{
				_labelSpeaker.Text = step.Speaker;
				_labelSpeaker.Visible = true;
				_labelText.Text = step.Text;
				if (PQ.PortraitAtlas is not null && PQ.PortraitAtlas.Regions.TryGetValue(step.PortraitId, out var region))
				{
					_portrait.Renderable = region;
					_portrait.Visible = true;
				}
				else
				{
					_portrait.Renderable = null;
					_portrait.Visible = false;
				}
			}
			else
			{
				_labelSpeaker.Text = string.Empty;
				_labelSpeaker.Visible = false;
				_labelText.Text = step.Text;
				_portrait.Renderable = null;
				_portrait.Visible = false;
			}

			var isLast = _runner.CurrentVisualNumber >= _runner.VisualStepCount;
			_buttonContinue.Content = new Label { Text = isLast ? "Finish" : "Continue" };
		}

		private void Finish()
		{
			if (_finished)
				return;
			_finished = true;
			PQ.ShowScreen(_returnTo);
			PQ.SaveGameState();
		}
	}
}
