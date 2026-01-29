using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using SupremeCommander2D.UI;

namespace SupremeCommander2D
{
    public partial class MainWindow : Window
    {
        readonly GameOptions _opt;

        public MainWindow() : this(new GameOptions())
        {
        }

        public MainWindow(GameOptions opt)
        {
            _opt = opt ?? new GameOptions();

            InitializeComponent();

            Hud.Attach(Game);
            Game.OverviewChanged += Game_OnOverviewChanged;
            Game.ExitToMenuRequested += () => Dispatcher.Invoke(Close);

            Loaded += MainWindow_Loaded;
        }

        void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            Loaded -= MainWindow_Loaded;

            Dispatcher.BeginInvoke(new Action(() =>
            {
                try
                {
                    LoadingOverlay.Visibility = Visibility.Visible;
                    Game.StartNewMatch(_opt.EnemyCount, _opt.MapIndex, _opt.Difficulty, _opt.GameSpeed);
                    LoadingOverlay.Visibility = Visibility.Collapsed;
                    Game.Focus();
                }
                catch (Exception ex)
                {
                    LoadingOverlay.Visibility = Visibility.Collapsed;
                    MessageBox.Show(ex.ToString(), "StartNewMatch error", MessageBoxButton.OK, MessageBoxImage.Error);
                    Close();
                }
            }), DispatcherPriority.Background);
        }

        void Game_OnOverviewChanged(ImageSource src)
        {
            Hud.MinimapSource = src;
        }

        void Window_OnMouseDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            Game.Focus();
        }
    }
}
