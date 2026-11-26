using Check.SPort.Domain.Models;
using Check.SPort.Infrastructure.Interfaces;
using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Check.SPort.Infrastructure.Services
{
    public class XonXoffEthernetCommunicationClient : ICommunicationClient
    {
        private const string NakCode = "14";
        private const string XonCode = "11";
        private static readonly TimeSpan NetworkTimeout = TimeSpan.FromSeconds(5);

        private readonly EthernetParams _settings;
        private TcpClient _tcpClient;

        public XonXoffEthernetCommunicationClient(EthernetParams settings)
        {
            _settings = settings;
        }

        public event EventHandler<CommunicationLogEntry> LogReceived;

        public bool IsConnected => _tcpClient?.Connected == true;

        public async Task OpenAsync()
        {
            _tcpClient = new TcpClient();
            using var timeout = new CancellationTokenSource(NetworkTimeout);
            try
            {
                await _tcpClient.ConnectAsync(IPAddress.Parse(_settings.IpAddress), _settings.Port, timeout.Token);
            }
            catch (OperationCanceledException) when (timeout.IsCancellationRequested)
            {
                throw new TimeoutException("Il dispositivo non ha risposto entro il tempo previsto.");
            }
        }

        public Task CloseAsync()
        {
            Dispose();
            return Task.CompletedTask;
        }

        public async Task<IReadOnlyList<string>> SendAsync(IEnumerable<string> commands)
        {
            var responses = new List<string>();
            var stream = _tcpClient.GetStream();

            foreach (var command in commands)
            {
                if (command.Length == 0)
                {
                    continue;
                }

                byte[] buffer = Encoding.ASCII.GetBytes(command);

                await SendCommandAsync(buffer, stream);
                var responseBuffer = await ReceiveResponseAsync(stream);
                string response = Encoding.ASCII.GetString(responseBuffer);
                LogReceived?.Invoke(this, new(CommunicationLogLevel.Info, response, CommunicationDirection.Rx));

                if (responseBuffer.Length > 3)
                {
                    string controlCode = Encoding.ASCII.GetString(responseBuffer[^3..^1]);

                    if (controlCode == NakCode)
                    {
                        LogReceived?.Invoke(this, new(CommunicationLogLevel.Warn, "Ricevuto NAK. Invio nuovamente il comando."));
                        await Task.Delay(1000);
                        await SendCommandAsync(buffer, stream);
                    }
                    else if (controlCode == XonCode)
                    {
                        LogReceived?.Invoke(this, new(CommunicationLogLevel.Info, "Ricevuto XON."));
                    }
                }

                responses.Add(response);
            }

            return responses;
        }

        public void Dispose()
        {
            _tcpClient?.Dispose();
            _tcpClient = null;
        }

        private async Task SendCommandAsync(byte[] buffer, NetworkStream stream)
        {
            await stream.WriteAsync(buffer);
            await stream.FlushAsync();
            LogReceived?.Invoke(this, new(CommunicationLogLevel.Info, Encoding.ASCII.GetString(buffer), CommunicationDirection.Tx));
        }

        private async Task<byte[]> ReceiveResponseAsync(NetworkStream stream)
        {
            byte[] buffer = new byte[256];
            using var timeout = new CancellationTokenSource(NetworkTimeout);
            try
            {
                int bytesRead = await stream.ReadAsync(buffer, timeout.Token);
                if (bytesRead == 0)
                {
                    Dispose();
                    throw new IOException("Il dispositivo ha chiuso la connessione TCP.");
                }

                return buffer[..bytesRead];
            }
            catch (OperationCanceledException) when (timeout.IsCancellationRequested)
            {
                Dispose();
                throw new TimeoutException("Nessuna risposta TCP entro 5 secondi. Connessione chiusa.");
            }
        }
    }
}
