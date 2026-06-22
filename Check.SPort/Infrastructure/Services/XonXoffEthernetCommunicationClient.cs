using Check.SPort.Domain.Models;
using Check.SPort.Infrastructure.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;

namespace Check.SPort.Infrastructure.Services
{
    public class XonXoffEthernetCommunicationClient : ICommunicationClient
    {
        private const string NakCode = "14";
        private const string XonCode = "11";

        private readonly EthernetParams _settings;
        private TcpClient _tcpClient;

        public XonXoffEthernetCommunicationClient(EthernetParams settings)
        {
            _settings = settings;
        }

        public event EventHandler<string> MessageReceived;

        public bool IsConnected => _tcpClient?.Connected == true;

        public Task OpenAsync()
        {
            _tcpClient = new TcpClient();
            _tcpClient.Connect(IPAddress.Parse(_settings.IpAddress), _settings.Port);
            return Task.CompletedTask;
        }

        public Task CloseAsync()
        {
            _tcpClient?.Close();
            _tcpClient?.Dispose();
            _tcpClient = null;
            return Task.CompletedTask;
        }

        public async Task<IReadOnlyList<string>> SendAsync(IEnumerable<string> commands)
        {
            var responses = new List<string>();
            var stream = _tcpClient.GetStream();

            foreach (var command in commands)
            {
                byte[] buffer = Encoding.ASCII.GetBytes(command);

                await SendCommandAsync(buffer, stream);
                var responseBuffer = await ReceiveResponseAsync(stream);

                if (responseBuffer.Length > 3)
                {
                    string controlCode = Encoding.ASCII.GetString(responseBuffer[^3..^1]);

                    if (controlCode == NakCode)
                    {
                        MessageReceived?.Invoke(this, "Errore ricevuto (NAK), in attesa di riprovare...");
                        await Task.Delay(1000);
                        await SendCommandAsync(buffer, stream);
                    }
                    else if (controlCode == XonCode)
                    {
                        MessageReceived?.Invoke(this, "Via libera ricevuta (Xon), posso continuare.");
                    }
                }

                responses.Add(Encoding.ASCII.GetString(responseBuffer));
            }

            return responses;
        }

        public void Dispose()
        {
            _tcpClient?.Dispose();
            _tcpClient = null;
        }

        private static async Task SendCommandAsync(byte[] buffer, NetworkStream stream)
        {
            await stream.WriteAsync(buffer);
            await stream.FlushAsync();
        }

        private static async Task<byte[]> ReceiveResponseAsync(NetworkStream stream)
        {
            byte[] buffer = new byte[256];
            int bytesRead = await stream.ReadAsync(buffer);
            return [.. buffer.Take(bytesRead)];
        }
    }
}
