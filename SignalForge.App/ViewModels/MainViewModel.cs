using System.Threading;
using CommunityToolkit.Mvvm.ComponentModel;

namespace SignalForge.App.ViewModels;

public partial class MainViewModel : ViewModelBase
{
	public MonitorViewModel Monitor { get; } = new();
}
