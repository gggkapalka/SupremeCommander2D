using System;
using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using SupremeCommander2D.Core;

namespace SupremeCommander2D.UI
{
    public partial class HudOverlay : UserControl, INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler PropertyChanged;

        public event Action<double, double> MinimapClicked;

        GameView _view;
        MinimapUnitsSnapshot _miniUnits;
        double _massStored;
        double _massNet;
        double _energyStored;
        double _energyNet;

        string _statusText = "OK";

        string _selectedTitle = "Selected: none";
        int _selectedCount;
        double _selectedHp01 = 1.0;

        int _unitsCurrent;
        int _unitsCap = 500;
        TimeSpan _time = TimeSpan.Zero;

        double _zoom = 1.0;

        ImageSource _minimapSource;

        bool _isMiniDrag;

        DispatcherTimer _statusTimer;

        const double HpBarMaxWidth = 280;

        public HudOverlay()
        {
            InitializeComponent();
            DataContext = this;
            Loaded += HudOverlay_Loaded;
            SizeChanged += HudOverlay_SizeChanged;
        }

        public void Attach(GameView view)
        {
            if (_view != null)
            {
                _view.OverviewChanged -= View_OverviewChanged;
                _view.EconomyChanged -= View_EconomyChanged;
                _view.SelectionChanged -= View_SelectionChanged;
                _view.CameraChanged -= View_CameraChanged;
                _view.RuntimeChanged -= View_RuntimeChanged;
                _view.MinimapUnitsChanged -= View_MinimapUnitsChanged;
                _view.StatusChanged -= View_StatusChanged;
            }

            _view = view;

            if (_view != null)
            {
                _view.OverviewChanged += View_OverviewChanged;
                _view.EconomyChanged += View_EconomyChanged;
                _view.SelectionChanged += View_SelectionChanged;
                _view.CameraChanged += View_CameraChanged;
                _view.RuntimeChanged += View_RuntimeChanged;
                _view.MinimapUnitsChanged += View_MinimapUnitsChanged;
                _view.StatusChanged += View_StatusChanged;
            }
        }

        public double MassStored
        {
            get => _massStored;
            set
            {
                if (Math.Abs(_massStored - value) < 0.0001) return;
                _massStored = value;
                OnPropertyChanged(nameof(MassStoredText));
            }
        }

        public double MassNet
        {
            get => _massNet;
            set
            {
                if (Math.Abs(_massNet - value) < 0.0001) return;
                _massNet = value;
                OnPropertyChanged(nameof(MassNetText));
                OnPropertyChanged(nameof(MassNetBrush));
            }
        }

        public double EnergyStored
        {
            get => _energyStored;
            set
            {
                if (Math.Abs(_energyStored - value) < 0.0001) return;
                _energyStored = value;
                OnPropertyChanged(nameof(EnergyStoredText));
            }
        }

        public double EnergyNet
        {
            get => _energyNet;
            set
            {
                if (Math.Abs(_energyNet - value) < 0.0001) return;
                _energyNet = value;
                OnPropertyChanged(nameof(EnergyNetText));
                OnPropertyChanged(nameof(EnergyNetBrush));
            }
        }

        public string StatusText
        {
            get => _statusText;
            set
            {
                if (_statusText == value) return;
                _statusText = value ?? "";
                OnPropertyChanged();
            }
        }

        public string SelectedTitle
        {
            get => _selectedTitle;
            set
            {
                if (_selectedTitle == value) return;
                _selectedTitle = value ?? "";
                OnPropertyChanged();
            }
        }

        public int SelectedCount
        {
            get => _selectedCount;
            set
            {
                if (_selectedCount == value) return;
                _selectedCount = value;
                OnPropertyChanged(nameof(SelectedCountText));
            }
        }

        public double SelectedHp01
        {
            get => _selectedHp01;
            set
            {
                double v = value;
                if (v < 0) v = 0;
                if (v > 1) v = 1;
                if (Math.Abs(_selectedHp01 - v) < 0.0001) return;
                _selectedHp01 = v;
                OnPropertyChanged(nameof(SelectedHpWidth));
            }
        }

        public int UnitsCurrent
        {
            get => _unitsCurrent;
            set
            {
                if (_unitsCurrent == value) return;
                _unitsCurrent = value;
                OnPropertyChanged(nameof(UnitsText));
            }
        }

        public int UnitsCap
        {
            get => _unitsCap;
            set
            {
                if (_unitsCap == value) return;
                _unitsCap = value;
                OnPropertyChanged(nameof(UnitsText));
            }
        }

        public TimeSpan GameTime
        {
            get => _time;
            set
            {
                if (_time == value) return;
                _time = value;
                OnPropertyChanged(nameof(TimeText));
            }
        }

        public ImageSource MinimapSource
        {
            get => _minimapSource;
            set
            {
                if (_minimapSource == value) return;
                _minimapSource = value;
                OnPropertyChanged();
            }
        }

