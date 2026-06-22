using Check.SPort.Infrastructure.Interfaces;
using Microsoft.Win32;
using System;
using System.IO;
using static Check.SPort.Domain.Helper.ClasseBaseEstensione;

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
                Costanti.Custom or Costanti.Custom_DLL => "Designer file (*.dsf)|*.dsf|All files (*.*)|*.*",
                Costanti.XonXoff or Costanti.XonXoff_NoEcho => "Text files (*.txt)|*.txt|All files (*.*)|*.*",
                _ => "All files (*.*)|*.*"
            };
        }
    }
}
