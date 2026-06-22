using Check.SPort.Domain.Models;
using Check.SPort.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System.Threading.Tasks;
using System.Windows;

namespace Check.SPort
{
    public partial class App : Application
    {
        private readonly IHost _host;

        public static CommunicationSettings CommunicationSettings { get; } = new CommunicationSettings();

        public App()
        {
            _host = ServiceExtension.CreateBuilderAppTool();
        }

        protected override async void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            await _host.StartAsync();
            var mainWindow = _host.Services.GetRequiredService<MainWindow>();
            mainWindow.Show();
        }

        protected override async void OnExit(ExitEventArgs e)
        {
            await StopHostAsync();
            base.OnExit(e);
        }

        private async Task StopHostAsync()
        {
            await _host.StopAsync();
            _host.Dispose();
        }
    }
}
