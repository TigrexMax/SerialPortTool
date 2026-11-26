using Check.SPort.Domain.Models;
using Check.SPort.Infrastructure.Interfaces;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Check.SPort.Infrastructure.Services
{
    public class NullCommunicationClient : ICommunicationClient
    {
        public event EventHandler<CommunicationLogEntry> LogReceived
        {
            add { }
            remove { }
        }

        public bool IsConnected => false;

        public Task OpenAsync() => throw new InvalidOperationException("No protocol selected.");
        public Task CloseAsync() => Task.CompletedTask;
        public Task<IReadOnlyList<string>> SendAsync(IEnumerable<string> commands) => Task.FromResult<IReadOnlyList<string>>([]);
        public void Dispose() { }
    }
}