        public double CameraRectNX { get; set; }
        public double CameraRectNY { get; set; }
        public double CameraRectNW { get; set; }
        public double CameraRectNH { get; set; }

        public string MassStoredText => FormatCompact(_massStored);
        public string MassNetText => FormatSigned(_massNet);
        public Brush MassNetBrush => NetBrush(_massNet);

        public string EnergyStoredText => FormatCompact(_energyStored);
        public string EnergyNetText => FormatSigned(_energyNet);
        public Brush EnergyNetBrush => NetBrush(_energyNet);

        public string SelectedCountText => _selectedCount > 0 ? "x" + _selectedCount.ToString(CultureInfo.InvariantCulture) : "";
        public double SelectedHpWidth => HpBarMaxWidth * _selectedHp01;

        public string UnitsText => _unitsCurrent.ToString(CultureInfo.InvariantCulture) + "/" + _unitsCap.ToString(CultureInfo.InvariantCulture);
        public string TimeText => string.Format(CultureInfo.InvariantCulture, "{0:00}:{1:00}", (int)_time.TotalMinutes, _time.Seconds);

        public string ZoomValueOnlyText => _zoom.ToString("0.000", CultureInfo.InvariantCulture);

        public string HotkeysHint { get; set; } = "Hotkeys: Z/X/C/V/B/N/M build, Q atk-move, Space stop, H hold, U upgrade, Ctrl+1-9 groups";

        void HudOverlay_Loaded(object sender, RoutedEventArgs e)
        {
            UpdateCameraRectVisual();
        }

