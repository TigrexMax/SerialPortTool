using Check.SPort.Shared.Mvvm;
using Check.SPort.Domain.Models;
using Check.SPort.Domain.Enumerators;
using Check.SPort.Infrastructure.Interfaces;
using Check.SPort.Utilities;
using Custom.CeFCom.Enums;
using Custom.CeFCom.PrinterCodePages;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO.Ports;
using System.Linq;
using System.Windows.Input;

namespace Check.SPort.ViewModel
{
    public class SettingsViewModel : BaseViewModel
    {
        #region Fields
        private readonly INotificationService _notificationService;
        private CommunicationSettings _settingReg;
        private string _selectedProtocolConnection;
        private string selectedProtocol;
        private string selectedLogLevel;
        private string selectedEncoding;
        private bool _isSeriale;
        private bool _isEthernet;
        #endregion Fields

        public SettingsViewModel(CommunicationSettings settings, INotificationService notificationService)
        {
            _notificationService = notificationService;
            SettingReg = settings;

            Protocols = new ObservableCollection<string>(Enum.GetNames(typeof(ProtocolTypeEnum)));
            LogLevels = new ObservableCollection<string>(Enum.GetNames(typeof(LogLevelEnum)));
            Encodings = new ObservableCollection<string>(Enum.GetNames(typeof(EncodingTypeEnum)));
            SerialPorts = new ObservableCollection<string>(SerialPort.GetPortNames());

            SelectedProtocol = Protocols[0];
            SelectedLogLevel = LogLevels[0];
            SelectedEncoding = Encodings[0];

            IsEthernet = SettingReg.IsEthernet;
            IsSerial = SettingReg.IsSeriale;
            SelectedProtocolConnection = SettingReg.Protocollo;

            SearchPortCOMCommand = new RelayCommand(SearchPortCOM);
            SaveCommand = new RelayCommand(SaveSetting, _ => SettingReg.GetConnectionError(SelectedConnectionType, SelectedProtocolConnection) == null);
            ResetSettingsCommand = new RelayCommand(RefreshSettingsCassa);

            ProtocolConnections = new ObservableCollection<string>(CommunicationSettings.SupportedProtocols);
        }

        #region Commands
        public ICommand SaveCommand { get; }
        public ICommand ResetSettingsCommand { get; }
        public ICommand SearchPortCOMCommand { get; }
        #endregion Commands

        #region Binding
        public CommunicationSettings SettingReg
        {
            get => _settingReg;
            set
            {
                _settingReg = value;
                OnPropertyChanged(nameof(SettingReg));
            }
        }

        public ObservableCollection<string> Protocols { get; set; }
        public ObservableCollection<string> LogLevels { get; set; }
        public ObservableCollection<string> Encodings { get; set; }
        public ObservableCollection<string> SerialPorts { get; set; }
        public ObservableCollection<string> ProtocolConnections { get; }

        public bool IsSerial
        {
            get => _isSeriale;
            set
            {
                _isSeriale = value;
                OnPropertyChanged(nameof(IsSerial));
                CommandManager.InvalidateRequerySuggested();
            }
        }

        public bool IsEthernet
        {
            get => _isEthernet;
            set
            {
                _isEthernet = value;
                OnPropertyChanged(nameof(IsEthernet));
                CommandManager.InvalidateRequerySuggested();
            }
        }

        public string SelectedProtocol
        {
            get => selectedProtocol;
            set
            {
                selectedProtocol = value;
                OnPropertyChanged(nameof(SelectedProtocol));
            }
        }

        public string SelectedLogLevel
        {
            get => selectedLogLevel;
            set
            {
                selectedLogLevel = value;
                OnPropertyChanged(nameof(SelectedLogLevel));
            }
        }

        public string SelectedEncoding
        {
            get => selectedEncoding;
            set
            {
                selectedEncoding = value;
                OnPropertyChanged(nameof(SelectedEncoding));
            }
        }

        public string SelectedProtocolConnection
        {
            get => _selectedProtocolConnection;
            set
            {
                _selectedProtocolConnection = value;
                OnPropertyChanged(nameof(SelectedProtocolConnection));
                CommandManager.InvalidateRequerySuggested();
            }
        }
        #endregion Binding

        #region Methods
        private void SearchPortCOM(object sender)
        {
            var previousPorts = SerialPorts.ToList();
            string selectedPort = SettingReg.SerialPortSettings.PortName;
            UpdateSerialPorts(SerialPort.GetPortNames(), selectedPort);
            _notificationService.ShowMessage(
                SerialPorts.Count == 0 ? "Nessuna porta COM rilevata." : "Ricerca porte COM completata!",
                "Annulla", () => UpdateSerialPorts(previousPorts, selectedPort));
        }

        private void UpdateSerialPorts(IEnumerable<string> ports, string selectedPort)
        {
            SerialPorts = new ObservableCollection<string>(ports);
            OnPropertyChanged(nameof(SerialPorts));
            SettingReg.SerialPortSettings.PortName = SerialPorts.Contains(selectedPort) ? selectedPort : string.Empty;
            CommandManager.InvalidateRequerySuggested();
        }

        private CommunicationConnectionType SelectedConnectionType => IsEthernet
            ? CommunicationConnectionType.Ethernet
            : IsSerial ? CommunicationConnectionType.Serial : CommunicationConnectionType.None;

        private void SaveSetting(object sender)
        {
            if (SettingReg.GetConnectionError(SelectedConnectionType, SelectedProtocolConnection) != null)
            {
                return;
            }

            SettingReg.ConnectionType = SelectedConnectionType;
            SettingReg.Protocollo = SelectedProtocolConnection;
            _notificationService.ShowMessage("Salvataggio impostazioni effettuato!");
        }

        private void RefreshSettingsCassa(object sender)
        {
            SettingReg.SerialPortSettings.RefreshFormValues();
            SettingReg.EthernetSettings.RefreshFormValues();
            _notificationService.ShowMessage("Impostazioni ripristinate!");
        }
        #endregion Methods
    }
}
