using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace SignalForge.Core.Models;

public partial class DataChannel : INotifyPropertyChanged
{
	private string _channelName = "";
	private string _unit = "";
	private string _data = "";
	private long _version;
	
	private readonly List<Sample> _samples = new();
	private readonly object _lock = new();
	public int MaxSamples { get; set; } = 10_000;

	public void AddSample(double value)
	{
		lock (_lock)
		{
			_samples.Add(new Sample { Value = value });
			_version++;

			if (_samples.Count > MaxSamples + 1000)
				_samples.RemoveRange(0, _samples.Count - MaxSamples);
		}
		Data = value.ToString("0.00#");
	}

	public Sample[] GetSamples()
	{
		lock (_lock) 
			return _samples.ToArray();
	}

	public string ChannelName
	{
		get => _channelName;
		set => SetProperty(ref _channelName, value);
	}

	public string Unit
	{
		get => _unit;
		set => SetProperty(ref _unit, value);
	}

	public string Data
	{
		get => _data;
		set => SetProperty(ref _data, value);
	}

	public long Version
	{
		get { lock (_lock) return _version; }
	}

	// --- INotifyPropertyChanged ---
	public event PropertyChangedEventHandler? PropertyChanged;

	protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
	{
		PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
	}

	protected bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
	{
		if (Equals(field, value)) return false;
		field = value;
		OnPropertyChanged(propertyName);
		return true;
	}
}