        void HudOverlay_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            UpdateCameraRectVisual();
        }

        void View_OverviewChanged(ImageSource img)
        {
            Dispatcher.Invoke(() =>
            {
                MinimapSource = img;
                UpdateCameraRectVisual();
                UpdateMinimapUnitsVisual();
            });
        }

        void View_EconomyChanged(EconomySnapshot eco)
        {
            Dispatcher.Invoke(() =>
            {
                MassStored = eco.MassStored;
                MassNet = eco.MassNet;
                EnergyStored = eco.EnergyStored;
                EnergyNet = eco.EnergyNet;
            });
        }

        void View_SelectionChanged(SelectionSnapshot sel)
        {
            Dispatcher.Invoke(() =>
            {
                SelectedTitle = sel.Title ?? "Selected: none";
                SelectedCount = sel.Count;
                SelectedHp01 = sel.Hp01;
            });
        }

        void View_CameraChanged(CameraSnapshot cam)
        {
            Dispatcher.Invoke(() =>
            {
                CameraRectNX = cam.NX;
                CameraRectNY = cam.NY;
                CameraRectNW = cam.NW;
                CameraRectNH = cam.NH;
                _zoom = cam.Zoom;
                OnPropertyChanged(nameof(ZoomValueOnlyText));
                UpdateCameraRectVisual();
            });
        }

        void View_RuntimeChanged(double seconds, int unitsCurrent)
        {
            Dispatcher.Invoke(() =>
            {
                GameTime = TimeSpan.FromSeconds(seconds);
                UnitsCurrent = unitsCurrent;
            });
        }

        void View_StatusChanged(string text)
        {
            Dispatcher.Invoke(() =>
            {
                ShowTransientStatus(text);
            });
        }

        void ShowTransientStatus(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                text = "OK";

            StatusText = text;

            if (_statusTimer == null)
            {
                _statusTimer = new DispatcherTimer();
                _statusTimer.Interval = TimeSpan.FromSeconds(1.0);
                _statusTimer.Tick += StatusTimer_Tick;
            }

            _statusTimer.Stop();
            _statusTimer.Start();
        }

        void StatusTimer_Tick(object sender, EventArgs e)
        {
            _statusTimer.Stop();
            StatusText = "OK";
        }

        void MiniImage_OnMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            _isMiniDrag = true;
            MiniImage.CaptureMouse();
            HandleMinimapPoint(e.GetPosition(MiniImage));
        }

        void MiniImage_OnMouseMove(object sender, MouseEventArgs e)
        {
            if (!_isMiniDrag) return;
            HandleMinimapPoint(e.GetPosition(MiniImage));
        }

        void MiniImage_OnMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            _isMiniDrag = false;
            MiniImage.ReleaseMouseCapture();
        }

        void HandleMinimapPoint(Point pOnImageElement)
        {
            if (_view == null) return;

            if (!TryGetUniformRect(MiniImage, out double offX, out double offY, out double dispW, out double dispH))
                return;

            double nx = (pOnImageElement.X - offX) / dispW;
            double ny = (pOnImageElement.Y - offY) / dispH;

            if (nx < 0) nx = 0;
            if (nx > 1) nx = 1;
            if (ny < 0) ny = 0;
            if (ny > 1) ny = 1;

            MinimapClicked?.Invoke(nx, ny);
            _view.CenterOnNormalized(nx, ny);
        }

        void UpdateCameraRectVisual()
        {
            if (!TryGetUniformRect(MiniImage, out double offX, out double offY, out double dispW, out double dispH))
                return;

            Point baseP = MiniImage.TranslatePoint(new Point(0, 0), MiniCanvas);

            double x = baseP.X + offX + CameraRectNX * dispW;
            double y = baseP.Y + offY + CameraRectNY * dispH;
            double w = CameraRectNW * dispW;
            double h = CameraRectNH * dispH;

            if (w < 2) w = 2;
            if (h < 2) h = 2;

            Canvas.SetLeft(CamRect, x);
            Canvas.SetTop(CamRect, y);
            CamRect.Width = w;
            CamRect.Height = h;
        }

        static bool TryGetUniformRect(Image img, out double offX, out double offY, out double dispW, out double dispH)
        {
            offX = offY = dispW = dispH = 0;

            if (img.Source == null) return false;
            double cw = img.ActualWidth;
            double ch = img.ActualHeight;
            if (cw <= 0 || ch <= 0) return false;

            double iw = img.Source.Width;
            double ih = img.Source.Height;
            if (iw <= 0 || ih <= 0) return false;

            double scale = Math.Min(cw / iw, ch / ih);
            dispW = iw * scale;
            dispH = ih * scale;
            offX = (cw - dispW) * 0.5;
            offY = (ch - dispH) * 0.5;
            return true;
        }


        void View_MinimapUnitsChanged(MinimapUnitsSnapshot snap)
        {
            Dispatcher.Invoke(() =>
            {
                _miniUnits = snap;
                UpdateMinimapUnitsVisual();
            });
        }

        void UpdateMinimapUnitsVisual()
        {
            if (MiniCanvas == null) return;
            for (int i = MiniCanvas.Children.Count - 1; i >= 0; i--)
            {
                if (!ReferenceEquals(MiniCanvas.Children[i], CamRect))
                    MiniCanvas.Children.RemoveAt(i);
            }

            if (_miniUnits.Units == null || _miniUnits.Units.Count == 0) return;
            if (!TryGetUniformRect(MiniImage, out double offX, out double offY, out double dispW, out double dispH)) return;

            Point baseP = MiniImage.TranslatePoint(new Point(0, 0), MiniCanvas);

            for (int i = 0; i < _miniUnits.Units.Count; i++)
            {
                var d = _miniUnits.Units[i];

                double x = baseP.X + offX + d.NX * dispW;
                double y = baseP.Y + offY + d.NY * dispH;

                double r = d.IsStructure ? 2.5 : 2.0;

                var e = new Ellipse
                {
                    Width = r * 2,
                    Height = r * 2,
                    Fill = d.Team == 1 ? Brushes.LawnGreen : (d.Team == 2 ? Brushes.OrangeRed : Brushes.MediumPurple),
                    StrokeThickness = 0
                };

                Canvas.SetLeft(e, x - r);
                Canvas.SetTop(e, y - r);
                MiniCanvas.Children.Add(e);
            }

            UpdateCameraRectVisual();
        }
        static string FormatCompact(double v)
        {
            if (v >= 1000000) return (v / 1000000d).ToString("0.#", CultureInfo.InvariantCulture) + "M";
            if (v >= 1000) return (v / 1000d).ToString("0.#", CultureInfo.InvariantCulture) + "K";
            return Math.Round(v).ToString(CultureInfo.InvariantCulture);
        }

        static string FormatSigned(double v)
        {
            string s = v >= 0 ? "+" : "";
            s += v.ToString("0.#", CultureInfo.InvariantCulture);
            return s;
        }

        static Brush NetBrush(double v)
        {
            if (v > 0.0001) return Brushes.LimeGreen;
            if (v < -0.0001) return Brushes.IndianRed;
            return Brushes.LightGray;
        }

        void BuildScoutBtn_OnClick(object sender, RoutedEventArgs e)
        {
            _view?.QueueFromSelectedFactories(UnitType.ScoutT1);
        }

        void BuildTankBtn_OnClick(object sender, RoutedEventArgs e)
        {
            _view?.QueueFromSelectedFactories(UnitType.TankT1);
        }

        void BuildAABtn_OnClick(object sender, RoutedEventArgs e)
        {
            _view?.QueueFromSelectedFactories(UnitType.MobileAAT1);
        }

        void BuildArtyBtn_OnClick(object sender, RoutedEventArgs e)
        {
            _view?.QueueFromSelectedFactories(UnitType.ArtilleryT1);
        }

        void BuildEngieBtn_OnClick(object sender, RoutedEventArgs e)
        {
            _view?.QueueFromSelectedFactories(UnitType.EngineerT1);
        }

        void OnPropertyChanged([CallerMemberName] string name = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
    }
}