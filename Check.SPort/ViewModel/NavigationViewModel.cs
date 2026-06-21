using Check.SPort.Infrastructure.Interfaces;
using Check.SPort.Utilities;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using AppUI = Check.SPort.App;

namespace Check.SPort.ViewModel
{
    class NavigationViewModel : BaseViewModel
    {
        #region Fields
        private readonly IWindowService _windowService;
        private object _currentView;
        private Visibility _nascondiButton;
        #endregion Fields

        public NavigationViewModel(IWindowService windowService)
        {
            _windowService = windowService;

            HomeCommand = new RelayCommand(Home);
            SettingsCommand = new RelayCommand(Settings);
            ComunicazioneCommand = new RelayCommand(Comunicazione);
            CloseAppCommand = new AsyncRelayCommand(CloseAppAsync);
            MaxAppCommand = new RelayCommand(MaxApp);
            MiniAppCommand = new RelayCommand(MiniApp);

            CurrentViewModel = new HomeViewModel();
            NascondiButton = Visibility.Visible;

        }

        #region Commands
        public ICommand HomeCommand { get; }
        public ICommand SettingsCommand { get; }
        public ICommand ComunicazioneCommand { get; }
        public ICommand CloseAppCommand { get; }
        public ICommand MaxAppCommand { get; }
        public ICommand MiniAppCommand { get; }
        #endregion Commands

        #region Binding
        public object CurrentViewModel
        {
            get => _currentView;
            set
            {
                DisposeCurrentViewModel();
                _currentView = value;
                OnPropertyChanged(nameof(CurrentViewModel));
            }
        }

        public Visibility NascondiButton
        {
            get => _nascondiButton;
            set
            {
                _nascondiButton = value;
                OnPropertyChanged(nameof(NascondiButton));
            }
        }
        #endregion Binding

        #region Methods
        public async Task CloseAppAsync(object obj)
        {
            DisposeCurrentViewModel();
            NascondiButton = Visibility.Hidden;
            await _windowService.CloseAsync(obj);
        }

        public void MaxApp(object obj) => _windowService.ToggleMaximize(obj);
        public void MiniApp(object obj) => _windowService.Minimize(obj);

        private void Home(object obj) => CurrentViewModel = new HomeViewModel();
        private void Comunicazione(object obj)
        {
            var vm = AppUI.ServiceProvider.GetRequiredService<ComunicazioneViewModel>();
            if (vm != null)
            {
                CurrentViewModel = vm;
            }
        }
        private void Settings(object obj)
        {
            var vm = AppUI.ServiceProvider.GetRequiredService<SettingsViewModel>();
            if (vm != null)
            {
                CurrentViewModel = vm;
            }
        }

        private void DisposeCurrentViewModel()
        {
            if (_currentView is IDisposable disposable)
            {
                disposable.Dispose();
            }
        }
        #endregion Methods
    }
}
