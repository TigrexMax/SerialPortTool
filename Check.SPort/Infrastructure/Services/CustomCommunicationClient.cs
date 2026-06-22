using Check.SPort.Domain.Helper;
using Check.SPort.Domain.Models;
using Check.SPort.Infrastructure.Interfaces;
using Custom.CeFCom;
using Custom.CeFCom.Enums;
using Custom.CeFCom.PrinterCodePages;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using static Check.SPort.Domain.Helper.ClasseBaseEstensione;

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

        public event EventHandler<string> MessageReceived
        {
            add { }
            remove { }
        }

        public bool IsConnected => _customCommunication.SerialPortIsOpened || _customCommunication.EthernetPortIsOpened;

        public Task OpenAsync()
        {
            int result = _settings.IsSeriale ? OpenSerial() : OpenEthernet();

            if (result != 0)
            {
                throw new InvalidOperationException(_settings.IsSeriale ? "Error opening serial port." : "Error opening connection lan.");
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
                int operation = _customCommunication.EseguiComando(command, out string commandResponse);
                responses.Add($"{commandResponse} {(ErrorListEnum)operation}");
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
