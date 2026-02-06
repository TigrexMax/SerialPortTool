using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Check.SPort.Models
{
    public class EthernetParams : INotifyPropertyChanged
    {
        private string _ipAddress;
        private int _port;

        public EthernetParams()
        {
            RefreshFormValues();
        }

        public void RefreshFormValues()
        {
            if (this != null)
            {
                IpAddress = "192.168.1.9";
                Port = 9100;
            }
        }

        public string IpAddress
        {
            get => _ipAddress;
            set { _ipAddress = value; OnNotifyChanged(nameof(IpAddress)); }
        }

        public int Port
        {
            get => _port;
            set { _port = value; OnNotifyChanged(nameof(Port)); }
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnNotifyChanged([CallerMemberName] string propertyName = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
