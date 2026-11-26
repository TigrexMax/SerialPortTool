using Check.SPort.Shared.Mvvm;
using Check.SPort.Domain.Models;
using Check.SPort.Infrastructure.Interfaces;
using Check.SPort.Utilities;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Net.Sockets;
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
        private bool _operationInProgress;
        private bool _disposed;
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

            OnOffCommand = new AsyncRelayCommand(_ => ToggleConnectionAsync(), _ => !_operationInProgress && (IsConnection || CanOpenConnection));
            OpenCommand = new AsyncRelayCommand(_ => OpenConnectionAsync(), _ => CanOpenConnection);
            CloseCommand = new AsyncRelayCommand(_ => CloseConnectionAsync(), _ => IsConnection && !_operationInProgress);
            SendCommand = new AsyncRelayCommand(_ => SendCommandForProtocolAsync(), _ => IsConnection && !_operationInProgress && !string.IsNullOrWhiteSpace(Comandi));
            FileCommand = new RelayCommand(_ => OpenFileForComandi(), _ => IsConnection && !_operationInProgress);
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
        private bool CanOpenConnection => !IsConnection && !_operationInProgress && ConnectionError == null;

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
            _disposed = true;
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

            SetOperationInProgress(true);
            try
            {
                DisposeCommunicationClient();
                _communicationClient = _communicationClientFactory.Create(_settings);
                _communicationClient.LogReceived += CommunicationClient_LogReceived;
                await _communicationClient.OpenAsync();
                if (_disposed)
                {
                    return;
                }

                if (!_communicationClient.IsConnected)
                {
                    throw new InvalidOperationException("Il client non ha aperto la connessione.");
                }

                IsConnection = true;
                AppendLog(new(CommunicationLogLevel.Info, $"Connessione aperta con {EndpointName}."));
            }
            catch (Exception ex)
            {
                if (_disposed)
                {
                    return;
                }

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
                string message = $"Apertura di {EndpointName} fallita: {reason}";
                AppendLog(new(CommunicationLogLevel.Error, message));
                _notificationService.ShowMessage(message);
            }
            finally
            {
                SetOperationInProgress(false);
            }
        }

        private async Task CloseConnectionAsync()
        {
            SetOperationInProgress(true);
            try
            {
                if (_communicationClient != null)
                {
                    await _communicationClient.CloseAsync();
                    AppendLog(new(CommunicationLogLevel.Info, "Connessione chiusa."));
                }
            }
            catch (Exception ex)
            {
                if (_disposed)
                {
                    return;
                }

                string message = $"Chiusura della connessione fallita: {ex.Message}";
                AppendLog(new(CommunicationLogLevel.Error, message));
                _notificationService.ShowMessage(message);
            }
            finally
            {
                IsConnection = false;
                DisposeCommunicationClient();
                SetOperationInProgress(false);
            }
        }

        private async Task SendCommandForProtocolAsync()
        {
            SetOperationInProgress(true);
            try
            {
                await _communicationClient.SendAsync(GetCommands());
            }
            catch (Exception ex)
            {
                if (_disposed)
                {
                    return;
                }

                var level = ex is TimeoutException ? CommunicationLogLevel.Warn : CommunicationLogLevel.Error;
                string message = $"Invio o ricezione non riusciti: {ex.Message}";
                AppendLog(new(level, message));
                _notificationService.ShowMessage(message);
                if (_communicationClient?.IsConnected != true)
                {
                    IsConnection = false;
                    DisposeCommunicationClient();
                }
            }
            finally
            {
                Comandi = string.Empty;
                SetOperationInProgress(false);
            }
        }

        private void SetOperationInProgress(bool isInProgress)
        {
            _operationInProgress = isInProgress;
            CommandManager.InvalidateRequerySuggested();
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

        private void AppendLog(CommunicationLogEntry entry)
        {
            if (_disposed)
            {
                return;
            }

            string level = entry.Level.ToString().ToUpperInvariant();
            string direction = entry.Direction is { } value ? $" {value.ToString().ToUpperInvariant()}" : string.Empty;
            ResponseComandi += $"{entry.Timestamp:HH:mm:ss.fff} [{level}{direction}] {entry.Message}{Environment.NewLine}";
        }

        private void CommunicationClient_LogReceived(object sender, CommunicationLogEntry entry)
        {
            var dispatcher = AppUI.Current.Dispatcher;
            if (dispatcher.CheckAccess())
            {
                AppendLog(entry);
            }
            else
            {
                // Gli eventi seriali arrivano da un thread del driver, anche durante la chiusura.
                _ = dispatcher.InvokeAsync(() => AppendLog(entry));
            }
        }

        private void DisposeCommunicationClient()
        {
            if (_communicationClient == null)
            {
                return;
            }

            _communicationClient.LogReceived -= CommunicationClient_LogReceived;
            _communicationClient.Dispose();
            _communicationClient = null;
        }
        #endregion Methods
    }
}
