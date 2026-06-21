using Check.SPort.Infrastructure.Interfaces;
using Check.SPort.Models;
using static Check.SPort.Models.ClasseBaseEstensione;

namespace Check.SPort.Infrastructure.Services
{
    public class CommunicationClientFactory : ICommunicationClientFactory
    {
        public ICommunicationClient Create(CommunicationSettings settings)
        {
            return settings.Protocol switch
            {
                Costanti.XonXoff or Costanti.XonXoff_NoEcho when settings.IsSeriale => new XonXoffSerialCommunicationClient(settings.SerialPortSettings),
                Costanti.XonXoff or Costanti.XonXoff_NoEcho when settings.IsEthernet => new XonXoffEthernetCommunicationClient(settings.EthernetSettings),
                Costanti.Custom or Costanti.Custom_DLL => new CustomCommunicationClient(settings),
                _ => new NullCommunicationClient()
            };
        }
    }
}
