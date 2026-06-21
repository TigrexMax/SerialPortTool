using Check.SPort.Infrastructure.Interfaces;
using Check.SPort.Infrastructure.Services;
using Check.SPort.ViewModel;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System;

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
                    services.AddViewModels();
                })
                .Build();
        }

        private static IServiceCollection AddServices(this IServiceCollection services)
        {
            services.AddSingleton(App.CommunicationSettings);
            services.AddSingleton<ICommandFileService, CommandFileService>();
            services.AddSingleton<ICommunicationClientFactory, CommunicationClientFactory>();
            services.AddSingleton<INotificationService, SnackbarNotificationService>();
            services.AddSingleton<IReceiptPreviewService, ReceiptPreviewService>();
            services.AddSingleton<IWindowService, WindowService>();

            services.AddTransient<Func<HomeViewModel>>(provider => () => provider.GetRequiredService<HomeViewModel>());
            services.AddTransient<Func<ComunicazioneViewModel>>(provider => () => provider.GetRequiredService<ComunicazioneViewModel>());
            services.AddTransient<Func<SettingsViewModel>>(provider => () => provider.GetRequiredService<SettingsViewModel>());

            return services;
        }

        private static IServiceCollection AddViewModels(this IServiceCollection services)
        {
            services.AddTransient<ComunicazioneViewModel>();
            services.AddTransient<HomeViewModel>();
            services.AddSingleton<NavigationViewModel>();
            services.AddTransient<ReceiptPreviewViewModel>();
            services.AddTransient<SettingsViewModel>();

            services.AddSingleton<MainWindow>();

            return services;
        }
    }
}
