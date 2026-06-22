using Check.SPort.Domain.Helper;
using Check.SPort.Infrastructure.Interfaces;
using Check.SPort.Utilities;
using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;

namespace Check.SPort.ViewModel
{
    public class NavigationViewModel : BaseViewModel
    {
        #region Fields
        private readonly IWindowService _windowService;
        private readonly Func<HomeViewModel> _homeViewModelFactory;
        private readonly Func<ComunicazioneViewModel> _comunicazioneViewModelFactory;
        private readonly Func<SettingsViewModel> _settingsViewModelFactory;
        private object _currentView;
        private Visibility _nascondiButton;
        #endregion Fields

        public NavigationViewModel(
            IWindowService windowService,
            Func<HomeViewModel> homeViewModelFactory,
            Func<ComunicazioneViewModel> comunicazioneViewModelFactory,
            Func<SettingsViewModel> settingsViewModelFactory)
        {
            _windowService = windowService;
            _homeViewModelFactory = homeViewModelFactory;
            _comunicazioneViewModelFactory = comunicazioneViewModelFactory;
            _settingsViewModelFactory = settingsViewModelFactory;

            HomeCommand = new RelayCommand(Home);
            SettingsCommand = new RelayCommand(Settings);
            ComunicazioneCommand = new RelayCommand(Comunicazione);
            CloseAppCommand = new AsyncRelayCommand(CloseAppAsync);
            MaxAppCommand = new RelayCommand(MaxApp);
            MiniAppCommand = new RelayCommand(MiniApp);

            CurrentViewModel = _homeViewModelFactory();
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

        private void Home(object obj) => CurrentViewModel = _homeViewModelFactory();
        private void Comunicazione(object obj) => CurrentViewModel = _comunicazioneViewModelFactory();
        private void Settings(object obj) => CurrentViewModel = _settingsViewModelFactory();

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
