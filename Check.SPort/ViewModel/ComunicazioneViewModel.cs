using Check.SPort.Shared.Mvvm;
using Check.SPort.Domain.Models;
using Check.SPort.Infrastructure.Interfaces;
using Check.SPort.Utilities;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Input;
using AppUI = Check.SPort.App;

namespace Check.SPort.ViewModel
{
    public class ComunicazioneViewModel : BaseViewModel, IDisposable
    {
        #region Fields
        private readonly CommunicationSettings _settings;
        private readonly ICommunicationClientFactory _communicationClientFactory;
        private readonly ICommandFileService _commandFileService;
        private readonly INotificationService _notificationService;
        private readonly IReceiptPreviewService _receiptPreviewService;
        private ICommunicationClient _communicationClient;
        private string _comandi;
        private string _responseComandi;
        private bool _isConnection;
        private bool _activeFlipper;
        private int _badgeCount;
        #endregion Fields

        public ComunicazioneViewModel(
            CommunicationSettings settings,
            ICommunicationClientFactory communicationClientFactory,
            ICommandFileService commandFileService,
            INotificationService notificationService,
            IReceiptPreviewService receiptPreviewService)
        {
            _settings = settings;
            _communicationClientFactory = communicationClientFactory;
            _commandFileService = commandFileService;
            _notificationService = notificationService;
            _receiptPreviewService = receiptPreviewService;

            NameProtocol = $"Protocol set {_settings.Protocol}";
            NameMode = $"Mode set {(_settings.IsSeriale ? "Seriale" : "Ethernet")} ";
            SerialPortSettings = _settings.SerialPortSettings;
            EthernetSettings = _settings.EthernetSettings;
            ReceiptPreview = new ReceiptPreviewViewModel(_receiptPreviewService);

            OnOffCommand = new AsyncRelayCommand(_ => ToggleConnectionAsync(), _ => IsConnection || CanOpenConnection);
            OpenCommand = new AsyncRelayCommand(_ => OpenConnectionAsync(), _ => CanOpenConnection);
            CloseCommand = new AsyncRelayCommand(_ => CloseConnectionAsync(), _ => IsConnection);
            SendCommand = new AsyncRelayCommand(_ => SendCommandForProtocolAsync(), _ => IsConnection && !string.IsNullOrWhiteSpace(Comandi));
            FileCommand = new RelayCommand(_ => OpenFileForComandi(), _ => IsConnection);
            ActiveFlipperCommand = new RelayCommand(_ => ActiveFlipper = !ActiveFlipper);
            ClearResponseCommand = new RelayCommand(_ => ResponseComandi = string.Empty);

            _settings.PropertyChanged += ConnectionSettingsChanged;
            SerialPortSettings.PropertyChanged += ConnectionSettingsChanged;
            EthernetSettings.PropertyChanged += ConnectionSettingsChanged;
        }

        #region Commands
        public ICommand OnOffCommand { get; }
        public ICommand OpenCommand { get; }
        public ICommand CloseCommand { get; }
        public ICommand SendCommand { get; }
        public ICommand FileCommand { get; }
        public ICommand ActiveFlipperCommand { get; }
        public ICommand ClearResponseCommand { get; }
        #endregion Commands

        #region Binding
        public string Comandi
        {
            get => _comandi;
            set
            {
                _comandi = value;
                OnPropertyChanged(nameof(Comandi));
                ReceiptPreview.UpdatePreview(_settings.Protocol, _comandi);
                CommandManager.InvalidateRequerySuggested();
            }
        }

        public string ResponseComandi
        {
            get => _responseComandi;
            set
            {
                _responseComandi = value;
                OnPropertyChanged(nameof(ResponseComandi));
                BadgeCount = _responseComandi?.Length ?? 0;
            }
        }

        public bool IsConnection
        {
            get => _isConnection;
            set
            {
                _isConnection = value;
                OnPropertyChanged(nameof(IsConnection));
                OnPropertyChanged(nameof(ConnectionStatus));
                CommandManager.InvalidateRequerySuggested();

                if (!IsConnection)
                {
                    Comandi = string.Empty;
                }
            }
        }

        public bool ActiveFlipper
        {
            get => _activeFlipper;
            set
            {
                _activeFlipper = value;
                OnPropertyChanged(nameof(ActiveFlipper));
            }
        }

        public int BadgeCount
        {
            get => _badgeCount;
            set
            {
                _badgeCount = value;
                OnPropertyChanged(nameof(BadgeCount));
            }
        }

        public string NameProtocol { get; }
        public string NameMode { get; }
        public ReceiptPreviewViewModel ReceiptPreview { get; }
        public string ProtocolName => _settings.Protocol;
        public string ModeName => _settings.IsSeriale ? "Serial" : "Ethernet";
        public string ConnectionStatus => IsConnection ? "Connected" : "Disconnected";
        public string EndpointName => _settings.IsSeriale
            ? string.IsNullOrWhiteSpace(SerialPortSettings.PortName) ? "No COM selected" : SerialPortSettings.PortName
            : $"{EthernetSettings.IpAddress}:{EthernetSettings.Port}";
        public string ConnectionError => _settings.GetConnectionError(_settings.ConnectionType, _settings.Protocol);
        private bool CanOpenConnection => !IsConnection && ConnectionError == null;

