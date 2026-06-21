using Check.SPort.Utilities;
using Custom.CeFCom;
using Custom.CeFCom.Enums;
using Custom.CeFCom.PrinterCodePages;
using static Check.SPort.Models.ClasseBaseEstensione;

namespace Check.SPort.Models
{
    public class CommunicationSettings : BaseViewModel
    {
        public static string[] SupportedProtocols { get; } =
        [
            Costanti.XonXoff,
            Costanti.XonXoff_NoEcho,
            Costanti.Custom,
            Costanti.Custom_DLL
        ];

        private string _protocol;
        private CommunicationConnectionType _connectionType;

        public CommunicationSettings()
        {
            SerialPortSettings = new SerialPortParams();
            EthernetSettings = new EthernetParams();
            CustomCommunication = new CeFCom
            {
                CurrentProtocol = ProtocolTypeEnum.Custom,
                EncodingType = EncodingTypeEnum.Standard,
                LogLevel = LogLevelEnum.None
            };
            Reset();
        }

        public SerialPortParams SerialPortSettings { get; }
        public EthernetParams EthernetSettings { get; }
        public CeFCom CustomCommunication { get; }

        public string Protocol
        {
            get => _protocol;
            set
            {
                _protocol = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(Protocollo));
            }
        }

        public string Protocollo
        {
            get => Protocol;
            set => Protocol = value;
        }

        public CommunicationConnectionType ConnectionType
        {
            get => _connectionType;
            set
            {
                if (_connectionType == value)
                {
                    return;
                }

                _connectionType = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(IsSeriale));
                OnPropertyChanged(nameof(IsEthernet));
            }
        }

        public bool IsSeriale
        {
            get => ConnectionType == CommunicationConnectionType.Serial;
            set
            {
                if (value)
                {
                    ConnectionType = CommunicationConnectionType.Serial;
                }
                else if (ConnectionType == CommunicationConnectionType.Serial)
                {
                    ConnectionType = CommunicationConnectionType.None;
                }
            }
        }

        public bool IsEthernet
        {
            get => ConnectionType == CommunicationConnectionType.Ethernet;
            set
            {
                if (value)
                {
                    ConnectionType = CommunicationConnectionType.Ethernet;
                }
                else if (ConnectionType == CommunicationConnectionType.Ethernet)
                {
                    ConnectionType = CommunicationConnectionType.None;
                }
            }
        }

        public void Reset()
        {
            SerialPortSettings.RefreshFormValues();
            EthernetSettings.RefreshFormValues();
            Protocol = Costanti.XonXoff;
            ConnectionType = CommunicationConnectionType.Ethernet;
        }
    }
}
