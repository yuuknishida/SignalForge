using System;
using System.ComponentModel;
using System.IO.Ports;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json.Serialization;

namespace SignalForge.Core.Models
{
	public class Device : INotifyPropertyChanged
	{
		private string _portName = "";
		private int _baudrate = 9600;
		private int _databits = 8;
		private Parity _parity = Parity.None;
		private StopBits _stopBits = StopBits.One;
		private Handshake _handshake = Handshake.None;
		private Encoding _encodingName = Encoding.UTF8;
		private bool _dtrEnable;
		private bool _rtsEnable;
		private int _readTimeout = 500;
		private int _writeTimeout = 500;

		private bool _isConnected;
		private long _bytesSent;
		private long _bytesReceived;

		public string PortName
		{
			get => _portName;
			set
			{
				SetProperty(ref _portName, value ?? "");
			}
		}

		public int Baudrate
		{
			get => _baudrate;
			set
			{
				SetProperty(ref _baudrate, value);
			}
		}

		public int DataBits
		{
			get => _databits;
			set
			{
				SetProperty(ref _databits, value);
			}
		}

		public Parity Parity
		{
			get => _parity;
			set
			{
				SetProperty(ref _parity, value);
			}
		}

		public StopBits StopBits
		{
			get => _stopBits;
			set
			{
				SetProperty(ref _stopBits, value);
			}
		}

		public Handshake Handshake
		{
			get => _handshake;
			set
			{
				SetProperty(ref _handshake, value);
			}
		}

		public Encoding EncodingName
		{
			get => _encodingName;
			set
			{
				SetProperty(ref _encodingName, value);
			}
		}

		public bool DtrEnable
		{
			get => _dtrEnable;
			set
			{
				SetProperty(ref _dtrEnable, value);
			}
		}

		public bool RtsEnable
		{
			get => _rtsEnable;
			set
			{
				SetProperty(ref _rtsEnable, value);
			}
		}

		public int ReadTimeout
		{
			get => _readTimeout;
			set
			{
				SetProperty(ref _readTimeout, value);
			}
		}

		public int WriteTimeout
		{
			get => _writeTimeout;
			set
			{
				SetProperty(ref _writeTimeout, value);
			}
		}

		public bool IsConnected
		{
			get => _isConnected;
			set
			{
				SetProperty(ref _isConnected, value);
			}
		}

		public long BytesSent
		{
			get => _bytesSent;
			set
			{
				SetProperty(ref _bytesSent, value);
			}
		}

		public long BytesReceived
		{
			get => _bytesReceived;
			set
			{
				SetProperty(ref _bytesReceived, value);
			}
		}

		public SerialPort CreateSerialPort()
		{
			return new SerialPort
			{
				PortName = this._portName,
				BaudRate = this._baudrate,
				DataBits = this._databits,
				Parity = this._parity,
				StopBits = this._stopBits,
				Handshake = this._handshake,
				Encoding = this._encodingName,
				DtrEnable = this._dtrEnable,
				RtsEnable = this._rtsEnable,
				ReadTimeout = this._readTimeout,
				WriteTimeout = this._writeTimeout
			};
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
}
