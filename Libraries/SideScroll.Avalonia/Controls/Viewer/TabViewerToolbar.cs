using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Chrome;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Reactive;
using SideScroll.Avalonia.Controls.Toolbar;
using SideScroll.Extensions;
using SideScroll.Resources;
using SideScroll.Tabs;
using SideScroll.Tabs.Bookmarks;
using System.Collections.Specialized;
using System.Runtime.InteropServices;

namespace SideScroll.Avalonia.Controls.Viewer;

/// <summary>
/// The main navigation toolbar for a <see cref="TabViewer"/>, with back/forward/refresh navigation, optional bookmark link sharing,
/// and custom title bar support (including macOS traffic-light buttons or a logo button on Windows/Linux).
/// </summary>
public class TabViewerToolbar : TabControlToolbar
{
	/// <summary>Gets the tab viewer this toolbar belongs to.</summary>
	public TabViewer TabViewer { get; }

	/// <summary>Gets the project whose settings configure this toolbar.</summary>
	public Project Project => TabViewer.Project;

	/// <summary>Gets whether the custom title bar (draggable window chrome) is enabled for this project.</summary>
	public bool EnableCustomTitleBar => Project.UserSettings.EnableCustomTitleBar == true;

	/// <summary>Gets the logo / application icon button shown in the custom title bar. <c>null</c> on macOS.</summary>
	public ToolbarButton? ButtonLogo { get; protected set; }

	/// <summary>Gets the back navigation button.</summary>
	public ToolbarButton ButtonBack { get; protected set; }

	/// <summary>Gets the forward navigation button.</summary>
	public ToolbarButton ButtonForward { get; protected set; }

	/// <summary>Gets the refresh button.</summary>
	public ToolbarButton ButtonRefresh { get; protected set; }

	/// <summary>Gets the copy-link button, or <c>null</c> if link sharing is not available.</summary>
	public ToolbarButton? ButtonLink { get; protected set; }

	/// <summary>Gets the import-bookmark button, or <c>null</c> if not available.</summary>
	public ToolbarButton? ButtonImport { get; protected set; }

	/// <summary>Gets the window minimize button (custom title bar only).</summary>
	public ToolbarButton? ButtonMinimize { get; protected set; }

	/// <summary>Gets the window maximize/restore button (custom title bar only).</summary>
	public ToolbarButton? ButtonMaximize { get; protected set; }

	/// <summary>Gets the window close button (custom title bar only).</summary>
	public ToolbarButton? ButtonClose { get; protected set; }

	/// <summary>Gets the icon shown in the logo button, falling back to the SideScroll logo if none is configured.</summary>
	public IResourceView CustomTitleIcon => Project.ProjectSettings.CustomTitleIcon ?? Logo.Svg.SideScrollTranslucent;

	/// <summary>Gets whether the current OS is macOS.</summary>
	protected static bool IsMacOS => RuntimeInformation.IsOSPlatform(OSPlatform.OSX);

	/// <summary>Gets the display name of the project, used as the logo button tooltip.</summary>
	protected string ProjectName => Project.Name!;

	/// <summary>Initializes a new <see cref="TabViewerToolbar"/> for the given viewer, adding navigation buttons and optional link/import buttons.</summary>
	public TabViewerToolbar(TabViewer tabViewer)
	{
		TabViewer = tabViewer;
		Background = null;

		if (EnableCustomTitleBar && TabViewer.IsWindowed)
		{
			// The window has no title bar of its own to drag by, so the toolbar takes that role. Only a
			// hit testable area can, which the space between the controls needs a background for
			Background = Brushes.Transparent;
			WindowDecorationProperties.SetElementRole(this, WindowDecorationsElementRole.TitleBar);
			Children.CollectionChanged += Children_CollectionChanged;
		}

		if (EnableCustomTitleBar)
		{
			if (IsMacOS)
			{
				MacosTitleButtons macosTitleButtons = new();
				AddControl(macosTitleButtons);
			}
			else
			{
				ButtonLogo = AddButton(ProjectName, CustomTitleIcon, updateIconColors: false);
				ButtonLogo.Width = 42;
				ButtonLogo.DoubleTapped += ButtonLogo_DoubleTapped;
			}
			AddSeparator();
		}
		else if (!TabViewer.IsWindowed)
		{
			ButtonLogo = AddButton(ProjectName, CustomTitleIcon, updateIconColors: false);
			ButtonLogo.Width = 42;
			AddSeparator();
		}

		// HotKeys are handled in TabViewer
		ButtonBack = AddButton("Back (Alt + Left)", Icons.Svg.LeftArrow);
		ButtonBack.BindIsEnabled(nameof(BookmarkNavigator.CanSeekBackward), Project.Navigator);
		ButtonBack.Add(_ => TabViewer.SeekBackward());

		ButtonForward = AddButton("Forward (Alt + Right)", Icons.Svg.RightArrow);
		ButtonForward.BindIsEnabled(nameof(BookmarkNavigator.CanSeekForward), Project.Navigator);
		ButtonForward.Add(_ => TabViewer.SeekForward());

		AddSeparator();
		ButtonRefresh = AddButton("Refresh (Ctrl + R)", Icons.Svg.Refresh);
		ButtonRefresh.Add(Refresh);

		if (tabViewer.Project.ProjectSettings.EnableLinking)
		{
			AddSeparator();
			ButtonLink = AddButton("Link - Copy to Clipboard", Icons.Svg.Link);
			ButtonImport = AddButton("Import Link from Clipboard", Icons.Svg.Import);
		}
	}

