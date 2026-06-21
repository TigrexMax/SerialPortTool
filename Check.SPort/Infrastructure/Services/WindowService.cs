using Check.SPort.Infrastructure.Interfaces;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media.Animation;

namespace Check.SPort.Infrastructure.Services
{
    public class WindowService : IWindowService
    {
        public async Task CloseAsync(object window)
        {
            if (window is not MainWindow mainWindow)
            {
                return;
            }

            mainWindow.ResizeMode = ResizeMode.NoResize;
            mainWindow.MinWidth = 90;

            if (mainWindow.Resources["WindowExitStoryboard"] is Storyboard storyboard)
            {
                storyboard.Begin();
                await Task.Delay(1000);
            }

            mainWindow.Close();
        }

        public void ToggleMaximize(object window)
        {
            if (window is Window wpfWindow)
            {
                wpfWindow.WindowState = wpfWindow.WindowState == WindowState.Normal
                    ? WindowState.Maximized
                    : WindowState.Normal;
            }
        }

        public void Minimize(object window)
        {
            if (window is Window wpfWindow)
            {
                wpfWindow.WindowState = WindowState.Minimized;
            }
        }
    }
}
