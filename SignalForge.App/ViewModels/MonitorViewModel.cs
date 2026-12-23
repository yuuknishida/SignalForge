using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.IO.Ports;
using SignalForge.Core.Models;
using System.Linq;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Diagnostics;
using System.ComponentModel.DataAnnotations;
namespace SignalForge.App.ViewModels;

public partial class MonitorViewModel : ViewModelBase
{
	public MonitorViewModel()
	{
		CurrentState = ConnectionState.Disconnected;
		recordingDisplay = "00:00:00";
		_ = MonitorPortAsync();
		recordingStatus = "Play";
	}
	// Serial Port Variables
	[ObservableProperty]
	public partial Device? ActiveDevice { get; set; } = new Device();
	public SerialPort? SerialPort;
	public Parity[] AvailableParities { get; } = Enum.GetValues<Parity>();
	public StopBits[] AvailableStopBits { get; } = Enum.GetValues<StopBits>();
	public Handshake[] AvailableHandshakes { get; } = Enum.GetValues<Handshake>();
	public int[] CommonBaudRates { get; } = { 9600, 19200, 38400, 57600, 115200 };
	public ObservableCollection<string> AvailablePorts { get; } = new();
	public ObservableCollection<DataChannel> DataChannels { get; } = new();
	[ObservableProperty]
	public partial DataChannel? SelectedChannel { get; set; }
	[ObservableProperty]
	public partial ConnectionState CurrentState { get; set; }

	// Recording
	private Stopwatch Stopwatch = new();
	[ObservableProperty]
	private string recordingDisplay;
	[ObservableProperty]
	private string recordingStatus;

	// Metrics Display Average, Min, Max, Range, Std dev, Median, RMS
	[ObservableProperty] private double average;
	[ObservableProperty] private double min;
	[ObservableProperty] private double max;
	[ObservableProperty] private double range;
	[ObservableProperty] private double stddev;
	[ObservableProperty] private double median;
	[ObservableProperty] private double rms;

	// CreateDataChannel
	// For creating new Channels for the microcontroller. 
	// Channels are the data receiving from the MCU
	// Connected to Add Channel Button in MonitorWindowView
	[RelayCommand]
	public void CreateDataChannel()
	{
		var channel = new DataChannel { ChannelName = $"Channel {DataChannels.Count + 1}", Unit = "na" };
		for(int i=0;i<100;i++){ channel.AddSample(Math.Sin(i / 20.0)); }
		DataChannels.Add(channel);
	}

	// MonitorPortAsync
	// Constant loop to monitor the serial connection.
	// handles when connection is disconnected or connecting
	private async Task MonitorPortAsync()
	{
		while (true)
		{
			try
			{
				RefreshPorts();
				UpdateRecordingTime();
				UpdateLiveAnalysis();
				string? name = ActiveDevice?.PortName;
				bool portExists = !string.IsNullOrEmpty(name) && AvailablePorts.Contains(name);

				if (portExists && CurrentState == ConnectionState.Disconnected)
				{
					await ConnectAsync();
				}
				else if (CurrentState == ConnectionState.Connected && (!portExists || SerialPort?.IsOpen != true))
				{
					await DisconnectAsync();

					if (ActiveDevice is not null)
						ActiveDevice.PortName = "";
				}
				else if (CurrentState == ConnectionState.Error && !portExists)
				{
					CurrentState = ConnectionState.Disconnected;
				}
			}
			catch (Exception ex)
			{
				System.Diagnostics.Debug.WriteLine(ex);
			}

			await Task.Delay(150);
		}
	}

	// Handles connecting from MCU
	private async Task ConnectAsync()
	{
		var device = ActiveDevice;
		if (device is null) return;
		CurrentState = ConnectionState.Connecting;

		try
		{
			var port = device.CreateSerialPort();
			await Task.Run(() => port.Open());
			SerialPort = port;
			CurrentState = ConnectionState.Connected;
			System.Diagnostics.Debug.WriteLine("System Connected");
		}
		catch (Exception ex)
		{
			System.Diagnostics.Debug.WriteLine($"Connect failed: {ex.Message}");
			CurrentState = ConnectionState.Error;
		}
	}

	// Handles disconnecting from MCU
	private async Task DisconnectAsync()
	{
		CurrentState = ConnectionState.Disconnecting;

		var port = SerialPort;
		SerialPort = null;

		await Task.Run(() =>
		{
			try { if (port?.IsOpen == true) port.Close(); }
			catch (Exception ex) { System.Diagnostics.Debug.WriteLine($"Close failed: {ex.Message}"); }

			try { port?.Dispose(); }
			catch (Exception ex) { System.Diagnostics.Debug.WriteLine($"Dispose failed: {ex.Message}"); }
		});
		System.Diagnostics.Debug.WriteLine("System Disconnected");
		CurrentState = ConnectionState.Disconnected;
	}

	// Constantly refreshes the port names the computer is connected to
	private void RefreshPorts()
	{
		var currentPorts = SerialPort.GetPortNames();

		foreach (var gone in AvailablePorts.Except(currentPorts).ToList())
			AvailablePorts.Remove(gone);
		foreach (var added in currentPorts.Except(AvailablePorts).ToList())
			AvailablePorts.Add(added);

		if (ActiveDevice is { PortName.Length: > 0 } && !AvailablePorts.Contains(ActiveDevice.PortName))
			ActiveDevice.PortName = "";
	}

	// Functions for Recorder module
	private void UpdateRecordingTime()
	{
		TimeSpan ts = TimeSpan.FromMilliseconds(Stopwatch.ElapsedMilliseconds);
		RecordingDisplay = ts.ToString(@"hh\:mm\:ss");
	}

	[RelayCommand]
	public void ToggleRecording()
	{
		if (!Stopwatch.IsRunning)
		{
			Stopwatch.Start();
			RecordingStatus = "Pause";
		}
		else
		{
			Stopwatch.Stop();
			RecordingStatus = "Play";
		}
	}

	[RelayCommand]
	public void ResetRecording()
	{
		Stopwatch.Reset();
		RecordingStatus = "Play";
		RecordingDisplay = "00:00:00";
	}

	// Live analysis metrics
	private DataChannel? _analysisChannel;
	private long _analysisVersion = -1;
	public void UpdateLiveAnalysis()
	{
		var channel = SelectedChannel;
		if (channel is null)
		{
			if (_analysisChannel is not null) { ClearAnalysis(); _analysisChannel = null; }
			return;
		}

		long version = channel.Version;
		if (channel == _analysisChannel && version == _analysisVersion) return;
		_analysisChannel = channel;
		_analysisVersion = version;

		double[] values = channel.GetSamples().Select(s => s.Value).ToArray();
		if (values.Length == 0) { ClearAnalysis(); return; }

		double avg = values.Average();
		double min = values.Min();
		double max = values.Max();

		// Average
		Average = avg;
		// Min
		Min = min;
		// Max
		Max = max;
		// Range
		Range = max - min;
		// Std dev
		Stddev = Math.Sqrt(values.Sum(v => (v - avg) * (v - avg)) / values.Length);
		// RMS
		Rms = Math.Sqrt(values.Sum(v => v * v) / values.Length);

		// Median
		Array.Sort(values);
		int mid = values.Length / 2;
		Median = values.Length % 2 == 1 ? values[mid] : (values[mid - 1] + values[mid]) / 2;
	}

	public void ClearAnalysis()
	{
		Min = Average = Max = Range = Stddev = Median = Rms = 0;
	}
}