	/// <summary>
	/// Keeps the controls added to a title bar toolbar usable, since everything inside it would
	/// otherwise drag the window like the toolbar itself does
	/// </summary>
	/// <remarks>
	/// Text and separators are left to drag the window, like the space around them
	/// </remarks>
	private void Children_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
	{
		if (e.NewItems == null) return;

		foreach (Control control in e.NewItems.OfType<Control>())
		{
			if (control is TextBlock or ToolbarSeparator || !control.IsHitTestVisible)
				continue;

			WindowDecorationProperties.SetElementRole(control, WindowDecorationsElementRole.User);
		}
	}

	private void ButtonLogo_DoubleTapped(object? sender, global::Avalonia.Input.TappedEventArgs e)
	{
		if (TopLevel.GetTopLevel(this) is Window window)
		{
			window.Close();
		}
	}

	/// <summary>Adds the fill spacer, title, version label, and optional window controls to the right side of the toolbar.</summary>
	public void AddRightControls()
	{
		AddFill();

		if (EnableCustomTitleBar)
		{
			if (IsMacOS)
			{
				ButtonLogo = AddButton(ProjectName, CustomTitleIcon, updateIconColors: false);
				ButtonLogo.HorizontalAlignment = HorizontalAlignment.Right;
			}
			AddTitle();
		}

		AddVersion();
		AddWindowControls();
	}

	/// <summary>Adds the project name as a non-interactive header text block to the toolbar.</summary>
	public void AddTitle()
	{
		var textBlock = new ToolbarHeaderTextBlock(ProjectName)
		{
			IsHitTestVisible = false,
		};
		AddControl(textBlock);
	}

	/// <summary>Adds the project version label to the right side of the toolbar and returns the created text block.</summary>
	public ToolbarHeaderTextBlock AddVersion()
	{
		string versionLabel = 'v' + Project.Version.Formatted();
#if DEBUG
		versionLabel += " *";
#endif
		var textBlock = new ToolbarHeaderTextBlock(versionLabel)
		{
			Margin = new Thickness(0, 0, 20, 0)
		};
		AddControl(textBlock);
		return textBlock;
	}

	/// <summary>Adds minimize, maximize, and close window buttons when using a custom title bar on Windows.</summary>
	public void AddWindowControls()
	{
		if (!EnableCustomTitleBar || IsMacOS || !TabViewer.IsWindowed) return;

		int buttonWidth = 44;

		ButtonMinimize = AddButton("Minimize", Icons.Svg.Minimize);
		ButtonMinimize.Width = buttonWidth;
		ButtonMinimize.Add(Minimize);

		ButtonMaximize = AddButton("Maximize", Icons.Svg.Restore);
		ButtonMaximize.Width = buttonWidth;
		ButtonMaximize.Add(Maximize);

		ButtonClose = AddButton("Close", Icons.Svg.Close);
		ButtonClose.Width = buttonWidth;
		ButtonClose.Classes.Add("close");
		ButtonClose.HighlightColorOverride = Colors.White;
		ButtonClose.Add(Close);

		SubscribeToWindowState();
	}

	private void Refresh(Call call)
	{
		TabViewer.Reload(call);
	}

	private void Minimize(Call call)
	{
		if (TopLevel.GetTopLevel(this) is Window window)
		{
			window.WindowState = WindowState.Minimized;
		}
	}

	private Rect? _normalBounds;

	private IDisposable? _windowStateSubscription;

	private void Maximize(Call call)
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

	private void Close(Call call)
	{
		if (TopLevel.GetTopLevel(this) is Window window)
		{
			window.Close();
		}
	}

	/// <summary>
	/// Tracks the host window's state so the maximize button can show the right icon
	/// </summary>
	/// <remarks>
	/// The toolbar isn't in the visual tree yet when the window controls are added, so this waits
	/// for the attach rather than polling for the window. A poll had no timeout,
	/// and a toolbar that never attached would spin for the life of the process holding itself
	/// </remarks>
	private void SubscribeToWindowState()
	{
		if (TopLevel.GetTopLevel(this) is Window hostWindow)
		{
			SubscribeToWindowState(hostWindow);
			return;
		}

		AttachedToVisualTree += TabViewerToolbar_AttachedToVisualTree;
	}

	private void TabViewerToolbar_AttachedToVisualTree(object? sender, VisualTreeAttachmentEventArgs e)
	{
		AttachedToVisualTree -= TabViewerToolbar_AttachedToVisualTree;

		if (TopLevel.GetTopLevel(this) is Window hostWindow)
		{
			SubscribeToWindowState(hostWindow);
		}
	}

	private void SubscribeToWindowState(Window hostWindow)
	{
		_windowStateSubscription?.Dispose();
		_windowStateSubscription = hostWindow
			.GetObservable(Window.WindowStateProperty)
			.Subscribe(new AnonymousObserver<WindowState>(OnWindowStateChanged));
	}

	/// <summary>Releases the window state subscription along with the toolbar's controls.</summary>
	public override void Dispose()
	{
		AttachedToVisualTree -= TabViewerToolbar_AttachedToVisualTree;
		Children.CollectionChanged -= Children_CollectionChanged;

		_windowStateSubscription?.Dispose();
		_windowStateSubscription = null;

		base.Dispose();
	}

	private void OnWindowStateChanged(WindowState state)
	{
		if (ButtonMaximize == null) return;

		if (state == WindowState.Maximized)
		{
			ButtonMaximize.SetImage(Icons.Svg.Restore);
			ToolTip.SetTip(ButtonMaximize, "Restore Down");
		}
		else
		{
			ButtonMaximize.SetImage(Icons.Svg.Maximize);
			ToolTip.SetTip(ButtonMaximize, "Maximize");
		}
	}
}
