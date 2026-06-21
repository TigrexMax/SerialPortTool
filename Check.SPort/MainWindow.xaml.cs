using Check.SPort.ViewModel;
using System;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Animation;
using WF_Control = System.Windows.Forms.Control;
using WF_Screen = System.Windows.Forms.Screen;

namespace Check.SPort
{
    public partial class MainWindow : Window
    {
        public MainWindow(NavigationViewModel viewModel)
        {
            InitializeComponent();
            DataContext = viewModel;
            ResizeMode = ResizeMode.NoResize;
            Loaded += (s, e) =>
            {
                var storyboard = (Storyboard)Resources["WindowEnterStoryboard"];
                storyboard.Begin(this);
            };
        }

        private void ListViewItem_MouseEnter(object sender, MouseEventArgs e)
        {
            var tooltipVisibility = Tg_Btn.IsChecked == true ? Visibility.Collapsed : Visibility.Visible;
            tt_home.Visibility = tooltipVisibility;
            tt_protocol.Visibility = tooltipVisibility;
            tt_settings.Visibility = tooltipVisibility;
        }

        private void BorderMove_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ClickCount == 2)
            {
                ResponsiveWindow.WindowState = ResponsiveWindow.WindowState == WindowState.Normal
                    ? WindowState.Maximized
                    : WindowState.Normal;
                return;
            }

            if (e.LeftButton != MouseButtonState.Pressed)
            {
                return;
            }

            var mousePosition = WF_Control.MousePosition;

            if (ResponsiveWindow.WindowState == WindowState.Maximized)
            {
                var currentScreen = WF_Screen.FromPoint(mousePosition);
                double percentX = (double)(mousePosition.X - currentScreen.Bounds.X) / currentScreen.WorkingArea.Width;

                ResponsiveWindow.WindowState = WindowState.Normal;
                ResponsiveWindow.Left = mousePosition.X - (ResponsiveWindow.ActualWidth * percentX);
                ResponsiveWindow.Top = mousePosition.Y - 10;
            }

            ResponsiveWindow.DragMove();
        }

        private void Storyboard_Completed(object sender, EventArgs e)
        {
            ResizeMode = ResizeMode.CanResizeWithGrip;
            MinWidth = 900;
        }
    }
}