        public SerialPortParams SerialPortSettings { get; }
        public EthernetParams EthernetSettings { get; }
        #endregion Binding

        #region Methods

        private void ConnectionSettingsChanged(object sender, PropertyChangedEventArgs e)
        {
            OnPropertyChanged(nameof(ConnectionError));
            OnPropertyChanged(nameof(EndpointName));
            OnPropertyChanged(nameof(ProtocolName));
            OnPropertyChanged(nameof(ModeName));
            CommandManager.InvalidateRequerySuggested();
        }

        public void Dispose()
        {
            _settings.PropertyChanged -= ConnectionSettingsChanged;
            SerialPortSettings.PropertyChanged -= ConnectionSettingsChanged;
            EthernetSettings.PropertyChanged -= ConnectionSettingsChanged;
            DisposeCommunicationClient();
        }

        private async Task ToggleConnectionAsync()
        {
            if (IsConnection)
            {
                await CloseConnectionAsync();
            }
            else
            {
                await OpenConnectionAsync();
            }
        }

        private async Task OpenConnectionAsync()
        {
            if (!CanOpenConnection)
            {
                return;
            }

            try
            {
                DisposeCommunicationClient();
                _communicationClient = _communicationClientFactory.Create(_settings);
                _communicationClient.MessageReceived += CommunicationClient_MessageReceived;
                await _communicationClient.OpenAsync();
                if (!_communicationClient.IsConnected)
                {
                    throw new InvalidOperationException("Il client non ha aperto la connessione.");
                }

                IsConnection = true;
            }
            catch (Exception ex)
            {
                IsConnection = false;
                DisposeCommunicationClient();
                string reason = ex switch
                {
                    UnauthorizedAccessException when _settings.IsSeriale => "Porta COM occupata o accesso negato.",
                    SocketException { SocketErrorCode: SocketError.ConnectionRefused } => "Connessione rifiutata dal dispositivo.",
                    SocketException { SocketErrorCode: SocketError.HostUnreachable or SocketError.NetworkUnreachable } => "Dispositivo o rete non raggiungibile.",
                    SocketException { SocketErrorCode: SocketError.TimedOut } or TimeoutException => "Il dispositivo non ha risposto entro il tempo previsto.",
                    _ => ex.Message
                };
                _notificationService.ShowMessage($"Apertura di {EndpointName} fallita: {reason}");
            }
        }

        private async Task CloseConnectionAsync()
        {
            try
            {
                if (_communicationClient != null)
                {
                    await _communicationClient.CloseAsync();
                }
            }
            catch (Exception ex)
            {
                _notificationService.ShowMessage($"Error closing connection for [{_settings.Protocol}]: {ex.Message}.");
            }
            finally
            {
                IsConnection = false;
                DisposeCommunicationClient();
            }
        }

        private async Task SendCommandForProtocolAsync()
        {
            ResponseComandi = string.Empty;

            try
            {
                var responses = await _communicationClient.SendAsync(GetCommands());

                foreach (var response in responses)
                {
                    ScriviResponseBox(response);
                }
            }
            catch (Exception ex)
            {
                _notificationService.ShowMessage($"Error connection for [{_settings.Protocol}]: {ex.Message}.");
            }
            finally
            {
                Comandi = string.Empty;
            }
        }

        private void OpenFileForComandi()
        {
            Comandi = string.Empty;
            string fileContent = _commandFileService.OpenCommandFile(_settings.Protocol);

            if (string.IsNullOrEmpty(fileContent))
            {
                return;
            }

            Comandi = fileContent;
            _notificationService.ShowMessage("Eseguo questi comandi?", "Si", () => SendCommand.Execute(null));
        }

        private IEnumerable<string> GetCommands()
        {
            return (Comandi ?? string.Empty)
                .Replace("\r\n", "\n")
                .Replace('\r', '\n')
                .Split('\n');
        }

        private void ScriviResponseBox(string riga)
        {
            StringBuilder sb = new(ResponseComandi);
            sb.AppendLine(riga);
            ResponseComandi = sb.ToString();
        }

        private void CommunicationClient_MessageReceived(object sender, string message)
        {
            AppUI.Current.Dispatcher.Invoke(() => _notificationService.ShowMessage(message));
        }

        private void DisposeCommunicationClient()
        {
            if (_communicationClient == null)
            {
                return;
            }

            _communicationClient.MessageReceived -= CommunicationClient_MessageReceived;
            _communicationClient.Dispose();
            _communicationClient = null;
        }
        #endregion Methods
    }
}
