using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using CommunityToolkit.Mvvm.Input;
using SignalForge.Core.Models;

namespace SignalForge.App.Views;

public partial class EditChannelPopup : Window
{
	public EditChannelPopup()
	{
		InitializeComponent();
	}

	public EditChannelPopup(DataChannel channel) : this()
	{
		ChannelNameInput.Text = channel.ChannelName;
		ChannelUnitInput.Text = channel.Unit;
	}

	public void SaveChannelEdit(object? sender, RoutedEventArgs e)
	{
		DataChannel dataChannel = new DataChannel
		{
			ChannelName = ChannelNameInput.Text ?? "",
			Unit = ChannelUnitInput.Text ?? ""
		};
		Close(EditDialogResult.Saved);
	}

	public void DeleteChannel(object? sender, RoutedEventArgs e)
	{
		Close(EditDialogResult.Deleted);
	}
}