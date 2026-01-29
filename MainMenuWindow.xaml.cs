using System;
using System.Windows;

namespace SupremeCommander2D
{
    public partial class MainMenuWindow : Window
    {
        public MainMenuWindow()
        {
            InitializeComponent();
        }

        void Start_Click(object sender, RoutedEventArgs e)
        {
            var opt = new GameOptions();
            opt.EnemyCount = EnemiesBox.SelectedIndex == 0 ? 1 : 2;
            opt.MapIndex = MapBox.SelectedIndex == 1 ? 1 : 0;
            opt.Difficulty = DiffBox.SelectedIndex + 1;
            opt.GameSpeed = SpeedBox.SelectedIndex == 1 ? 1.5 : 1.0;

            var w = new MainWindow(opt);
            w.Closed += (_, __) =>
            {
                if (!IsVisible) Show();
                Activate();
            };
            Hide();
            w.Show();
        }

        void Exit_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
