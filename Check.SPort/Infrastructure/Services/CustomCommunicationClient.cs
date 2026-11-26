using Check.SPort.Domain.Models;
using Check.SPort.Infrastructure.Extensions;
using Check.SPort.Infrastructure.Interfaces;
using Custom.CeFCom;
using Custom.CeFCom.Enums;
using Custom.CeFCom.PrinterCodePages;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Check.SPort.Infrastructure.Services
{
    public class CustomCommunicationClient : ICommunicationClient
    {
        private readonly CommunicationSettings _settings;
        private readonly CeFCom _customCommunication;

        public CustomCommunicationClient(CommunicationSettings settings)
        {
            _settings = settings;
            _customCommunication = new CeFCom
            {
                CurrentProtocol = ProtocolTypeEnum.Custom,
                EncodingType = EncodingTypeEnum.Standard,
                LogLevel = LogLevelEnum.None
            };
        }

        public event EventHandler<CommunicationLogEntry> LogReceived;

        public bool IsConnected => _customCommunication.SerialPortIsOpened || _customCommunication.EthernetPortIsOpened;

        public Task OpenAsync()
        {
            int result = _settings.IsSeriale ? OpenSerial() : OpenEthernet();

            if (result != 0)
            {
                var status = (ErrorListEnum)result;
                string message = $"CeFCom ha restituito {status} ({result}).";
                if (IsTimeout(status))
                {
                    throw new TimeoutException(message);
                }

                throw new InvalidOperationException(status switch
                {
                    ErrorListEnum.SERIAL_PORT_ALREADY_OPENED => $"Porta COM già aperta. {message}",
                    ErrorListEnum.DEVICE_NOT_PLUGGED => $"Dispositivo non collegato. {message}",
                    _ => message
                });
            }

            return Task.CompletedTask;
        }

        public Task CloseAsync()
        {
            if (IsConnected)
            {
                _customCommunication.CEFClose();
            }

            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<string>> SendAsync(IEnumerable<string> commands)
        {
            var responses = new List<string>();

            foreach (var command in commands)
            {
                LogReceived?.Invoke(this, new(CommunicationLogLevel.Info, command, CommunicationDirection.Tx));
                int operation = _customCommunication.EseguiComando(command, out string commandResponse);
                var status = (ErrorListEnum)operation;
                string response = $"{commandResponse} {status}";
                responses.Add(response);

                var level = operation == 0 ? CommunicationLogLevel.Info
                    : IsTimeout(status) ? CommunicationLogLevel.Warn : CommunicationLogLevel.Error;
                CommunicationDirection? direction = operation == 0 || !string.IsNullOrEmpty(commandResponse)
                    ? CommunicationDirection.Rx : null;
                LogReceived?.Invoke(this, new(level, response, direction));
            }

            return Task.FromResult<IReadOnlyList<string>>(responses);
        }

        public void Dispose()
        {
            if (IsConnected)
            {
                _customCommunication.CEFClose();
            }
        }

        private static bool IsTimeout(ErrorListEnum status) => status is
            ErrorListEnum.TIMEOUT or ErrorListEnum.NO_ANSWER_FROM_DEVICE;

        private int OpenSerial()
        {
            if (_customCommunication.SerialPortIsOpened)
            {
                _customCommunication.CEFClose();
            }

            var serial = _settings.SerialPortSettings;
            return _customCommunication.CEFOpen(
                serial.BaudRate,
                serial.DataBits,
                serial.StopBits,
                serial.Parity,
                serial.PortName,
                serial.HandshakeProp,
                serial.Dtr,
                serial.Rts);
        }

        private int OpenEthernet()
        {
            if (_customCommunication.EthernetPortIsOpened)
            {
                _customCommunication.CEFClose();
            }

            var ethernet = _settings.EthernetSettings;
            return _customCommunication.CEFOpenEth(ethernet.IpAddress, ethernet.Port);
        }
    }
}
