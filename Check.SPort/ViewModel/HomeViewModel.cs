using Check.SPort.Domain.Helper;
using Check.SPort.Domain.Models;

namespace Check.SPort.ViewModel
{
    public class HomeViewModel : BaseViewModel
    {
        private readonly CommunicationSettings _settings;

        public HomeViewModel(CommunicationSettings settings)
        {
            _settings = settings;
        }

        public string CurrentProtocol => _settings.Protocol;
        public string CurrentMode => _settings.IsSeriale ? "Serial" : "Ethernet";
        public string CurrentEndpoint => _settings.IsSeriale
            ? string.IsNullOrWhiteSpace(_settings.SerialPortSettings.PortName) ? "No COM selected" : _settings.SerialPortSettings.PortName
            : $"{_settings.EthernetSettings.IpAddress}:{_settings.EthernetSettings.Port}";
        public string SerialSummary => $"{_settings.SerialPortSettings.BaudRate} baud, {_settings.SerialPortSettings.DataBits}{_settings.SerialPortSettings.Parity.ToString()[0]}{(int)_settings.SerialPortSettings.StopBits}";
        public string ToolScope => "Xon/Xoff and Custom RT communication testing";
    }
}
