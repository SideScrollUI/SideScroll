using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;

namespace SideScroll.Avalonia.Controls.Viewer;

/// <summary>
/// A templated control that renders the macOS-style close, minimize, and zoom (maximize) title bar buttons
/// and wires them to the parent <see cref="Window"/> actions.
/// </summary>
public class MacosTitleButtons : TemplatedControl
{
	protected Button? CloseButton { get; set; }
	protected Button? MinimizeButton { get; set; }
	protected Button? ZoomButton { get; set; }

	private Rect? _normalBounds;

	protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
	{
		base.OnApplyTemplate(e);

		CloseButton = e.NameScope.Find<Button>("CloseButton");
		MinimizeButton = e.NameScope.Find<Button>("MinimizeButton");
		ZoomButton = e.NameScope.Find<Button>("ZoomButton");

		// Attach handlers directly
		CloseButton?.Click += CloseWindow;
		MinimizeButton?.Click += MinimizeWindow;
		ZoomButton?.Click += MaximizeWindow;
	}

	private void CloseWindow(object? sender, RoutedEventArgs e)
	{
		if (TopLevel.GetTopLevel(this) is Window window)
		{
			window.Close();
		}
	}

	private void MinimizeWindow(object? sender, RoutedEventArgs e)
	{
		if (TopLevel.GetTopLevel(this) is Window window)
		{
			window.WindowState = WindowState.Minimized;
		}
	}

	private void MaximizeWindow(object? sender, RoutedEventArgs e)
	{
		if (TopLevel.GetTopLevel(this) is Window window)
		{
			if (window.WindowState == WindowState.Normal)
			{
				_normalBounds = new(
					x: window.Position.X,
					y: window.Position.Y,
					width: window.Width,
					height: window.Height
				);
				window.WindowState = WindowState.Maximized;
			}
			else
			{
				window.WindowState = WindowState.Normal;
				if (_normalBounds is { } rect)
				{
					window.Width = rect.Width;
					window.Height = rect.Height;
					window.Position = new PixelPoint((int)rect.X, (int)rect.Y);
				}
			}
		}
	}
}
