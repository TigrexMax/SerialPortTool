using System;

namespace Check.SPort.Domain.Models
{
    public enum CommunicationLogLevel { Info, Warn, Error }

    public enum CommunicationDirection { Tx, Rx }

    public sealed record CommunicationLogEntry(
        CommunicationLogLevel Level,
        string Message,
        CommunicationDirection? Direction = null)
    {
        public DateTimeOffset Timestamp { get; } = DateTimeOffset.Now;
    }
}
