using Check.SPort.Infrastructure.Interfaces;
using Check.SPort.Infrastructure.Services;
using Check.SPort.ViewModel;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Check.SPort.Infrastructure
{
    public static class ServiceExtension
    {
        public static IHost CreateBuilderAppTool()
        {
            return Host.CreateDefaultBuilder()
                .ConfigureServices((_, services) =>
                {
                    services.AddServices();
                    services.AddViewModel();
                })
                .Build();
        }

        private static IServiceCollection AddServices(this IServiceCollection services)
        {
            services.AddScoped<ICommandFileService, CommandFileService>();
            services.AddScoped<ICommunicationClient, NullCommunicationClient>();
            services.AddScoped<ICommunicationClient, CustomCommunicationClient>();
            services.AddScoped<ICommunicationClient, XonXoffSerialCommunicationClient>();
            services.AddScoped<ICommunicationClient, XonXoffEthernetCommunicationClient>();
            services.AddScoped<ICommunicationClientFactory, CommunicationClientFactory>();
            services.AddScoped<INotificationService, SnackbarNotificationService>();
            services.AddScoped<IWindowService, WindowService>();

            return services;
        }

        private static IServiceCollection AddViewModel(this IServiceCollection services)
        {
            services.AddTransient<ComunicazioneViewModel>();
            services.AddTransient<HomeViewModel>();
            services.AddTransient<NavigationViewModel>();
            services.AddTransient<ReceiptPreviewViewModel>();
            services.AddTransient<SettingsViewModel>();

            services.AddSingleton<MainWindow>();

            return services;
        }
    }
}
