using Check.SPort.Domain.Models;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Check.SPort.Infrastructure.Interfaces
{
    public interface ICommunicationClient : IDisposable
    {
        event EventHandler<CommunicationLogEntry> LogReceived;

        bool IsConnected { get; }
        Task OpenAsync();
        Task CloseAsync();
        Task<IReadOnlyList<string>> SendAsync(IEnumerable<string> commands);
    }
}
