using Check.SPort.Domain.Constants;
using Check.SPort.Domain.Models;
using Check.SPort.Infrastructure.Interfaces;

namespace Check.SPort.Infrastructure.Services
{
    public class CommunicationClientFactory : ICommunicationClientFactory
    {
        public ICommunicationClient Create(CommunicationSettings settings)
        {
            return settings.Protocol switch
            {
                ProtocolConstants.XonXoff or ProtocolConstants.XonXoffNoEcho when settings.IsSeriale => new XonXoffSerialCommunicationClient(settings.SerialPortSettings),
                ProtocolConstants.XonXoff or ProtocolConstants.XonXoffNoEcho when settings.IsEthernet => new XonXoffEthernetCommunicationClient(settings.EthernetSettings),
                ProtocolConstants.Custom or ProtocolConstants.CustomDll => new CustomCommunicationClient(settings),
                _ => new NullCommunicationClient()
            };
        }
    }
}
