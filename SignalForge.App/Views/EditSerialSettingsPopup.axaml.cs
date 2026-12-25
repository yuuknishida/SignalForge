using System.IO.Ports;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using SignalForge.Core.Models;

namespace SignalForge.App.Views;

public partial class EditSerialSettingsPopup : Window
{
	public EditSerialSettingsPopup()
	{
		InitializeComponent();
	}

	public EditSerialSettingsPopup(Device device) : this()
	{
		SerialPortInput.Text = device.PortName;
		BaudrateInput.SelectedItem = device.Baudrate;
		DatabitsInput.SelectedItem = device.DataBits;
		ParityInput.SelectedItem = device.Parity;
		StopbitsInput.SelectedItem = device.StopBits;
		HandshakeInput.SelectedItem = device.Handshake;
	}

	public void SaveSerialSettings(object? sender, RoutedEventArgs e)
	{
		Device device = new Device
		{
			Baudrate = (int)BaudrateInput.SelectedItem!,
			DataBits = DatabitsInput.SelectedIndex!,
			Parity = (Parity)ParityInput.SelectedItem!,
			StopBits = (StopBits)StopbitsInput.SelectedItem!,
			Handshake = (Handshake)HandshakeInput.SelectedItem!
		};

		Close(EditDialogResult.Saved);
	}
}