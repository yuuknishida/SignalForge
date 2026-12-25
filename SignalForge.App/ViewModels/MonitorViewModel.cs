using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.IO.Ports;
using SignalForge.Core.Models;
using System.Linq;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Diagnostics;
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
	// The open port, null when disconnected
	private SerialPort? SerialPort;

	// Options lists for the connection settings UI
	public Parity[] AvailableParities { get; } = Enum.GetValues<Parity>();
	public StopBits[] AvailableStopBits { get; } = Enum.GetValues<StopBits>();
	public Handshake[] AvailableHandshakes { get; } = Enum.GetValues<Handshake>();
	public int[] CommonBaudRates { get; } = { 9600, 19200, 38400, 57600, 115200 };
	public ObservableCollection<string> AvailablePorts { get; } = new();

	// ---- Channels ----
	public ObservableCollection<DataChannel> DataChannels { get; } = new();
	[ObservableProperty]
	public partial DataChannel? SelectedChannel { get; set; }
	[ObservableProperty]
	public partial ConnectionState CurrentState { get; set; }

	// Recording
	private readonly Stopwatch _recordingStopwatch = new();
	[ObservableProperty]
	private string recordingDisplay;
	[ObservableProperty]
	private string recordingStatus;	// Holds toggle button text: "Play" or "Pause"

	// Metrics Display Average, Min, Max, Range, Std dev, Median, RMS
	[ObservableProperty] private double average;
	[ObservableProperty] private double min;
	[ObservableProperty] private double max;
	[ObservableProperty] private double range;
	[ObservableProperty] private double stddev;
	[ObservableProperty] private double median;
	[ObservableProperty] private double rms;

	// Adds a new channel {boudn to Add Channel button}
	// A channel represents one data stream received from the MCU
	[RelayCommand]
	public void CreateDataChannel()
	{
		var channel = new DataChannel { ChannelName = $"Channel {DataChannels.Count + 1}", Unit = "na" };
		// Nothing in this class reads from SerialPort yet. Remove once real acquisition is in place
		for(int i=0;i<100;i++){ channel.AddSample(Math.Sin(i / 20.0)); }
		DataChannels.Add(channel);
	}

	// Polls every 150 ms (plus work time): refreshes the port list, timer and statistics,
	// then connects or disconnects depending on whether the selected port is present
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

				// Auto-connect as soon as the selected port is available.
				if (portExists && CurrentState == ConnectionState.Disconnected)
				{
					await ConnectAsync();
				}
				// Port unplugged, deselected or closed underneath us.
				else if (CurrentState == ConnectionState.Connected && (!portExists || SerialPort?.IsOpen != true))
				{
					await DisconnectAsync();

					// Clear the selection so we don't immediately reconnect
					if (ActiveDevice is not null)
						ActiveDevice.PortName = "";
				}
				// Error is held until selection goes away, to avoid retrying every cycle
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

	// Opens a port for the active device and updates CurrentState
	private async Task ConnectAsync()
	{
		// Capture locally in case ActiveDevice changes while we await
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

	// Closes and releases the current port
	private async Task DisconnectAsync()
	{
		CurrentState = ConnectionState.Disconnecting;

		var port = SerialPort;
		SerialPort = null;

		// close off the UI thread. Close and dispose are guarded separate so that a failure in close does not skip dispose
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

	// Syncs AvailablePorts with the OS, changing only what differs so that UI binding are not reset on every poll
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

	// ---- Recording ----

	// Refreshes the elapsed time text.
	private void UpdateRecordingTime()
	{
		TimeSpan ts = TimeSpan.FromMilliseconds(_recordingStopwatch.ElapsedMilliseconds);
		RecordingDisplay = ts.ToString(@"hh\:mm\:ss");
	}

	// Starts, pauses or resumes the recording timer
	[RelayCommand]
	public void ToggleRecording()
	{
		if (!_recordingStopwatch.IsRunning)
		{
			_recordingStopwatch.Start();
			RecordingStatus = "Pause";
		}
		else
		{
			_recordingStopwatch.Stop();
			RecordingStatus = "Play";
		}
	}

	// Stops the timer and returns it to zero
	[RelayCommand]
	public void ResetRecording()
	{
		_recordingStopwatch.Reset();
		RecordingStatus = "Play";
		RecordingDisplay = "00:00:00";
	}

	// ---- Live Analysis ----

	// Channel and data version last analyzed, used to skip unchanged data.
	private DataChannel? _analysisChannel;
	private long _analysisVersion = -1;

	// Recalculates statistics when the selected channel or its data changes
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
