using Check.SPort.Shared.Mvvm;
using System.ComponentModel;
using System.Net;

namespace Check.SPort.Domain.Models
{
    public class EthernetParams : BaseViewModel, IDataErrorInfo
    {
        private string _ipAddress;
        private string _portText;

        public EthernetParams()
        {
            RefreshFormValues();
        }

        public string IpAddress
        {
            get => _ipAddress;
            set
            {
                _ipAddress = value;
                OnPropertyChanged();
            }
        }

        public int Port
        {
            get => int.TryParse(PortText, out int port) ? port : 0;
            set => PortText = value.ToString();
        }

        public string PortText
        {
            get => _portText;
            set
            {
                _portText = value;
                OnPropertyChanged(nameof(Port));
                OnPropertyChanged();
            }
        }

        public string Error => this[nameof(IpAddress)] ?? this[nameof(PortText)];

        public string this[string propertyName] => propertyName switch
        {
            nameof(IpAddress) when !IPAddress.TryParse(IpAddress, out _) => "Inserisci un indirizzo IP valido.",
            nameof(PortText) when Port is < 1 or > 65535 => "Inserisci una porta TCP da 1 a 65535.",
            _ => null
        };

        public void RefreshFormValues()
        {
            IpAddress = "192.168.1.9";
            Port = 9100;
        }
    }
}
