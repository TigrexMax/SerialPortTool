using Check.SPort.Shared.Mvvm;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Collections.ObjectModel;
using System.IO.Ports;
using System.Linq;

namespace Check.SPort.Domain.Models
{
    public class SerialPortParams : BaseViewModel, IDataErrorInfo
    {
        private int _baudRate;
        private Parity _parity;
        private StopBits _stopBits;
        private int _dataBits;
        private string _portName;
        private Handshake _handshakeProp;
        private bool _dtr;
        private bool _rts;

        public SerialPortParams()
        {
            BaudRateList = new ObservableCollection<int>(GetBaudRates());
            Parities = new ObservableCollection<Parity>(Enum.GetValues(typeof(Parity)).Cast<Parity>());
            StopBitsList = new ObservableCollection<StopBits>(Enum.GetValues<StopBits>().Where(value => value != StopBits.None));
            DataBitsList = new ObservableCollection<int>(GetDataBits());
            Handshakes = new ObservableCollection<Handshake>(Enum.GetValues(typeof(Handshake)).Cast<Handshake>());
            RefreshFormValues();
        }

        public int BaudRate
        {
            get => _baudRate;
            set
            {
                _baudRate = value;
                OnPropertyChanged();
            }
        }

        public Parity Parity
        {
            get => _parity;
            set
            {
                _parity = value;
                OnPropertyChanged();
            }
        }

        public StopBits StopBits
        {
            get => _stopBits;
            set
            {
                _stopBits = value;
                OnPropertyChanged();
            }
        }

        public int DataBits
        {
            get => _dataBits;
            set
            {
                _dataBits = value;
                OnPropertyChanged();
            }
        }

        public string PortName
        {
            get => _portName;
            set
            {
                _portName = value;
                OnPropertyChanged();
            }
        }

        public Handshake HandshakeProp
        {
            get => _handshakeProp;
            set
            {
                _handshakeProp = value;
                OnPropertyChanged();
            }
        }

        public bool Dtr
        {
            get => _dtr;
            set
            {
                _dtr = value;
                OnPropertyChanged();
            }
        }

        public bool Rts
        {
            get => _rts;
            set
            {
                _rts = value;
                OnPropertyChanged();
            }
        }

        public ObservableCollection<int> BaudRateList { get; }
        public ObservableCollection<Parity> Parities { get; }
        public ObservableCollection<StopBits> StopBitsList { get; }
        public ObservableCollection<int> DataBitsList { get; }
        public ObservableCollection<Handshake> Handshakes { get; }

        public string Error => this[nameof(PortName)];

        public string this[string propertyName] =>
            propertyName == nameof(PortName) && string.IsNullOrWhiteSpace(PortName)
                ? "Seleziona una porta COM."
                : null;

        public void RefreshFormValues()
        {
            BaudRate = 9600;
            Parity = Parity.None;
            StopBits = StopBits.One;
            DataBits = 8;
            PortName = string.Empty;
            HandshakeProp = Handshake.None;
            Dtr = false;
            Rts = true;
        }

        private static List<int> GetBaudRates() => [9600, 19200, 38400, 59600];
        private static List<int> GetDataBits() => [7, 8];
    }
}
