using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Layout;
using SideScroll.Avalonia.Controls.Converters;
using SideScroll.Avalonia.Controls.Flyouts;
using SideScroll.Avalonia.Themes;
using SideScroll.Avalonia.Utilities;
using SideScroll.Extensions;
using SideScroll.Resources;
using SideScroll.Tabs.Lists;
using SideScroll.Tasks;
using SideScroll.Utilities;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace SideScroll.Avalonia.Controls;

/// <summary>A calendar date picker that suppresses the default scroll-wheel date increment behavior on desktop.</summary>
public class TabCalendarDatePicker : CalendarDatePicker
{
	/// <inheritdoc/>
	protected override Type StyleKeyOverride => typeof(CalendarDatePicker);

	// Default behavior increments and decrements Date when scrolling left/right with the mousepad
	// This is probably useful for Mobile devices, but not Desktop
	// Override and do nothing instead
	protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
	{
	}
}

/// <summary>
/// A compound date-and-time picker that combines a <see cref="TabCalendarDatePicker"/> and a time text box,
/// both bound to a single <see cref="ListProperty"/> via a <see cref="DateTimeValueConverter"/>.
/// </summary>
public class TabDateTimePicker : Grid
{
	/// <summary>Gets the list property this picker is bound to.</summary>
	public ListProperty Property { get; }

	/// <summary>Gets the Avalonia binding shared by the date picker and time text box.</summary>
	public Binding Binding { get; }

	private readonly DateTimeValueConverter _dateTimeConverter;
	private TabCalendarDatePicker _datePicker;
	private TabTextBox _timeTextBox;
	private readonly TabImageButton? _copyButton;
	private readonly TabImageButton? _importButton;

	/// <summary>Initializes a new <see cref="TabDateTimePicker"/> bound to the given <paramref name="property"/>, creating the date picker and time text box controls.</summary>
	public TabDateTimePicker(ListProperty property)
	{
		Property = property;

		ColumnDefinitions = new ColumnDefinitions("*,*,Auto,Auto");
		RowDefinitions = new RowDefinitions("Auto");

		_dateTimeConverter = new DateTimeValueConverter();

		Binding = new Binding(Property.PropertyInfo.Name)
		{
			Converter = _dateTimeConverter,
			Mode = property.IsEditable ? BindingMode.TwoWay : BindingMode.OneWay,
			Source = Property.Object,
		};

		AddDatePicker();
		AddTimeTextBox();

		_copyButton = AddButton("Copy to Clipboard", Icons.Svg.Copy, 2, CopyToClipboardAsync);

		if (Property.IsEditable)
		{
			_importButton = AddButton("Import from Clipboard", Icons.Svg.Import, 3, ImportFromClipboardAsync);
		}
	}

	[MemberNotNull(nameof(_datePicker))]
	private void AddDatePicker()
	{
		_datePicker = new TabCalendarDatePicker
		{
			HorizontalAlignment = HorizontalAlignment.Stretch,
			VerticalAlignment = VerticalAlignment.Top, // Validation errors appear below controls
			VerticalContentAlignment = VerticalAlignment.Center,
			SelectedDateFormat = CalendarDatePickerFormat.Custom,
			CustomDateFormatString = "yyyy/M/d",
			PlaceholderText = "yyyy/M/d",
			MinWidth = 105,
			MaxWidth = TabForm.ControlMaxWidth,
			IsEnabled = Property.IsEditable,
		};

		if (!Property.IsEditable)
		{
			_datePicker.Background = SideScrollTheme.TextReadOnlyBackground;
		}

		_datePicker.Bind(CalendarDatePicker.SelectedDateProperty, Binding);
		Children.Add(_datePicker);
	}

	[MemberNotNull(nameof(_timeTextBox))]
	private void AddTimeTextBox()
	{
		_timeTextBox = new TabTextBox
		{
			IsReadOnly = !Property.IsEditable,
			PlaceholderText = "15:30:45",
			Margin = new Thickness(10, 0, 0, 0),
			MinWidth = 75,
			MaxWidth = TabForm.ControlMaxWidth,
			Focusable = true, // already set?
			[Grid.ColumnProperty] = 1,
		};

		if (!Property.IsEditable)
		{
			_timeTextBox.Background = SideScrollTheme.TextReadOnlyBackground;
			_timeTextBox.Foreground = SideScrollTheme.TextReadOnlyForeground;
		}

		_timeTextBox.Bind(TextBlock.TextProperty, Binding);
		Children.Add(_timeTextBox);
	}

	private TabImageButton AddButton(string tooltip, IResourceView resourcView, int column, CallActionAsync callActionAsync)
	{
		var button = new TabImageButton(tooltip, resourcView, null, 20)
		{
			Padding = new(2),
			HorizontalAlignment = HorizontalAlignment.Right,
			VerticalAlignment = VerticalAlignment.Center,
			CallActionAsync = callActionAsync,

			[ToolTip.TipProperty] = tooltip,
			[ColumnProperty] = column,
		};
		Children.Add(button);
		return button;
	}

	private async Task CopyToClipboardAsync(Call call)
	{
		if (Property.Value is DateTime dateTime)
		{
			await ClipboardUtils.SetTextAsync(this, dateTime.Format(TimeFormatType.Second)!);
			new MessageFlyout("Copied to Clipboard").ShowAt(_copyButton!);
		}
	}

	private async Task ImportFromClipboardAsync(Call call)
	{
		string? clipboardText = await ClipboardUtils.TryGetTextAsync(this);
		if (clipboardText == null)
		{
			new MessageFlyout("Clipboard is empty").ShowAt(_importButton!);
			return;
		}

		if (DateTimeUtils.TryParseTimeSpan(clipboardText, out TimeSpan timeSpan))
		{
			// Through SetTime(), which merges the time onto the date already held. Converting the
			// TimeSpan instead returned a string, which cast to a null DateTime and cleared the
			// property while the text box went on showing the imported time. It also reset the
			// converter's stored date, since converting reads it back out of the value it's given
			DateTime newDateTime = _dateTimeConverter.SetTime(timeSpan);

			Property.PropertyInfo.SetValue(Property.Object, newDateTime);
			_datePicker.SelectedDate = newDateTime;
			_timeTextBox.Text = timeSpan.ToString();
			new MessageFlyout("Imported Time").ShowAt(_importButton!);
		}
		else if (DateTimeUtils.TryParseDateTime(clipboardText, out DateTime dateTime))
		{
			Property.PropertyInfo.SetValue(Property.Object, dateTime);
			_datePicker.SelectedDate = dateTime;
			_timeTextBox.Text = (string)_dateTimeConverter.Convert(dateTime, typeof(string), null, CultureInfo.InvariantCulture)!;
			new MessageFlyout("Imported Date and Time").ShowAt(_importButton!);
		}
		else
		{
			new MessageFlyout($"Invalid Date or Time: {clipboardText}").ShowAt(_importButton!);
		}
	}
}
