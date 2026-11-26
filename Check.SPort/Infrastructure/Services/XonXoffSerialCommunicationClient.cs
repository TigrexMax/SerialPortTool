using Check.SPort.Domain.Models;
using Check.SPort.Infrastructure.Interfaces;
using System;
using System.Collections.Generic;
using System.IO.Ports;
using System.Threading.Tasks;

namespace Check.SPort.Infrastructure.Services
{
    public class XonXoffSerialCommunicationClient : ICommunicationClient
    {
        private readonly SerialPortParams _settings;
        private SerialPort _serialPort;

        public XonXoffSerialCommunicationClient(SerialPortParams settings)
        {
            _settings = settings;
        }

        public event EventHandler<CommunicationLogEntry> LogReceived;

        public bool IsConnected => _serialPort?.IsOpen == true;

        public Task OpenAsync()
        {
            _serialPort = new SerialPort(_settings.PortName, _settings.BaudRate, _settings.Parity, _settings.DataBits, _settings.StopBits)
            {
                ReadTimeout = 5000,
                WriteTimeout = 5000,
                NewLine = Environment.NewLine,
                Handshake = _settings.HandshakeProp
            };
            _serialPort.DataReceived += SerialPort_DataReceived;
            _serialPort.ErrorReceived += SerialPort_ErrorReceived;
            _serialPort.Open();
            return Task.CompletedTask;
        }

        public Task CloseAsync()
        {
            if (_serialPort?.IsOpen == true)
            {
                _serialPort.Write("Y");
                LogReceived?.Invoke(this, new(CommunicationLogLevel.Info, "Y", CommunicationDirection.Tx));
                _serialPort.Close();
            }

            DisposeSerialPort();
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<string>> SendAsync(IEnumerable<string> commands)
        {
            foreach (var command in commands)
            {
                _serialPort.WriteLine(command);
                LogReceived?.Invoke(this, new(CommunicationLogLevel.Info, command, CommunicationDirection.Tx));
            }

            return Task.FromResult<IReadOnlyList<string>>([]);
        }

        public void Dispose() => DisposeSerialPort();

        private void SerialPort_ErrorReceived(object sender, SerialErrorReceivedEventArgs e)
        {
            LogReceived?.Invoke(this, new(CommunicationLogLevel.Error, $"Errore seriale: {e.EventType} ({(int)e.EventType})."));
        }

        private void SerialPort_DataReceived(object sender, SerialDataReceivedEventArgs e)
        {
            if (sender is SerialPort sp && sp.IsOpen)
            {
                LogReceived?.Invoke(this, new(CommunicationLogLevel.Info, sp.ReadExisting(), CommunicationDirection.Rx));
            }
        }

        private void DisposeSerialPort()
        {
            if (_serialPort == null)
            {
                return;
            }

            _serialPort.DataReceived -= SerialPort_DataReceived;
            _serialPort.ErrorReceived -= SerialPort_ErrorReceived;
            _serialPort.Dispose();
            _serialPort = null;
        }
    }
}
