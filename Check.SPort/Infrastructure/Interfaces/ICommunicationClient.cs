using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Check.SPort.Infrastructure.Interfaces
{
    public interface ICommunicationClient : IDisposable
    {
        event EventHandler<string> MessageReceived;

        bool IsConnected { get; }
        Task OpenAsync();
        Task CloseAsync();
        Task<IReadOnlyList<string>> SendAsync(IEnumerable<string> commands);
    }
}
