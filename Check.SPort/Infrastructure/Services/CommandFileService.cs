using Check.SPort.Domain.Constants;
using Check.SPort.Infrastructure.Interfaces;
using Microsoft.Win32;
using System;
using System.IO;

namespace Check.SPort.Infrastructure.Services
{
    public class CommandFileService : ICommandFileService
    {
        public string OpenCommandFile(string protocol)
        {
            var dialog = new OpenFileDialog
            {
                DefaultDirectory = Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
                Filter = GetFilter(protocol)
            };

            return dialog.ShowDialog() == true ? File.ReadAllText(dialog.FileName) : null;
        }

        private static string GetFilter(string protocol)
        {
            return protocol switch
            {
                ProtocolConstants.Custom or ProtocolConstants.CustomDll => "Designer file (*.dsf)|*.dsf|All files (*.*)|*.*",
                ProtocolConstants.XonXoff or ProtocolConstants.XonXoffNoEcho => "Text files (*.txt)|*.txt|All files (*.*)|*.*",
                _ => "All files (*.*)|*.*"
            };
        }
    }
}
