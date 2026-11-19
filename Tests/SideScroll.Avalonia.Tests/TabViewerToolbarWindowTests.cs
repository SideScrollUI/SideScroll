using Avalonia.Controls;
using Avalonia.Headless.NUnit;
using Avalonia.Interactivity;
using NUnit.Framework;
using SideScroll.Avalonia.Controls.Viewer;
using SideScroll.Tabs;
using SideScroll.Tabs.Settings;
using System.Runtime.InteropServices;

namespace SideScroll.Avalonia.Tests;

/// <summary>
/// The custom title bar replaces the window's own buttons, so its buttons have to find the window
/// they're in. Nothing reports it when they can't, the click is just ignored
/// </summary>
public class TabViewerToolbarWindowTests
{
	private static (Window, TabViewerToolbar) ShowViewer()
	{
		var project = new Project(new ProjectSettings(), new UserSettings
		{
			EnableCustomTitleBar = true,
		});
		var viewer = new TabViewer(project);
		viewer.Toolbar!.AddRightControls(); // The window does this, since it's what has window controls

		var window = new Window
		{
			Width = 800,
			Height = 600,
			Content = viewer,
		};
		HeadlessWindow.ShowAndSettle(window);

		return (window, viewer.Toolbar!);
	}

	private static void Click(Window window, Button button)
	{
		button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
		HeadlessWindow.Settle(window);
	}

	[AvaloniaTest, Description(
		"Avalonia 12 hosts a window's content under a root that isn't the Window, so looking the " +
		"window up through the visual root found nothing and the buttons did nothing")]
	public void MaximizeMaximizesTheWindow()
	{
		// macOS keeps its own title buttons instead
		Assume.That(RuntimeInformation.IsOSPlatform(OSPlatform.OSX), Is.False);

		(Window window, TabViewerToolbar toolbar) = ShowViewer();

		Click(window, toolbar.ButtonMaximize!);

		Assert.That(window.WindowState, Is.EqualTo(WindowState.Maximized));
	}

	[AvaloniaTest, Description("The minimize button minimizes the window it's in")]
	public void MinimizeMinimizesTheWindow()
	{
		Assume.That(RuntimeInformation.IsOSPlatform(OSPlatform.OSX), Is.False);

		(Window window, TabViewerToolbar toolbar) = ShowViewer();

		Click(window, toolbar.ButtonMinimize!);

		Assert.That(window.WindowState, Is.EqualTo(WindowState.Minimized));
	}

	[AvaloniaTest, Description("The close button closes the window it's in")]
	public void CloseClosesTheWindow()
	{
		Assume.That(RuntimeInformation.IsOSPlatform(OSPlatform.OSX), Is.False);

		(Window window, TabViewerToolbar toolbar) = ShowViewer();

		bool closed = false;
		window.Closed += (_, _) => closed = true;

		Click(window, toolbar.ButtonClose!);

		Assert.That(closed, Is.True);
	}
}
