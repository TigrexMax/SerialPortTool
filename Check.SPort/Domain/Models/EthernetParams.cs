using Check.SPort.Domain.Helper;

namespace Check.SPort.Domain.Models
{
    public class EthernetParams : BaseViewModel
    {
        private string _ipAddress;
        private int _port;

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
            get => _port;
            set
            {
                _port = value;
                OnPropertyChanged();
            }
        }

        public void RefreshFormValues()
        {
            IpAddress = "192.168.1.9";
            Port = 9100;
        }
    }
}
