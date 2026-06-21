using Check.SPort.Infrastructure;
using Check.SPort.Models;
using Microsoft.Extensions.Hosting;
using System;
using System.Windows;

namespace Check.SPort
{
    public partial class App : Application
    {
        private IHost _host;

        public static CommunicationSettings CommunicationSettings { get; } = new CommunicationSettings();
        public static IServiceProvider ServiceProvider { get; private set; }

        public App()
        {
            ServiceProvider = InizializzaServizi();
        }

        private IServiceProvider InizializzaServizi()
        {
            // Costruisco il Generic Host
            _host = ServiceExtension.CreateBuilderAppTool();

            return _host.Services;
        }
    }
}
