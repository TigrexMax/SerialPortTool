using Check.SPort.Models;

namespace Check.SPort.Infrastructure.Interfaces
{
    public interface ICommunicationClientFactory
    {
        ICommunicationClient Create(CommunicationSettings settings);
    }
}
