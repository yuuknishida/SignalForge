using System;
using System.Linq;
using System.Diagnostics;
using SignalForge.App.ViewModels;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using SignalForge.Core.Models;
using Avalonia.Interactivity;
using System.ComponentModel.Design;
using System.Runtime.InteropServices.Java;
using System.IO.Ports;
using CommunityToolkit.Mvvm.Input;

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
		if (ConnectedDevice.SelectedItem is not Device activeDevice) return;
		if (TopLevel.GetTopLevel(this) is not Window parentWindow) return;

		var editWindow = new EditSerialSettingsPopup(activeDevice);
		var result = await editWindow.ShowDialog<EditDialogResult>(parentWindow);

		switch (result)
		{
			case EditDialogResult.Saved:
				activeDevice.PortName = editWindow.SerialPortInput.Text!;
				activeDevice.Baudrate = (int)editWindow.BaudrateInput.SelectedItem!;
				activeDevice.DataBits = (int)editWindow.DatabitsInput.SelectedItem!;
				activeDevice.Parity = (Parity)editWindow.ParityInput.SelectedItem!;
				activeDevice.StopBits = (StopBits)editWindow.StopbitsInput.SelectedItem!;
				activeDevice.Handshake = (Handshake)editWindow.HandshakeInput.SelectedItem!;
				break;
		}
	}
}