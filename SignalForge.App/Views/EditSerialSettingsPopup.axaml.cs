using System;
using System.IO.Ports;
using Avalonia.Controls;
using Avalonia.Interactivity;
using SignalForge.Core.Models;

namespace SignalForge.App.Views;

public partial class EditSerialSettingsPopup : Window
{
	public Device? EditingDevice { get; private set; }

	public EditSerialSettingsPopup()
	{
		InitializeComponent();
	}

	public EditSerialSettingsPopup(Device device)
	{
		InitializeComponent();
		SerialPortName.Text = device.PortName;

		BaudrateInput.ItemsSource = new[]
		{
			9600, 19200, 38400, 57600, 115200, 230400, 460800
		};

		DatabitsInput.ItemsSource = new[] { 5, 6, 7, 8 };
		ParityInput.ItemsSource = Enum.GetValues<Parity>();
		StopbitsInput.ItemsSource = new[]
		{
			StopBits.One, StopBits.OnePointFive, StopBits.Two
		};
		HandshakeInput.ItemsSource = Enum.GetValues<Handshake>();

		BaudrateInput.SelectedItem = device.Baudrate;
		DatabitsInput.SelectedItem = device.DataBits;
		ParityInput.SelectedItem = device.Parity;
		StopbitsInput.SelectedItem = device.StopBits;
		HandshakeInput.SelectedItem = device.Handshake;
	}

	public void SaveSerialSettings(object? sender, RoutedEventArgs e)
	{
		if (BaudrateInput.SelectedItem is not int baudRate ||
				DatabitsInput.SelectedItem is not int dataBits ||
				ParityInput.SelectedItem is not Parity parity ||
				StopbitsInput.SelectedItem is not StopBits stopBits ||
				HandshakeInput.SelectedItem is not Handshake handshake)
			return;


		EditingDevice = new Device
		{
			PortName = SerialPortName.Text!,
			Baudrate = baudRate,
			DataBits = dataBits,
			Parity = parity,
			StopBits = stopBits,
			Handshake = handshake
		};

		Close(EditDialogResult.Saved);
	}

	public void CancelSettings(object? sender, RoutedEventArgs e)
	{
		Close(EditDialogResult.Cancelled);
	}
}