using System;
using System.Linq;
using SignalForge.App.ViewModels;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;
using SignalForge.Core.Models;
using Avalonia.Interactivity;
using System.IO.Ports;
using AvaloniaUI.DiagnosticsProtocol;

namespace SignalForge.App.Views;

public partial class MonitorWindowView : UserControl
{
	private readonly DispatcherTimer _plotTimer = new() { Interval = TimeSpan.FromMilliseconds(100) };
	public MonitorWindowView()
	{
		InitializeComponent();
		_plotTimer.Tick += (_, _) => RefreshPlot();
		_plotTimer.Start();
	}

	private void RefreshPlot()
	{
		try
		{
			if (DataContext is not MonitorViewModel vm) return;
			var channel = ChannelList.SelectedItem as DataChannel ?? vm.DataChannels.FirstOrDefault();
			if (channel is null) return;

			double[] ys = channel.GetSamples().Select(s => s.Value).ToArray();
			if (ys.Length == 0) return;

			LiveGraph.Plot.Clear();
			LiveGraph.Plot.Add.Signal(ys);
			LiveGraph.Plot.Axes.AutoScale();
			LiveGraph.Refresh();
		}
		catch (Exception ex)
		{
			System.Diagnostics.Debug.WriteLine($"Refresh failed: {ex}");
			_plotTimer.Stop();
		}
	}

	private async void OnEditChannelDoubleTapped(object? sender, TappedEventArgs e)
	{
		if (ChannelList.SelectedItem is not DataChannel selectedChannel) return;

		if (TopLevel.GetTopLevel(this) is not Window parentWindow) return;

		var editWindow = new EditChannelPopup(selectedChannel);
		var result = await editWindow.ShowDialog<EditDialogResult>(parentWindow);

		switch (result)
		{
			case EditDialogResult.Saved:
				selectedChannel.ChannelName = editWindow.ChannelNameInput?.Text ?? string.Empty;
				selectedChannel.Unit = editWindow.ChannelUnitInput?.Text ?? string.Empty;
				break;

			case EditDialogResult.Deleted:
				if (DataContext is MonitorViewModel vm)
					vm.DataChannels.Remove(selectedChannel);
				break;
		}
	}

	private async void OpenSerialSettingsPopup(object? sender, RoutedEventArgs e)
	{
		if (DataContext is not MonitorViewModel vm) return;
		if (vm.ActiveDevice is not Device activeDevice) return;
		if (TopLevel.GetTopLevel(this) is not Window parentWindow) return;
		if (!activeDevice.IsConnected) return;

		var editWindow = new EditSerialSettingsPopup(activeDevice);
		var result = await editWindow.ShowDialog<EditDialogResult>(parentWindow);

		if (result != EditDialogResult.Saved ||
				editWindow.EditingDevice is not Device updatedDevice) return;

		await vm.ApplyDeviceSettingsAsync(updatedDevice);
	}
}