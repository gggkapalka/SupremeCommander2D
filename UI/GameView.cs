using SupremeCommander2D.Core;
using SupremeCommander2D.Render;
using SupremeCommander2D.Gameplay;
using SupremeCommander2D.UI.Fx;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace SupremeCommander2D.UI
{
    public sealed class GameView : FrameworkElement
    {
        public event Action<ImageSource> OverviewChanged;
        public event Action<EconomySnapshot> EconomyChanged;
        public event Action<SelectionSnapshot> SelectionChanged;
        public event Action<CameraSnapshot> CameraChanged;
        public event Action<double, int> RuntimeChanged;
        public event Action<MinimapUnitsSnapshot> MinimapUnitsChanged;
        public event Action<string> StatusChanged;
        public event Action ExitToMenuRequested;
        readonly SpriteStore _store = new SpriteStore();

        readonly FxManager _fx;
        bool _showHelp;

        MapConfig _map1;
        MapConfig _map2;

        MapConfig _cfg;
        WorldMap _map;

        TileSet _tiles;
        BitmapSource _overview;

        bool _useOverview = true;
        const double OverviewThresholdLow = 0.40;
        const double OverviewThresholdHigh = 0.44;

        sealed class Decal
        {
            public double X;
            public double Y;
            public BitmapSource Img;
            public double Scale;
            public double Opacity;
        }

        readonly List<Decal> _decals = new List<Decal>();
        bool _showDecals = true;

        double _zoom = 0.25;
        double _camX;
        double _camY;

        bool _panning;
        Point _panStart;
        double _panCamX;
        double _panCamY;

        bool _w;
        bool _a;
        bool _s;
        bool _d;

        bool _q;

        bool _paused;
        double _timeScale = 1.0;

        readonly DispatcherTimer _economyTimer;
        readonly DispatcherTimer _runtimeTimer;
        readonly Stopwatch _clock = new Stopwatch();
        readonly EconomySystem _eco = new EconomySystem();
        ResourceSpots _resourceSpots;

        int[] _visStamp;
        bool[] _explored;
        int _visFrame = 1;
        double _visAcc;
        const double VisUpdateInterval = 0.15;

        readonly Brush _fogUnseen = new SolidColorBrush(Color.FromArgb(255, 0, 0, 0));
        readonly Brush _fogSeen = new SolidColorBrush(Color.FromArgb(160, 0, 0, 0));


        double _massStored = 1200;
        double _massNet = 0;
        double _energyStored = 6000;
        double _energyNet = 0;

        string _selTitle = "Selected: none";
        int _selCount;
        double _selHp = 1.0;

        Window _window;

        readonly List<Unit> _units = new List<Unit>();
        int _nextUnitId = 1;

        SelectionGroups _groups = new SelectionGroups();
        int _lastGroupDigit = -1;
        double _lastGroupTapSec = -100;
        const double GroupDoubleTapWindow = 0.33;
        bool _selecting;
        Point _selectStart;
        Point _selectNow;
        Rect _selectRect;

        readonly Stopwatch _simClock = new Stopwatch();
        double _lastSimSec;

        readonly Pen _selPen = new Pen(new SolidColorBrush(Color.FromArgb(230, 230, 246, 255)), 2);
        readonly Brush _selFill = new SolidColorBrush(Color.FromArgb(32, 255, 255, 255));
        readonly Pen _boxPen = new Pen(new SolidColorBrush(Color.FromArgb(200, 102, 167, 255)), 1);
        readonly Brush _boxFill = new SolidColorBrush(Color.FromArgb(26, 102, 167, 255));

        bool _buildMode;
        UnitType _buildType;
        Point _mouse;
        double _ghostX;
        double _ghostY;
        bool _ghostOk;

        readonly Pen _ghostOkPen = new Pen(new SolidColorBrush(Color.FromArgb(220, 102, 167, 255)), 2);
        readonly Pen _ghostBadPen = new Pen(new SolidColorBrush(Color.FromArgb(220, 220, 80, 80)), 2);
        readonly Brush _ghostFill = new SolidColorBrush(Color.FromArgb(28, 255, 255, 255));
        readonly Brush _spotFill = new SolidColorBrush(Color.FromArgb(60, 80, 255, 120));
        readonly Pen _spotPen = new Pen(new SolidColorBrush(Color.FromArgb(180, 80, 255, 120)), 1);


        readonly Pen _rallyPen = new Pen(new SolidColorBrush(Color.FromArgb(220, 255, 210, 110)), 2);

        readonly BitmapSource _wreckImg;

        const int PlayerTeam = 1;
        const int EnemyTeam = 2;

        const int EnemyTeam2 = 3;

        double _gameSpeed = 1.0;
        enum MatchState
        {
            Running = 0,
            Victory = 1,
            Defeat = 2
        }

        MatchState _matchState = MatchState.Running;

        int _playerAcuId;
        int _enemyAcuId;
        int _enemyFactoryId;
        int _enemy2AcuId;
        int _enemy2FactoryId;

        EnemyAI _enemyAi1;
        EnemyAI _enemyAi2;

        readonly List<Wreckage> _wrecks = new List<Wreckage>();
        int _nextWreckId = 1;
        readonly Dictionary<int, int> _reclaimOrders = new Dictionary<int, int>();

        double _enemySpawnAcc;
        int _enemySpawnCounter;

        Random _aiRnd;
        double _enemyBuildAcc;
        double _enemyCommandAcc;
        double _enemyBaseX;
        double _enemyBaseY;

        public GameView()
        {
            Focusable = true;
            SnapsToDevicePixels = true;
            UseLayoutRounding = true;

            Loaded += OnLoaded;
            Unloaded += OnUnloaded;

            CompositionTarget.Rendering += OnRenderTick;

            _economyTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
            _economyTimer.Tick += (_, __) => TickEconomy();
            _economyTimer.Start();

            _runtimeTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
            _runtimeTimer.Tick += (_, __) => { RuntimeChanged?.Invoke(_clock.Elapsed.TotalSeconds, _units.Count); EmitMinimapUnits(); };
            _runtimeTimer.Start();

            _selPen.Freeze();
            ((SolidColorBrush)_selFill).Freeze();
            _boxPen.Freeze();
            ((SolidColorBrush)_boxFill).Freeze();

            _ghostOkPen.Freeze();
            _ghostBadPen.Freeze();
            ((SolidColorBrush)_ghostFill).Freeze();
            ((SolidColorBrush)_spotFill).Freeze();
            _spotPen.Freeze();
            ((SolidColorBrush)_fogUnseen).Freeze();
            ((SolidColorBrush)_fogSeen).Freeze();

            _wreckImg = _store.LoadFromContent("Assets/Decals/metal.png");

            _rallyPen.Freeze();

            _fx = new FxManager(rel => _store.LoadFromContent(rel));
        }

        void OnLoaded(object sender, RoutedEventArgs e)
        {
            Focus();

            _window = Window.GetWindow(this);
            if (_window != null)
            {
                _window.PreviewKeyDown += Window_PreviewKeyDown;
                _window.PreviewKeyUp += Window_PreviewKeyUp;
            }

            InitMaps();
            LoadMap(_map1);

            if (!_clock.IsRunning) _clock.Start();
            if (!_simClock.IsRunning) _simClock.Start();
            _lastSimSec = _simClock.Elapsed.TotalSeconds;
        }

        void OnUnloaded(object sender, RoutedEventArgs e)
        {
            if (_window != null)
            {
                _window.PreviewKeyDown -= Window_PreviewKeyDown;
                _window.PreviewKeyUp -= Window_PreviewKeyUp;
                _window = null;
            }
        }

        void Window_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.W) { _w = true; e.Handled = true; return; }
            if (e.Key == Key.A) { _a = true; e.Handled = true; return; }
            if (e.Key == Key.S) { _s = true; e.Handled = true; return; }
            if (e.Key == Key.D) { _d = true; e.Handled = true; return; }

            if (e.Key == Key.Q) { _q = true; e.Handled = true; return; }

            if (e.Key == Key.P)
            {
                _paused = !_paused;
                PushStatus(_paused ? "PAUSED" : "RUNNING");
                InvalidateVisual();
                e.Handled = true;
                return;
            }

            if (e.Key == Key.O)
            {
                _timeScale = _timeScale < 1.5 ? 2.0 : 1.0;
                PushStatus(_timeScale > 1.5 ? "SPEED: FAST" : "SPEED: NORMAL");
                e.Handled = true;
                return;
            }

            if (e.Key == Key.Enter)
            {
                if (_matchState != MatchState.Running)
                {
                    RestartMatch();
                    e.Handled = true;
                    return;
                }
            }

            if (e.Key == Key.F) { FitToScreen(); e.Handled = true; return; }

            int digit = GetDigitKey(e.Key);
            if (digit >= 1 && digit <= 9)
            {
                bool ctrl = (Keyboard.Modifiers & ModifierKeys.Control) != 0;
                bool shift = (Keyboard.Modifiers & ModifierKeys.Shift) != 0;

                if (ctrl)
                {
                    var ids = _units.Where(u => u.Selected && u.Team == PlayerTeam && u.Hp > 0).Select(u => u.Id).ToList();
                    _groups.Assign(digit, ids);
                    PushStatus($"Group {digit} set ({ids.Count.ToString(CultureInfo.InvariantCulture)})");
                }
                else
                {
                    double now = _clock.Elapsed.TotalSeconds;

                    if (!shift && digit == _lastGroupDigit && (now - _lastGroupTapSec) <= GroupDoubleTapWindow)
                    {
                        if (TryGetGroupCenter(digit, out double cx, out double cy))
                        {
                            double oldZ = _zoom;
                            _zoom = Clamp(_zoom * 1.25, 0.004, 2.5);
                            CenterOnWorld(cx, cy);
                            if (Math.Abs(_zoom - oldZ) > 0.0000001)
                            {
                                InvalidateVisual();
                                RaiseCameraChanged();
                            }
                            PushStatus($"Group {digit} centered");
                        }
                        else
                        {
                            PushStatus($"Group {digit} empty");
                        }

                        _lastGroupDigit = -1;
                        _lastGroupTapSec = -100;

                        e.Handled = true;
                        return;
                    }

                    var ids = _groups.Get(digit);
                    if (ids.Count > 0)
                    {
                        ApplySelectionFromIds(ids, shift);
                        UpdateSelectionSnapshot();
                        InvalidateVisual();
                        PushStatus(shift ? $"Group {digit} added" : $"Group {digit} selected");
                    }
                    else
                    {
                        PushStatus($"Group {digit} empty");
                    }

                    _lastGroupDigit = digit;
                    _lastGroupTapSec = now;
                }

                e.Handled = true;
                return;
            }

            if (e.Key == Key.F10) { _showHelp = !_showHelp; InvalidateVisual(); e.Handled = true; return; }

            if (e.Key == Key.Escape)
            {
                if (_matchState != MatchState.Running)
                {
                    ExitToMenuRequested?.Invoke();
                    e.Handled = true;
                    return;
                }

                _buildMode = false;
                _ghostOk = false;
                InvalidateVisual();
                e.Handled = true;
                return;
            }

            if (_matchState != MatchState.Running) return;

            if (e.Key == Key.Z) { EnterBuild(UnitType.MexT1); e.Handled = true; return; }
            if (e.Key == Key.X) { EnterBuild(UnitType.PGenT1); e.Handled = true; return; }
            if (e.Key == Key.C) { EnterBuild(UnitType.LandFactoryT1); e.Handled = true; return; }
            if (e.Key == Key.V) { EnterBuild(UnitType.AirFactoryT1); e.Handled = true; return; }
            if (e.Key == Key.B) { EnterBuild(UnitType.RadarT1); e.Handled = true; return; }
            if (e.Key == Key.N) { EnterBuild(UnitType.PointDefenseT1); e.Handled = true; return; }
            if (e.Key == Key.M) { EnterBuild(UnitType.AATurretT1); e.Handled = true; return; }

            if (e.Key == Key.U) { StartUpgradeSelectedFactories(); e.Handled = true; return; }

            if (e.Key == Key.H)
            {
                ToggleHoldSelected();
                e.Handled = true;
                return;
            }

            if (e.Key == Key.U)
            {
                QueueUpgradeSelectedFactories();
                e.Handled = true;
                return;
            }

            if (e.Key == Key.Back)
            {
                bool cancelCurrent = (Keyboard.Modifiers & ModifierKeys.Shift) != 0;
                ClearSelectedFactoriesQueue(cancelCurrent);
                e.Handled = true;
                return;
            }
        }

        void Window_PreviewKeyUp(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.W) { _w = false; e.Handled = true; return; }
            if (e.Key == Key.A) { _a = false; e.Handled = true; return; }
            if (e.Key == Key.S) { _s = false; e.Handled = true; return; }
            if (e.Key == Key.D) { _d = false; e.Handled = true; return; }

            if (e.Key == Key.Q) { _q = false; e.Handled = true; return; }
        }

        public void StartNewMatch(int enemyCount, int mapIndex, int difficulty, double gameSpeed)
        {
            _gameSpeed = gameSpeed <= 0 ? 1.0 : gameSpeed;

            if (_map1 == null) InitMaps();
            var cfg = mapIndex == 1 ? _map2 : _map1;
            LoadMap(cfg);
        }

        void RestartMatch()
        {
            if (_cfg == null) return;
            LoadMap(_cfg);
        }

        void ClearSelectedFactoriesQueue(bool cancelCurrent)
        {
            var facs = _units.Where(u => u.Selected && u.Team == PlayerTeam && u.Stats.IsFactory && !u.UnderConstruction && (u.Type == UnitType.LandFactoryT1 || u.Type == UnitType.AirFactoryT1)).ToList();
            if (facs.Count == 0) return;

            for (int i = 0; i < facs.Count; i++)
            {
                facs[i].Queue.Clear();
                if (cancelCurrent)
                {
                    facs[i].IsProducing = false;
                    facs[i].ProduceProgress01 = 0.0;
                }
            }

            UpdateSelectionSnapshot();
            InvalidateVisual();
        }

        void StartUpgradeSelectedFactories()
        {
            if (_matchState != MatchState.Running) return;

            var facs = _units.Where(u => u.Selected && u.Team == PlayerTeam && u.Stats.IsFactory && !u.UnderConstruction && !u.IsUpgrading && u.TechLevel < 2).ToList();
            if (facs.Count == 0) return;

            for (int i = 0; i < facs.Count; i++)
            {
                var f = facs[i];
                f.Queue.Clear();
                f.IsProducing = false;
                f.ProduceProgress01 = 0.0;
                f.IsUpgrading = true;
                f.UpgradeToLevel = 2;
                f.UpgradeTime = 38.0;
                f.UpgradeCostMass = 520.0;
                f.UpgradeCostEnergy = 6800.0;
                f.UpgradeProgress01 = 0.0;
            }

            UpdateSelectionSnapshot();
            InvalidateVisual();
        }

        public void QueueFromSelectedFactories(UnitType unitType) => TryQueueFromSelectedFactories(unitType);

        public void UpgradeSelectedFactories() => QueueUpgradeSelectedFactories();

        void TryQueueFromSelectedFactories(UnitType unitType)
        {
            if (_buildMode) return;

            var factories = _units.Where(u => u.Selected && u.Team == PlayerTeam && u.Stats.IsFactory && !u.UnderConstruction && (u.Type == UnitType.LandFactoryT1)).ToList();
            if (factories.Count == 0) return;

            int addCount = (Keyboard.Modifiers & ModifierKeys.Shift) != 0 ? 5 : 1;

            var s = UnitCatalog.Get(unitType);

            for (int n = 0; n < addCount; n++)
            {
                for (int i = 0; i < factories.Count; i++)
                    if (factories[i].TechLevel >= s.TechRequired) factories[i].Queue.Add(unitType);
            }

            EconomyChanged?.Invoke(new EconomySnapshot
            {
                MassStored = _massStored,
                MassNet = _massNet,
                EnergyStored = _energyStored,
                EnergyNet = _energyNet
            });

            UpdateSelectionSnapshot();
            InvalidateVisual();
        }

        void QueueUpgradeSelectedFactories()
        {
            if (_buildMode) return;

            var facs = _units.Where(u => u.Selected && u.Team == PlayerTeam && u.Hp > 0 && !u.UnderConstruction && u.Stats.IsFactory).ToList();
            if (facs.Count == 0) return;

            bool shift = (Keyboard.Modifiers & ModifierKeys.Shift) != 0;
            bool any = false;

            for (int i = 0; i < facs.Count; i++)
            {
                var f = facs[i];

                if (!shift)
                {
                    if (f.IsProducing) continue;
                    if (f.Queue.Count > 0) continue;
                    f.IsProducing = true;
                    f.ProduceProgress01 = 0.0;
                    any = true;
                }
                else
                {
                    if (f.Queue.Count >= 10) continue;
                    any = true;
                }
            }

            if (any)
            {
                PushStatus("Upgrade queued");
                UpdateSelectionSnapshot();
                InvalidateVisual();
            }
        }

        void ToggleHoldSelected()
        {
            var sel = _units.Where(u => u.Selected && u.Team == PlayerTeam && u.Hp > 0 && !u.UnderConstruction && !u.Stats.IsStructure).ToList();
            if (sel.Count == 0) return;

            bool anyOff = sel.Any(u => !u.HoldPosition);

            for (int i = 0; i < sel.Count; i++)
            {
                var u = sel[i];
                u.HoldPosition = anyOff;
                if (anyOff)
                {
                    u.HoldHasAnchor = true;
                    u.HoldAnchorX = u.X;
                    u.HoldAnchorY = u.Y;
                    u.HasAttackMoveGoal = false;
                    u.ClearOrderTarget();
                }
                else
                {
                    u.HoldHasAnchor = false;
                }
            }

            PushStatus(anyOff ? "Hold ON" : "Hold OFF");
            InvalidateVisual();
        }

        void EnterBuild(UnitType type)
        {
            _buildMode = true;
            _buildType = type;
            UpdateGhostFromMouse();
            InvalidateVisual();
        }

        void InitMaps()
        {
            _map1 = new MapConfig
            {
                Name = "Map1 (no water)",
                TilesX = 1024,
                TilesY = 1024,
                TileSize = 128,
                HasWater = false,
                Seed = 1337,
                BlueprintPath = null
            };

            _map2 = new MapConfig
            {
                Name = "Map2 (blueprint)",
                TilesX = 1024,
                TilesY = 1024,
                TileSize = 128,
                HasWater = true,
                Seed = 4242,
                BlueprintPath = "Assets/Maps/map2_blueprint.png"
            };
        }

        void OnRenderTick(object sender, EventArgs e)
        {
            TickMove();

            if (_matchState != MatchState.Running)
                return;

            double now = _simClock.Elapsed.TotalSeconds;
            double dt = (now - _lastSimSec) * _timeScale;
            if (dt > 0.2) dt = 0.2;
            dt *= _gameSpeed;
            _lastSimSec = now;

            bool vis = UpdateVisibility(dt);

            bool ai = TickAIs(dt);
            bool moved = TickUnits(dt);
            TickReclaim(dt);

            _eco.Begin(dt, _units);
            GatherEconomyRequests(dt);
            _eco.Resolve();

            bool built = TickBuild(dt);
            bool produced = TickFactories(dt);

            _eco.Commit();
            bool combat = TickCombat(dt);
            bool deaths = CleanupDeadUnits();

            _fx.Tick(dt);

            if (vis || ai || moved || built || produced || combat || deaths)
                InvalidateVisual();
        }

        bool TickAIs(double dt)
        {
            bool any = false;
            if (_enemyAi1 != null)
            {
                _enemyAi1.Tick(dt);
                any = true;
            }
            if (_enemyAi2 != null)
            {
                _enemyAi2.Tick(dt);
                any = true;
            }
            return any;
        }

        bool TickEnemyAI(double dt)
        {
            if (_units.Count == 0) return false;
            if (_matchState != MatchState.Running) return false;

            var enemyAcu = FindUnitById(_enemyAcuId);
            if (enemyAcu == null || enemyAcu.Hp <= 0) return false;

            var fac = FindUnitById(_enemyFactoryId);
            if (fac != null && fac.Hp > 0)
            {
                _enemyBaseX = fac.X;
                _enemyBaseY = fac.Y;
            }
            else
            {
                _enemyBaseX = enemyAcu.X;
                _enemyBaseY = enemyAcu.Y;
            }

            var playerTarget = FindUnitById(_playerAcuId);
            if (playerTarget == null || playerTarget.Hp <= 0)
                playerTarget = FindAnyAlivePlayerUnit();

            double tx = playerTarget != null ? playerTarget.X : enemyAcu.X - 800;
            double ty = playerTarget != null ? playerTarget.Y : enemyAcu.Y;

            bool any = false;

            _enemySpawnAcc += dt;
            _enemyCommandAcc += dt;
            _enemyBuildAcc += dt;

            if (fac != null && fac.Hp > 0 && !fac.UnderConstruction)
            {
                double spawnEvery = 2.6;

                while (_enemySpawnAcc >= spawnEvery)
                {
                    _enemySpawnAcc -= spawnEvery;
                    _enemySpawnCounter++;

                    UnitType t;
                    if (_enemySpawnCounter % 9 == 0) t = UnitType.MobileAAT1;
                    else if (_enemySpawnCounter % 5 == 0) t = UnitType.ArtilleryT1;
                    else if (_enemySpawnCounter % 3 == 0) t = UnitType.ScoutT1;
                    else t = UnitType.TankT1;

                    double sx = fac.X - 160;
                    double sy = fac.Y + ((_enemySpawnCounter % 9) - 4) * 28;

                    var u = AddUnit(t, sx, sy, EnemyTeam);
                    u.SetMoveTarget(fac.RallyX, fac.RallyY);
                    any = true;
                }
            }

            if (_enemyCommandAcc >= 0.60)
            {
                _enemyCommandAcc = 0;

                int threat = CountPlayerMobilesNear(_enemyBaseX, _enemyBaseY, 1200);

                if (enemyAcu.Hp / enemyAcu.Stats.MaxHp < 0.35)
                {
                    enemyAcu.ClearOrderTarget();
                    enemyAcu.SetMoveTarget(_enemyBaseX, _enemyBaseY);
                    any = true;

                    if (threat > 0)
                    {
                        OrderEnemyMobilesAttackMove(_enemyBaseX, _enemyBaseY, true);
                        any = true;
                    }
                }
                else
                {
                    if (threat > 0)
                    {
                        OrderEnemyMobilesAttackMove(_enemyBaseX, _enemyBaseY, true);
                        any = true;
                    }
                    else
                    {
                        int ready = CountEnemyMobilesNear(_enemyBaseX, _enemyBaseY, 900, true);
                        if (ready >= 7)
                        {
                            OrderEnemyMobilesAttackMove(tx, ty, false);
                            any = true;
                        }
                        else
                        {
                            if (OrderIdleEnemyMobilesAttackMove(tx, ty))
                                any = true;
                        }
                    }

                    if (playerTarget != null)
                    {
                        double dx = playerTarget.X - enemyAcu.X;
                        double dy = playerTarget.Y - enemyAcu.Y;

                        if (dx * dx + dy * dy <= 1200 * 1200)
                        {
                            enemyAcu.SetOrderTarget(playerTarget.Id);
                            any = true;
                        }
                        else
                        {
                            if (!enemyAcu.HasMoveTarget && !enemyAcu.HasOrderTarget)
                            {
                                enemyAcu.SetAttackMoveGoal(tx, ty);
                                any = true;
                            }
                        }
                    }
                }
            }

            if (_enemyBuildAcc >= 1.25)
            {
                _enemyBuildAcc = 0;
                if (EnemyTryBuildBase(enemyAcu))
                    any = true;
            }

            return any;
        }

        Unit FindAnyAlivePlayerUnit()
        {
            for (int i = 0; i < _units.Count; i++)
            {
                var u = _units[i];
                if (u.Team != PlayerTeam) continue;
                if (u.Hp <= 0) continue;
                if (u.UnderConstruction) continue;
                return u;
            }
            return null;
        }

        int CountPlayerMobilesNear(double x, double y, double radius)
        {
            double r2 = radius * radius;
            int c = 0;

            for (int i = 0; i < _units.Count; i++)
            {
                var u = _units[i];
                if (u.Team != PlayerTeam) continue;
                if (u.Hp <= 0) continue;
                if (u.UnderConstruction) continue;
                if (u.Stats.IsStructure) continue;

                double dx = u.X - x;
                double dy = u.Y - y;
                if (dx * dx + dy * dy <= r2)
                    c++;
            }

            return c;
        }

        int CountEnemyMobilesNear(double x, double y, double radius, bool requireIdle)
        {
            double r2 = radius * radius;
            int c = 0;

            for (int i = 0; i < _units.Count; i++)
            {
                var u = _units[i];
                if (u.Team != EnemyTeam) continue;
                if (u.Hp <= 0) continue;
                if (u.UnderConstruction) continue;
                if (u.Stats.IsStructure) continue;

                if (requireIdle)
                {
                    if (u.HasOrderTarget) continue;
                    if (u.HasMoveTarget) continue;
                    if (u.HasAttackMoveGoal) continue;
                }

                double dx = u.X - x;
                double dy = u.Y - y;
                if (dx * dx + dy * dy <= r2)
                    c++;
            }

            return c;
        }

        void OrderEnemyMobilesAttackMove(double tx, double ty, bool force)
        {
            for (int i = 0; i < _units.Count; i++)
            {
                var u = _units[i];
                if (u.Team != EnemyTeam) continue;
                if (u.Hp <= 0) continue;
                if (u.UnderConstruction) continue;
                if (u.Stats.IsStructure) continue;

                if (!force)
                {
                    if (u.HasOrderTarget) continue;
                    if (u.HasMoveTarget) continue;
                    if (u.HasAttackMoveGoal) continue;
                }

                u.ClearOrderTarget();
                u.SetAttackMoveGoal(tx, ty);
            }
        }

        bool OrderIdleEnemyMobilesAttackMove(double tx, double ty)
        {
            bool any = false;

            for (int i = 0; i < _units.Count; i++)
            {
                var u = _units[i];
                if (u.Team != EnemyTeam) continue;
                if (u.Hp <= 0) continue;
                if (u.UnderConstruction) continue;
                if (u.Stats.IsStructure) continue;

                if (!u.HasMoveTarget && !u.HasAttackMoveGoal && !u.HasOrderTarget)
                {
                    u.SetAttackMoveGoal(tx, ty);
                    any = true;
                }
            }

            return any;
        }

        bool EnemyTryBuildBase(Unit enemyAcu)
        {
            if (enemyAcu == null) return false;
            if (enemyAcu.Hp <= 0) return false;
            if (enemyAcu.UnderConstruction) return false;
            if (!enemyAcu.Stats.CanBuild) return false;
            if (enemyAcu.BuildTargetId != 0) return false;

            double cx = _enemyBaseX;
            double cy = _enemyBaseY;

            if (!HasEnemyStructure(UnitType.LandFactoryT1, 2400))
            {
                if (AiTryPlaceBuilding(enemyAcu, UnitType.LandFactoryT1, cx, cy, 260, 520))
                    return true;
            }

            if (CountEnemyStructures(UnitType.MexT1, 2200) < 2)
                if (AiTryPlaceBuilding(enemyAcu, UnitType.MexT1, cx, cy, 260, 820))
                    return true;

            if (CountEnemyStructures(UnitType.PGenT1, 2200) < 2)
                if (AiTryPlaceBuilding(enemyAcu, UnitType.PGenT1, cx, cy, 260, 820))
                    return true;

            if (CountEnemyStructures(UnitType.RadarT1, 2600) < 1)
                if (AiTryPlaceBuilding(enemyAcu, UnitType.RadarT1, cx, cy, 300, 900))
                    return true;

            if (CountEnemyStructures(UnitType.PointDefenseT1, 2400) < 2)
                if (AiTryPlaceBuilding(enemyAcu, UnitType.PointDefenseT1, cx, cy, 260, 760))
                    return true;

            if (CountEnemyStructures(UnitType.AATurretT1, 2600) < 1)
                if (AiTryPlaceBuilding(enemyAcu, UnitType.AATurretT1, cx, cy, 260, 760))
                    return true;

            return false;
        }

        bool HasEnemyStructure(UnitType type, double radius)
        {
            double r2 = radius * radius;

            for (int i = 0; i < _units.Count; i++)
            {
                var u = _units[i];
                if (u.Team != EnemyTeam) continue;
                if (u.Type != type) continue;
                if (u.Hp <= 0) continue;

                double dx = u.X - _enemyBaseX;
                double dy = u.Y - _enemyBaseY;
                if (dx * dx + dy * dy <= r2)
                    return true;
            }

            return false;
        }

        int CountEnemyStructures(UnitType type, double radius)
        {
            double r2 = radius * radius;
            int c = 0;

            for (int i = 0; i < _units.Count; i++)
            {
                var u = _units[i];
                if (u.Team != EnemyTeam) continue;
                if (u.Type != type) continue;
                if (u.Hp <= 0) continue;

                double dx = u.X - _enemyBaseX;
                double dy = u.Y - _enemyBaseY;
                if (dx * dx + dy * dy <= r2)
                    c++;
            }

            return c;
        }

        bool AiTryPlaceBuilding(Unit builder, UnitType type, double cx, double cy, double minR, double maxR)
        {
            if (_map == null) return false;

            int tries = 10;
            double ts = _map.TileSize;

            for (int i = 0; i < tries; i++)
            {
                double a = (_aiRnd != null ? _aiRnd.NextDouble() : 0.5) * Math.PI * 2.0;
                double r = minR + (_aiRnd != null ? _aiRnd.NextDouble() : 0.5) * (maxR - minR);

                double x = cx + Math.Cos(a) * r;
                double y = cy + Math.Sin(a) * r;

                int tx = (int)Math.Floor(x / ts);
                int ty = (int)Math.Floor(y / ts);
                if (tx < 0) tx = 0;
                if (ty < 0) ty = 0;
                if (tx >= _map.TilesX) tx = _map.TilesX - 1;
                if (ty >= _map.TilesY) ty = _map.TilesY - 1;
                x = tx * ts + ts * 0.5;
                y = ty * ts + ts * 0.5;

                if (!CanPlaceAtNoCost(x, y, type))
                    continue;

                var b = AddUnit(type, x, y, EnemyTeam);
                b.UnderConstruction = true;
                b.BuildProgress01 = 0.0;

                if (b.Stats.IsFactory)
                {
                    b.RallyX = b.X - 240;
                    b.RallyY = b.Y;
                    _enemyFactoryId = b.Id;
                }

                builder.ClearOrderTarget();
                builder.BuildTargetId = b.Id;
                builder.SetMoveTarget(b.X, b.Y);
                return true;
            }

            return false;
        }

        bool CanPlaceAtNoCost(double x, double y, UnitType type)
        {
            var s = UnitCatalog.Get(type);

            double worldW = _map.TilesX * _map.TileSize;
            double worldH = _map.TilesY * _map.TileSize;

            double border = _map.TileSize;

            double minX = border + s.Radius;
            double minY = border + s.Radius;
            double maxX = worldW - border - s.Radius;
            double maxY = worldH - border - s.Radius;

            if (x < minX || y < minY || x > maxX || y > maxY) return false;

            if (type == UnitType.MexT1)
            {
                if (_resourceSpots == null) return false;
                double sx, sy;
                if (!_resourceSpots.CanPlaceMex(x, y, _units, _map.TileSize * 2.0, out sx, out sy))
                    return false;
            }

            double rr = s.Radius + 22;

            for (int i = 0; i < _units.Count; i++)
            {
                var u = _units[i];
                if (u.Hp <= 0) continue;

                double dx = u.X - x;
                double dy = u.Y - y;
                double r2 = (u.Stats.Radius + rr) * (u.Stats.Radius + rr);
                if (dx * dx + dy * dy < r2)
                    return false;
            }

            return true;
        }

        public void CenterOnNormalized(double nx, double ny)
        {
            if (_map == null) return;

            nx = Clamp01(nx);
            ny = Clamp01(ny);

            double worldW = _map.TilesX * _map.TileSize;
            double worldH = _map.TilesY * _map.TileSize;

            CenterOnWorld(nx * worldW, ny * worldH);
        }

        public void CenterOnWorld(double worldX, double worldY)
        {
            double viewW = ActualWidth / _zoom;
            double viewH = ActualHeight / _zoom;

            double oldX = _camX;
            double oldY = _camY;

            _camX = worldX - viewW * 0.5;
            _camY = worldY - viewH * 0.5;

            ClampCamera();

            if (Math.Abs(_camX - oldX) > 0.0001 || Math.Abs(_camY - oldY) > 0.0001)
            {
                InvalidateVisual();
                RaiseCameraChanged();
            }
        }

        void LoadMap(MapConfig cfg)
        {
            _cfg = cfg;

            _map = string.IsNullOrWhiteSpace(cfg.BlueprintPath)
                ? MapGenerator.Generate(cfg)
                : MapGenerator.GenerateFromBlueprint(cfg, cfg.BlueprintPath);

            int visN = _map.TilesX * _map.TilesY;
            _visStamp = new int[visN];
            _explored = new bool[visN];
            _visFrame = 1;
            _visAcc = 0;

            _tiles = new TileSet(_store, cfg.Seed);

            _overview = OverviewMapBuilder.Build(_map, _tiles, pixelsPerTile: 4, blurRadius: 2);
            OverviewChanged?.Invoke(_overview);

            _decals.Clear();
            GenerateDecals(cfg.Seed + 900, _map, _decals);

            _useOverview = true;

            FitToScreen();

            _matchState = MatchState.Running;
            _buildMode = false;
            _ghostOk = false;

            _enemySpawnAcc = 0;
            _enemySpawnCounter = 0;

            _aiRnd = new Random(unchecked(cfg.Seed * 196613 + 1337));
            _enemyBuildAcc = 0;
            _enemyCommandAcc = 0;
            _enemyBaseX = 0;
            _enemyBaseY = 0;

            SpawnMvpUnits();
            InitEconomyAndSpots();

            UpdateSelectionSnapshot();
            TickEconomy();

            InvalidateVisual();
        }

        void SpawnMvpUnits()
        {
            _units.Clear();
            _wrecks.Clear();
            _reclaimOrders.Clear();

            _groups = new SelectionGroups();
            _lastGroupDigit = -1;
            _lastGroupTapSec = -100;
            _nextUnitId = 1;
            _nextWreckId = 1;

            double worldW = _map.TilesX * _map.TileSize;
            double worldH = _map.TilesY * _map.TileSize;

            double edgePad = _map.TileSize * 35.0;

            double pX = edgePad;
            double pY = worldH - edgePad;

            double e1X = worldW - edgePad;
            double e1Y = edgePad + worldH * 0.25;

            double e2X = edgePad + worldW * 0.6;
            double e2Y = edgePad;

            var acu = AddUnit(UnitType.ACU, pX, pY, PlayerTeam);
            _playerAcuId = acu.Id;
            acu.Selected = true;

            AddUnit(UnitType.EngineerT1, pX + 140, pY - 80, PlayerTeam);
            var fac = AddUnit(UnitType.LandFactoryT1, pX + 520, pY - 40, PlayerTeam);
            fac.RallyX = ClampWorldX(fac.X + 700);
            fac.RallyY = ClampWorldY(fac.Y - 100);

            var enemyAcu1 = AddUnit(UnitType.ACU, e1X, e1Y, EnemyTeam);
            _enemyAcuId = enemyAcu1.Id;
            AddUnit(UnitType.EngineerT1, e1X - 140, e1Y + 80, EnemyTeam);
            var ef1 = AddUnit(UnitType.LandFactoryT1, e1X - 520, e1Y + 40, EnemyTeam);
            _enemyFactoryId = ef1.Id;
            ef1.RallyX = ClampWorldX(ef1.X - 700);
            ef1.RallyY = ClampWorldY(ef1.Y + 100);

            var enemyAcu2 = AddUnit(UnitType.ACU, e2X, e2Y, EnemyTeam2);
            _enemy2AcuId = enemyAcu2.Id;
            AddUnit(UnitType.EngineerT1, e2X - 140, e2Y + 80, EnemyTeam2);
            var ef2 = AddUnit(UnitType.LandFactoryT1, e2X - 520, e2Y + 40, EnemyTeam2);
            _enemy2FactoryId = ef2.Id;
            ef2.RallyX = ClampWorldX(ef2.X - 700);
            ef2.RallyY = ClampWorldY(ef2.Y + 100);

            _enemyAi1 = new EnemyAI(_map, EnemyTeam, PlayerTeam, e1X, e1Y, () => _units, FindUnitById, AddUnit, SpawnConstruction, () => _resourceSpots, new[] { PlayerTeam, EnemyTeam2 });
            _enemyAi2 = new EnemyAI(_map, EnemyTeam2, PlayerTeam, e2X, e2Y, () => _units, FindUnitById, AddUnit, SpawnConstruction, () => _resourceSpots, new[] { PlayerTeam, EnemyTeam });
        }
        Unit SpawnConstruction(UnitType type, double x, double y, int team)
        {
            var u = AddUnit(type, x, y, team);
            u.UnderConstruction = true;
            u.BuildProgress01 = 0;
            u.Hp = Math.Max(1, u.Stats.MaxHp * 0.1);
            return u;
        }

        Unit AddUnit(UnitType type, double x, double y, int team)
        {
            var u = new Unit(_nextUnitId++, type, x, y, team);
            _units.Add(u);
            return u;
        }

        Unit FindUnitById(int id)
        {
            for (int i = 0; i < _units.Count; i++)
                if (_units[i].Id == id) return _units[i];
            return null;
        }

        void InitEconomyAndSpots()
        {
            _eco.SetStored(PlayerTeam, _massStored, _energyStored);
            _eco.SetStored(EnemyTeam, 1200, 6000);
            _eco.SetStored(EnemyTeam2, 1200, 6000);

            int w = _map.TilesX;
            int h = _map.TilesY;

            int count = 140;
            int edgePadTiles = 6;
            int minDistTiles = 12;

            _resourceSpots = ResourceSpots.Generate(_map, _cfg.Seed + 777, count, edgePadTiles, minDistTiles);
        }

        void FitToScreen()
        {
            if (_map == null) return;

            double worldW = _map.TilesX * _map.TileSize;
            double worldH = _map.TilesY * _map.TileSize;

            double zx = ActualWidth / worldW;
            double zy = ActualHeight / worldH;

            double oldZ = _zoom;
            double oldX = _camX;
            double oldY = _camY;

            _zoom = Clamp(Math.Min(zx, zy), 0.004, 2.5);
            _camX = 0;
            _camY = 0;

            ClampCamera();

            if (Math.Abs(_zoom - oldZ) > 0.0000001 || Math.Abs(_camX - oldX) > 0.0001 || Math.Abs(_camY - oldY) > 0.0001)
            {
                InvalidateVisual();
                RaiseCameraChanged();
            }
        }

        protected override void OnRender(DrawingContext dc)
        {
            dc.DrawRectangle(Brushes.Black, null, new Rect(0, 0, ActualWidth, ActualHeight));
            if (_map == null) return;

            var sh = _fx.GetShake();
            dc.PushTransform(new TranslateTransform(sh.SX, sh.SY));

            double worldW = _map.TilesX * _map.TileSize;
            double worldH = _map.TilesY * _map.TileSize;

            double viewW = ActualWidth / _zoom;
            double viewH = ActualHeight / _zoom;

            if (_overview == null) _useOverview = false;
            else
            {
                if (_useOverview)
                {
                    if (_zoom > OverviewThresholdHigh) _useOverview = false;
                }
                else
                {
                    if (_zoom < OverviewThresholdLow) _useOverview = true;
                }
            }

            if (_useOverview && _overview != null)
            {
                RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.HighQuality);
                var rect = new Rect(-_camX * _zoom, -_camY * _zoom, worldW * _zoom, worldH * _zoom);
                dc.DrawImage(_overview, rect);
                DrawResourceSpots(dc);
                DrawUnits(dc);
                _fx.Draw(dc, _camX, _camY, _zoom);
                DrawBuildGhost(dc);
                DrawSelectionBox(dc);
                dc.Pop();
                DrawMatchOverlay(dc);
                if (_showHelp) HelpOverlayRenderer.Draw(dc);
                return;
            }

            RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.NearestNeighbor);

            int ts = _map.TileSize;

            int x0 = (int)Math.Floor(_camX / ts) - 1;
            int y0 = (int)Math.Floor(_camY / ts) - 1;
            int x1 = (int)Math.Ceiling((_camX + viewW) / ts) + 1;
            int y1 = (int)Math.Ceiling((_camY + viewH) / ts) + 1;

            x0 = Math.Max(0, x0);
            y0 = Math.Max(0, y0);
            x1 = Math.Min(_map.TilesX - 1, x1);
            y1 = Math.Min(_map.TilesY - 1, y1);

            double baseX = -_camX * _zoom;
            double baseY = -_camY * _zoom;
            double tilePix = ts * _zoom;

            for (int y = y0; y <= y1; y++)
            {
                int sy0 = (int)Math.Round(baseY + y * tilePix);
                int sy1 = (int)Math.Round(baseY + (y + 1) * tilePix);
                int h = sy1 - sy0;
                if (h < 1) h = 1;

                for (int x = x0; x <= x1; x++)
                {
                    byte t = _map.GetTile(x, y);
                    var img = _tiles.Get(t, x, y);
                    if (img == null) continue;

                    int sx0 = (int)Math.Round(baseX + x * tilePix);
                    int sx1 = (int)Math.Round(baseX + (x + 1) * tilePix);
                    int w = sx1 - sx0;
                    if (w < 1) w = 1;

                    dc.DrawImage(img, new Rect(sx0, sy0, w + 1, h + 1));
                }
            }

            if (_showDecals && _decals.Count > 0 && _zoom > 0.10)
            {
                double vx0 = _camX;
                double vy0 = _camY;
                double vx1 = _camX + viewW;
                double vy1 = _camY + viewH;

                foreach (var d in _decals)
                {
                    double hwWorld = d.Img.PixelWidth * d.Scale * 0.5;
                    double hhWorld = d.Img.PixelHeight * d.Scale * 0.5;

                    if (d.X + hwWorld < vx0 || d.X - hwWorld > vx1 || d.Y + hhWorld < vy0 || d.Y - hhWorld > vy1)
                        continue;

                    double sx = (d.X - _camX) * _zoom;
                    double sy = (d.Y - _camY) * _zoom;

                    double w = d.Img.PixelWidth * d.Scale * _zoom;
                    double h = d.Img.PixelHeight * d.Scale * _zoom;

                    dc.PushOpacity(d.Opacity);
                    dc.DrawImage(d.Img, new Rect(sx - w * 0.5, sy - h * 0.5, w, h));
                    dc.Pop();
                }
            }

            DrawResourceSpots(dc);
            DrawUnits(dc);
            _fx.Draw(dc, _camX, _camY, _zoom);
            DrawBuildGhost(dc);
            DrawSelectionBox(dc);
            dc.Pop();
            DrawMatchOverlay(dc);
            if (_showHelp) HelpOverlayRenderer.Draw(dc);
        }

        bool IsVisibleToPlayer(double x, double y)
        {
            return true;
        }

        bool UpdateVisibility(double dt)
        {
            if (_map == null) return false;
            if (_visStamp == null || _explored == null) return false;

            _visAcc += dt;
            if (_visAcc < VisUpdateInterval) return false;
            _visAcc = 0;

            _visFrame++;
            if (_visFrame == int.MaxValue)
            {
                Array.Clear(_visStamp, 0, _visStamp.Length);
                _visFrame = 1;
            }

            int w = _map.TilesX;
            int h = _map.TilesY;
            int ts = _map.TileSize;

            for (int i = 0; i < _units.Count; i++)
            {
                var u = _units[i];
                if (u.Hp <= 0) continue;
                if (u.Team != PlayerTeam) continue;
                if (u.UnderConstruction) continue;

                double vr = u.Stats.VisionRange;
                if (vr <= 0) continue;

                int cx = (int)(u.X / ts);
                int cy = (int)(u.Y / ts);

                int rt = (int)Math.Ceiling(vr / ts);
                if (rt < 1) rt = 1;
                int x0 = Math.Max(0, cx - rt);
                int y0 = Math.Max(0, cy - rt);
                int x1 = Math.Min(w - 1, cx + rt);
                int y1 = Math.Min(h - 1, cy + rt);

                double vr2 = vr * vr;

                for (int ty = y0; ty <= y1; ty++)
                {
                    double py = (ty + 0.5) * ts;
                    double dy = py - u.Y;
                    for (int tx = x0; tx <= x1; tx++)
                    {
                        double px = (tx + 0.5) * ts;
                        double dx = px - u.X;
                        if (dx * dx + dy * dy > vr2) continue;
                        int idx = ty * w + tx;
                        _visStamp[idx] = _visFrame;
                        _explored[idx] = true;
                    }
                }
            }

            return true;
        }

        void DrawMatchOverlay(DrawingContext dc)
        {
            if (_matchState == MatchState.Running) return;

            string title = _matchState == MatchState.Victory ? "VICTORY" : "DEFEAT";
            string hint = "Press ENTER to restart";

            var dpi = VisualTreeHelper.GetDpi(this);
            double px = dpi.PixelsPerDip;

            var titleFt = new FormattedText(
                title,
                CultureInfo.InvariantCulture,
                FlowDirection.LeftToRight,
                new Typeface(new FontFamily("Consolas"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal),
                64,
                Brushes.White,
                px);

            var hintFt = new FormattedText(
                hint,
                CultureInfo.InvariantCulture,
                FlowDirection.LeftToRight,
                new Typeface(new FontFamily("Consolas"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal),
                18,
                new SolidColorBrush(Color.FromArgb(210, 210, 220, 235)),
                px);

            double cx = ActualWidth * 0.5;
            double cy = ActualHeight * 0.5;

            double w = Math.Max(titleFt.Width, hintFt.Width) + 80;
            double h = titleFt.Height + hintFt.Height + 50;

            var bg = new SolidColorBrush(Color.FromArgb(170, 0, 0, 0));
            dc.DrawRoundedRectangle(bg, null, new Rect(cx - w * 0.5, cy - h * 0.5, w, h), 16, 16);

            dc.DrawText(titleFt, new Point(cx - titleFt.Width * 0.5, cy - h * 0.5 + 18));
            dc.DrawText(hintFt, new Point(cx - hintFt.Width * 0.5, cy - h * 0.5 + 18 + titleFt.Height + 12));
        }


        void DrawResourceSpots(DrawingContext dc)
        {
            if (_resourceSpots == null) return;

            double sx0 = -_camX * _zoom;
            double sy0 = -_camY * _zoom;

            double r = Math.Max(2.0, 5.0 * _zoom);
            if (r > 10.0) r = 10.0;

            var spots = _resourceSpots.Spots;
            for (int i = 0; i < spots.Count; i++)
            {
                double sx = sx0 + spots[i].X * _zoom;
                double sy = sy0 + spots[i].Y * _zoom;
                dc.DrawEllipse(_spotFill, _spotPen, new Point(sx, sy), r, r);
            }
        }
        void DrawUnits(DrawingContext dc)
        {
            if (_units.Count == 0) return;

            double viewW = ActualWidth / _zoom;
            double viewH = ActualHeight / _zoom;

            double vx0 = _camX;
            double vy0 = _camY;
            double vx1 = _camX + viewW;
            double vy1 = _camY + viewH;

            for (int i = 0; i < _wrecks.Count; i++)
            {
                var w = _wrecks[i];
                double r = w.Radius;

                if (w.X + r < vx0 || w.X - r > vx1 || w.Y + r < vy0 || w.Y - r > vy1)
                    continue;

                if (!IsVisibleToPlayer(w.X, w.Y))
                    continue;

                double sx = (w.X - _camX) * _zoom;
                double sy = (w.Y - _camY) * _zoom;

                double sz = Math.Max(10, Math.Min(64, (w.Radius * 2.0) * _zoom));

                if (_wreckImg != null)
                    dc.DrawImage(_wreckImg, new Rect(sx - sz * 0.5, sy - sz * 0.5, sz, sz));
                else
                    dc.DrawEllipse(Brushes.DimGray, null, new Point(sx, sy), Math.Max(2, w.Radius * _zoom), Math.Max(2, w.Radius * _zoom));
            }

            for (int i = 0; i < _units.Count; i++)
            {
                var u = _units[i];
                double r = u.Stats.Radius;

                if (u.X + r < vx0 || u.X - r > vx1 || u.Y + r < vy0 || u.Y - r > vy1)
                    continue;

                if (u.Team != PlayerTeam && !IsVisibleToPlayer(u.X, u.Y))
                    continue;

                double sx = (u.X - _camX) * _zoom;
                double sy = (u.Y - _camY) * _zoom;

                double rp = Math.Max(3, r * _zoom);

                Brush fill;
                if (u.Team == EnemyTeam) fill = Brushes.IndianRed;
                else if (u.Team == EnemyTeam2) fill = Brushes.OrangeRed;
                else if (u.Stats.IsStructure) fill = Brushes.DimGray;
                else if (u.Stats.IsAir) fill = Brushes.SteelBlue;
                else fill = Brushes.OliveDrab;

                double alpha = u.UnderConstruction ? 0.45 : 1.0;

                if (u.Stats.IsStructure)
                {
                    double s = rp * 2.2;
                    dc.PushOpacity(alpha);
                    dc.DrawRectangle(fill, null, new Rect(sx - s * 0.5, sy - s * 0.5, s, s));
                    dc.Pop();

                    if (u.Selected)
                        dc.DrawRectangle(_selFill, _selPen, new Rect(sx - s * 0.5 - 2, sy - s * 0.5 - 2, s + 4, s + 4));

                    if (u.Stats.IsFactory && !u.UnderConstruction)
                    {
                        double rx = (u.RallyX - _camX) * _zoom;
                        double ry = (u.RallyY - _camY) * _zoom;
                        dc.DrawEllipse(null, _rallyPen, new Point(rx, ry), 7, 7);
                    }
                }
                else
                {
                    dc.PushOpacity(alpha);
                    dc.DrawEllipse(fill, null, new Point(sx, sy), rp, rp);
                    dc.Pop();

                    if (u.Selected)
                        dc.DrawEllipse(_selFill, _selPen, new Point(sx, sy), rp + 6, rp + 6);
                }

                double barW = Math.Max(18, rp * 3.2);
                double barH = 4;
                double bx = sx - barW * 0.5;
                double by = sy + rp + 8;

                dc.DrawRectangle(new SolidColorBrush(Color.FromArgb(160, 10, 12, 15)), null, new Rect(bx, by, barW, barH));

                double p01;
                if (u.UnderConstruction) p01 = Clamp01(u.BuildProgress01);
                else if (u.Stats.IsFactory && u.IsProducing) p01 = Clamp01(u.ProduceProgress01);
                else
                {
                    p01 = u.Hp <= 0 ? 0 : (u.Hp / u.Stats.MaxHp);
                    if (p01 > 1) p01 = 1;
                }

                dc.DrawRectangle(new SolidColorBrush(Color.FromArgb(220, 102, 167, 255)), null, new Rect(bx, by, barW * p01, barH));
            }
        }

        void DrawSelectionBox(DrawingContext dc)
        {
            if (!_selecting) return;
            if (_selectRect.Width < 2 || _selectRect.Height < 2) return;
            dc.DrawRectangle(_boxFill, _boxPen, _selectRect);
        }

        void DrawBuildGhost(DrawingContext dc)
        {
            if (!_buildMode) return;

            var stats = UnitCatalog.Get(_buildType);
            double r = stats.Radius;
            double rp = Math.Max(6, r * _zoom);

            double sx = (_ghostX - _camX) * _zoom;
            double sy = (_ghostY - _camY) * _zoom;

            Pen pen = _ghostOk ? _ghostOkPen : _ghostBadPen;

            if (stats.IsStructure)
            {
                double s = rp * 2.2;
                dc.DrawRectangle(_ghostFill, pen, new Rect(sx - s * 0.5, sy - s * 0.5, s, s));
            }
            else
            {
                dc.DrawEllipse(_ghostFill, pen, new Point(sx, sy), rp, rp);
            }
        }

        bool TickUnits(double dt)
        {
            if (_units.Count == 0) return false;

            bool moved = false;
            for (int i = 0; i < _units.Count; i++)
            {
                var u = _units[i];
                double ox = u.X;
                double oy = u.Y;

                TickUnitMove(u, dt);

                if (!u.Stats.IsStructure)
                    ClampUnitToPlayable(u);

                if (!u.Stats.IsStructure && u.HasAttackMoveGoal && !u.HasMoveTarget)
                {
                    double dx = u.AttackMoveX - u.X;
                    double dy = u.AttackMoveY - u.Y;
                    if (dx * dx + dy * dy <= 4.0)
                        u.ClearAttackMove();
                }

                if (Math.Abs(u.X - ox) > 0.001 || Math.Abs(u.Y - oy) > 0.001)
                    moved = true;
            }
            return moved;
        }


        void GatherEconomyRequests(double dt)
        {
            for (int i = 0; i < _units.Count; i++)
            {
                var builder = _units[i];
                if (builder.Team != PlayerTeam && builder.Team != EnemyTeam && builder.Team != EnemyTeam2) continue;
                if (builder.Hp <= 0) continue;
                if (builder.UnderConstruction) continue;
                if (!builder.Stats.CanBuild) continue;
                if (builder.BuildTargetId == 0 && builder.RepairTargetId == 0) continue;

                if (builder.BuildTargetId != 0)
                {
                    var target = FindUnitById(builder.BuildTargetId);
                    if (target == null || !target.UnderConstruction) continue;

                    double dx = target.X - builder.X;
                    double dy = target.Y - builder.Y;
                    double d2 = dx * dx + dy * dy;

                    double br = builder.Stats.BuildRange;
                    if (d2 > br * br) continue;

                    double t = target.Stats.BuildTime;
                    if (t <= 0) t = 1.0;

                    double addFull = (builder.Stats.BuildPower * dt) / t;
                    if (addFull <= 0) continue;

                    _eco.AddRequest(builder.Team, target.Stats.BuildCostMass * addFull, target.Stats.BuildCostEnergy * addFull);
                    continue;
                }

                if (builder.RepairTargetId != 0)
                {
                    var target = FindUnitById(builder.RepairTargetId);
                    if (target == null || target.UnderConstruction) continue;
                    if (target.Hp <= 0) continue;
                    if (target.Team != builder.Team) continue;
                    if (target.Hp >= target.Stats.MaxHp * 0.999) continue;

                    double dx = target.X - builder.X;
                    double dy = target.Y - builder.Y;
                    double d2 = dx * dx + dy * dy;

                    double br = builder.Stats.BuildRange;
                    if (d2 > br * br) continue;

                    double t = target.Stats.BuildTime;
                    if (t <= 0) t = 1.0;

                    double addFull = (builder.Stats.BuildPower * dt) / t;
                    if (addFull <= 0) continue;

                    _eco.AddRequest(builder.Team, target.Stats.BuildCostMass * addFull, target.Stats.BuildCostEnergy * addFull);
                }
            }

            for (int i = 0; i < _units.Count; i++)
            {
                var f = _units[i];
                if (f.Team != PlayerTeam && f.Team != EnemyTeam && f.Team != EnemyTeam2) continue;
                if (!f.Stats.IsFactory) continue;
                if (f.Hp <= 0) continue;
                if (f.UnderConstruction) continue;

                if (f.IsUpgrading)
                {
                    double tUp = f.UpgradeTime;
                    if (tUp <= 0) tUp = 1.0;

                    double powerUp = f.Stats.BuildPower;
                    if (f.TechLevel >= 2) powerUp *= 1.9;
                    if (powerUp <= 0) powerUp = 1.0;

                    double addFullUp = (powerUp * dt) / tUp;
                    if (addFullUp > 0)
                        _eco.AddRequest(f.Team, f.UpgradeCostMass * addFullUp, f.UpgradeCostEnergy * addFullUp);

                    continue;
                }
                UnitType type;
                if (f.IsProducing) type = f.ProducingType;
                else
                {
                    if (f.Queue.Count == 0) continue;
                    type = f.Queue[0];
                }

                var prodStats = UnitCatalog.Get(type);
                double t = prodStats.BuildTime;
                if (t <= 0) t = 1.0;

                double power = (f.TechLevel >= 2 ? f.Stats.BuildPower * 1.9 : f.Stats.BuildPower) + AssistPowerForFactory(f);
                if (power <= 0) power = 1.0;

                double addFull = (power * dt) / t;
                if (addFull <= 0) continue;

                _eco.AddRequest(f.Team, prodStats.BuildCostMass * addFull, prodStats.BuildCostEnergy * addFull);
            }
        }
        bool TickBuild(double dt)
        {
            bool any = false;

            for (int i = 0; i < _units.Count; i++)
            {
                var b = _units[i];
                if (b.Team != PlayerTeam && b.Team != EnemyTeam && b.Team != EnemyTeam2) continue;
                if (b.Hp <= 0) continue;
                if (b.UnderConstruction) continue;
                if (!b.Stats.CanBuild) continue;

                if (b.BuildTargetId == 0 && b.RepairTargetId == 0 && b.AssistFactoryId == 0)
                {
                    if (b.BuildQueueIds.Count == 0) continue;
                    StartNextQueuedTask(b);
                }

                if (b.AssistFactoryId != 0)
                {
                    var f = FindUnitById(b.AssistFactoryId);
                    if (f == null || f.Hp <= 0 || f.Team != b.Team || !f.Stats.IsFactory || f.UnderConstruction)
                    {
                        b.AssistFactoryId = 0;
                        continue;
                    }

                    double br = b.Stats.BuildRange;
                    double dx = f.X - b.X;
                    double dy = f.Y - b.Y;
                    if (dx * dx + dy * dy > br * br)
                        b.SetMoveTarget(f.X, f.Y);
                    else
                        b.ClearMoveTarget();
                    continue;
                }

                if (b.RepairTargetId != 0)
                {
                    var t = FindUnitById(b.RepairTargetId);
                    if (t == null || t.Hp <= 0 || t.Team != b.Team || t.UnderConstruction || t.Hp >= t.Stats.MaxHp * 0.999)
                    {
                        b.RepairTargetId = 0;
                        StartNextQueuedTask(b);
                        continue;
                    }

                    double br = b.Stats.BuildRange;
                    double dx = t.X - b.X;
                    double dy = t.Y - b.Y;
                    if (dx * dx + dy * dy > br * br)
                    {
                        b.SetMoveTarget(t.X, t.Y);
                        continue;
                    }

                    b.ClearMoveTarget();

                    double bt = t.Stats.BuildTime;
                    if (bt <= 0) bt = 1.0;

                    double stall = _eco.GetStall(b.Team);
                    double addFull = ((b.Stats.BuildPower * dt) / bt) * stall;
                    if (addFull <= 0) continue;

                    t.Hp += addFull * t.Stats.MaxHp;
                    if (t.Hp > t.Stats.MaxHp) t.Hp = t.Stats.MaxHp;
                    any = true;

                    if (t.Hp >= t.Stats.MaxHp * 0.999)
                    {
                        t.Hp = t.Stats.MaxHp;
                        b.RepairTargetId = 0;
                        StartNextQueuedTask(b);
                    }

                    continue;
                }

                if (b.BuildTargetId != 0)
                {
                    var t = FindUnitById(b.BuildTargetId);
                    if (t == null || !t.UnderConstruction)
                    {
                        b.BuildTargetId = 0;
                        StartNextQueuedTask(b);
                        continue;
                    }

                    double br = b.Stats.BuildRange;
                    double dx = t.X - b.X;
                    double dy = t.Y - b.Y;
                    if (dx * dx + dy * dy > br * br)
                    {
                        b.SetMoveTarget(t.X, t.Y);
                        continue;
                    }

                    b.ClearMoveTarget();

                    double bt = t.Stats.BuildTime;
                    if (bt <= 0) bt = 1.0;

                    double stall = _eco.GetStall(b.Team);
                    double add = ((b.Stats.BuildPower * dt) / bt) * stall;
                    if (add <= 0) continue;

                    t.BuildProgress01 += add;
                    if (t.BuildProgress01 >= 1.0)
                    {
                        t.BuildProgress01 = 1.0;
                        t.UnderConstruction = false;
                        b.BuildTargetId = 0;
                        any = true;
                        StartNextQueuedTask(b);
                    }
                    else
                    {
                        any = true;
                    }
                }
            }

            return any;
        }

        void StartNextQueuedTask(Unit b)
        {
            while (b.BuildQueueIds.Count > 0)
            {
                int id = b.BuildQueueIds[0];
                b.BuildQueueIds.RemoveAt(0);

                if (id == 0) continue;

                if (id < 0)
                {
                    int tid = -id;
                    var t = FindUnitById(tid);
                    if (t == null || t.Hp <= 0) continue;
                    if (t.Team != b.Team) continue;
                    if (t.UnderConstruction) continue;
                    if (t.Hp >= t.Stats.MaxHp * 0.999) continue;
                    b.RepairTargetId = tid;
                    b.SetMoveTarget(t.X, t.Y);
                    return;
                }
                else
                {
                    var t = FindUnitById(id);
                    if (t == null || t.Hp <= 0) continue;
                    if (!t.UnderConstruction) continue;
                    b.BuildTargetId = id;
                    b.SetMoveTarget(t.X, t.Y);
                    return;
                }
            }
        }

        double AssistPowerForFactory(Unit f)
        {
            double sum = 0;
            double br2;

            for (int i = 0; i < _units.Count; i++)
            {
                var b = _units[i];
                if (b.Team != f.Team) continue;
                if (b.Hp <= 0) continue;
                if (b.UnderConstruction) continue;
                if (!b.Stats.CanBuild) continue;
                if (b.AssistFactoryId != f.Id) continue;

                double br = b.Stats.BuildRange;
                br2 = br * br;
                double dx = f.X - b.X;
                double dy = f.Y - b.Y;
                if (dx * dx + dy * dy > br2) continue;

                sum += b.Stats.BuildPower;
            }

            return sum;
        }

        bool TickFactories(double dt)
        {
            bool any = false;

            for (int i = 0; i < _units.Count; i++)
            {
                var f = _units[i];
                if (f.Team != PlayerTeam && f.Team != EnemyTeam && f.Team != EnemyTeam2) continue;
                if (!f.Stats.IsFactory) continue;
                if (f.UnderConstruction) continue;

                if (!f.IsProducing)
                {
                    if (f.Queue.Count == 0) continue;
                    f.ProducingType = f.Queue[0];
                    f.Queue.RemoveAt(0);
                    f.IsProducing = true;
                    f.ProduceProgress01 = 0.0;
                    any = true;
                }

                var prodStats = UnitCatalog.Get(f.ProducingType);
                double t = prodStats.BuildTime;
                if (t <= 0) t = 1.0;

                double power = (f.TechLevel >= 2 ? f.Stats.BuildPower * 1.9 : f.Stats.BuildPower) + AssistPowerForFactory(f);
                if (power <= 0) power = 1.0;

                f.ProduceProgress01 += ((power * dt) / t) * _eco.GetStall(f.Team);

                if (f.ProduceProgress01 >= 1.0)
                {
                    f.ProduceProgress01 = 1.0;

                    double spawnX = f.X + 160;
                    double spawnY = f.Y + (_aiRnd.NextDouble() * 40.0 - 20.0);

                    var u = AddUnit(f.ProducingType, spawnX, spawnY, f.Team);
                    u.SetMoveTarget(f.RallyX, f.RallyY);

                    f.IsProducing = false;
                    f.ProduceProgress01 = 0.0;

                    any = true;
                }
                else
                {
                    any = true;
                }
            }

            if (any) UpdateSelectionSnapshot();
            return any;
        }

        bool TickCombat(double dt)
        {
            bool any = false;

            for (int i = 0; i < _units.Count; i++)
            {
                var a = _units[i];
                if (a.Hp <= 0) continue;
                if (a.UnderConstruction) continue;

                if (a.AggroTimeLeft > 0)
                {
                    a.AggroTimeLeft -= dt;
                    if (a.AggroTimeLeft <= 0)
                    {
                        a.AggroTimeLeft = 0;
                        a.AggroTargetId = 0;
                    }
                }

                var s = a.Stats;
                if (s.WeaponRange <= 0) continue;
                if (s.DamagePerShot <= 0) continue;
                if (s.FireCooldown <= 0) continue;

                a.FireCooldownLeft -= dt;
                if (a.FireCooldownLeft > 0) continue;

                double r = s.WeaponRange;
                double r2 = r * r;

                Unit order = null;
                if (a.HasOrderTarget && a.OrderTargetId != 0)
                {
                    var t = FindUnitById(a.OrderTargetId);
                    if (t == null || t.Hp <= 0 || t.Team == a.Team || t.UnderConstruction)
                    {
                        a.ClearOrderTarget();
                    }
                    else
                    {
                        double dx = t.X - a.X;
                        double dy = t.Y - a.Y;
                        double d2 = dx * dx + dy * dy;

                        if (d2 <= r2)
                        {
                            order = t;
                        }
                        else
                        {
                            if (!a.Stats.IsStructure)
                            {
                                if (a.HoldPosition && a.HoldHasAnchor)
                                {
                                    double cdx = t.X - a.HoldAnchorX;
                                    double cdy = t.Y - a.HoldAnchorY;
                                    double chase = 240;
                                    if (cdx * cdx + cdy * cdy <= chase * chase)
                                        a.SetMoveTarget(t.X, t.Y);
                                }
                                else
                                {
                                    a.SetMoveTarget(t.X, t.Y);
                                }
                            }
                        }
                    }
                }

                Unit aggro = null;
                if (order == null && a.AggroTargetId != 0)
                {
                    var t = FindUnitById(a.AggroTargetId);
                    if (t != null && t.Hp > 0 && t.Team != a.Team && !t.UnderConstruction)
                    {
                        double dx = t.X - a.X;
                        double dy = t.Y - a.Y;
                        double d2 = dx * dx + dy * dy;
                        if (d2 <= r2)
                            aggro = t;
                    }
                }

                Unit best = order ?? aggro;
                double bestScore = double.MaxValue;

                if (best == null)
                {
                    for (int j = 0; j < _units.Count; j++)
                    {
                        if (i == j) continue;
                        var t = _units[j];
                        if (t.Hp <= 0) continue;
                        if (t.Team == a.Team) continue;
                        if (t.UnderConstruction) continue;

                        double dx = t.X - a.X;
                        double dy = t.Y - a.Y;
                        double d2 = dx * dx + dy * dy;
                        if (d2 > r2) continue;

                        double score = TargetScore(a, t, d2);
                        if (score < bestScore)
                        {
                            bestScore = score;
                            best = t;
                        }
                    }
                }

                if (best == null)
                {
                    if (!a.Stats.IsStructure)
                    {
                        if (a.HoldPosition && a.HoldHasAnchor)
                        {
                            double dxh = a.HoldAnchorX - a.X;
                            double dyh = a.HoldAnchorY - a.Y;
                            double d2h = dxh * dxh + dyh * dyh;
                            double back = 40;
                            if (d2h > back * back)
                                a.SetMoveTarget(a.HoldAnchorX, a.HoldAnchorY);
                        }
                        else if (a.HasAttackMoveGoal && !a.HasMoveTarget)
                        {
                            a.SetMoveTarget(a.AttackMoveX, a.AttackMoveY);
                        }
                    }
                    continue;
                }

                if (!a.Stats.IsStructure && a.HasAttackMoveGoal)
                    a.ClearMoveTarget();

                best.Hp -= s.DamagePerShot;

                _fx.OnShot(a.X, a.Y, best.X, best.Y, s.DamagePerShot, best.Stats.IsStructure, best.Type == UnitType.ACU);

                if (best.Type == UnitType.ACU && best.Hp <= 0 && _matchState == MatchState.Running)
                {
                    if (best.Team == PlayerTeam)
                    {
                        _matchState = MatchState.Defeat;
                        InvalidateVisual();
                        return true;
                    }
                }

                best.AggroTargetId = a.Id;
                best.AggroTimeLeft = 2.0;

                a.FireCooldownLeft = s.FireCooldown;
                any = true;

                if (best.Hp <= 0)
                {
                    if (!a.Stats.IsStructure && a.HasAttackMoveGoal && !a.HasMoveTarget)
                        a.SetMoveTarget(a.AttackMoveX, a.AttackMoveY);
                }
            }

            return any;
        }

        static double TargetScore(Unit attacker, Unit target, double d2)
        {
            double typeBias = 0;

            if (attacker.Type == UnitType.ArtilleryT1)
                typeBias = target.Stats.IsStructure ? -35000 : 15000;
            else if (attacker.Type == UnitType.PointDefenseT1)
                typeBias = target.Stats.IsStructure ? 12000 : -12000;
            else
                typeBias = target.Stats.IsStructure ? 9000 : -9000;

            return d2 + typeBias;
        }

        void CreateWreckageFromUnit(Unit u)
        {
            if (u == null) return;
            if (u.Stats.BuildCostMass <= 0) return;

            double frac = u.Stats.IsStructure ? 0.75 : 0.55;
            double mass = u.Stats.BuildCostMass * frac;
            if (mass < 5) return;

            _wrecks.Add(new Wreckage
            {
                Id = _nextWreckId++,
                X = ClampWorldX(u.X),
                Y = ClampWorldY(u.Y),
                Radius = Math.Max(18, u.Stats.Radius * 0.7),
                MassLeft = mass,
                Team = u.Team
            });
        }

        bool CleanupDeadUnits()
        {
            if (_units.Count == 0) return false;

            bool removed = false;

            for (int i = _units.Count - 1; i >= 0; i--)
            {
                if (_units[i].Hp > 0) continue;

                int deadId = _units[i].Id;

                _groups.RemoveUnit(deadId);

                for (int k = 0; k < _units.Count; k++)
                {
                    if (_units[k].BuildTargetId == deadId)
                        _units[k].BuildTargetId = 0;

                    if (_units[k].AggroTargetId == deadId)
                    {
                        _units[k].AggroTargetId = 0;
                        _units[k].AggroTimeLeft = 0;
                    }

                    if (_units[k].HasOrderTarget && _units[k].OrderTargetId == deadId)
                        _units[k].ClearOrderTarget();
                }

                _fx.OnDeath(_units[i].X, _units[i].Y, _units[i].Stats.IsStructure, _units[i].Type == UnitType.ACU);

                CreateWreckageFromUnit(_units[i]);

                _units.RemoveAt(i);
                removed = true;
            }

            if (!removed) return false;

            if (_matchState == MatchState.Running)
            {
                bool playerAcuAlive = _units.Any(u => u.Type == UnitType.ACU && u.Team == PlayerTeam && u.Hp > 0);
                bool enemy1AcuAlive = _units.Any(u => u.Type == UnitType.ACU && u.Team == EnemyTeam && u.Hp > 0);
                bool enemy2AcuAlive = _units.Any(u => u.Type == UnitType.ACU && u.Team == EnemyTeam2 && u.Hp > 0);

                if (!playerAcuAlive) _matchState = MatchState.Defeat;
                else if (!enemy1AcuAlive && !enemy2AcuAlive) _matchState = MatchState.Victory;
            }

            bool anySelected = _units.Any(u => u.Selected && u.Team == PlayerTeam);
            if (!anySelected)
            {
                for (int i = 0; i < _units.Count; i++)
                {
                    if (_units[i].Team == PlayerTeam)
                    {
                        _units[i].Selected = true;
                        break;
                    }
                }
            }

            UpdateSelectionSnapshot();
            InvalidateVisual();
            return true;
        }

        void TickEconomy()
        {
            var e = _eco.Get(PlayerTeam);

            _massStored = e.MassStored;
            _massNet = e.MassNet;

            _energyStored = e.EnergyStored;
            _energyNet = e.EnergyNet;

            EconomyChanged?.Invoke(new EconomySnapshot
            {
                MassStored = _massStored,
                MassNet = _massNet,
                EnergyStored = _energyStored,
                EnergyNet = _energyNet
            });
        }

        void TickMove()
        {
            if (_map == null) return;

            double spd = 760.0 / _zoom;

            if ((Keyboard.Modifiers & ModifierKeys.Shift) != 0)
                spd *= 2.6;
            double dt = 1.0 / 60.0;

            double vx = 0;
            double vy = 0;

            if (_w) vy -= 1;
            if (_s) vy += 1;
            if (_a) vx -= 1;
            if (_d) vx += 1;

            if (vx == 0 && vy == 0) return;

            double len = Math.Sqrt(vx * vx + vy * vy);
            if (len > 0) { vx /= len; vy /= len; }

            double oldX = _camX;
            double oldY = _camY;

            _camX += vx * spd * dt;
            _camY += vy * spd * dt;

            ClampCamera();

            if (Math.Abs(_camX - oldX) > 0.0001 || Math.Abs(_camY - oldY) > 0.0001)
            {
                InvalidateVisual();
                RaiseCameraChanged();
            }
        }

        void RaiseCameraChanged()
        {
            if (_map == null) return;

            double worldW = _map.TilesX * _map.TileSize;
            double worldH = _map.TilesY * _map.TileSize;

            double viewW = ActualWidth / _zoom;
            double viewH = ActualHeight / _zoom;

            double nw = viewW / worldW;
            double nh = viewH / worldH;

            double nx = _camX / worldW;
            double ny = _camY / worldH;

            if (nw >= 1) { nw = 1; nx = 0; } else nx = Clamp(nx, 0, 1 - nw);
            if (nh >= 1) { nh = 1; ny = 0; } else ny = Clamp(ny, 0, 1 - nh);

            CameraChanged?.Invoke(new CameraSnapshot { NX = nx, NY = ny, NW = nw, NH = nh, Zoom = _zoom });
        }

        void ClampCamera()
        {
            if (_map == null) return;

            double worldW = _map.TilesX * _map.TileSize;
            double worldH = _map.TilesY * _map.TileSize;

            double viewW = ActualWidth / _zoom;
            double viewH = ActualHeight / _zoom;

            if (viewW >= worldW) _camX = (worldW - viewW) * 0.5;
            else _camX = Clamp(_camX, 0, worldW - viewW);

            if (viewH >= worldH) _camY = (worldH - viewH) * 0.5;
            else _camY = Clamp(_camY, 0, worldH - viewH);
        }

        (double wx, double wy) ScreenToWorld(double sx, double sy) => (_camX + sx / _zoom, _camY + sy / _zoom);
        (double sx, double sy) WorldToScreen(double wx, double wy) => ((wx - _camX) * _zoom, (wy - _camY) * _zoom);

        protected override void OnMouseDown(MouseButtonEventArgs e)
        {
            Focus();

            if (e.ChangedButton == MouseButton.Middle)
            {
                _panning = true;
                _panStart = e.GetPosition(this);
                _panCamX = _camX;
                _panCamY = _camY;
                CaptureMouse();
                e.Handled = true;
                return;
            }

            if (_matchState != MatchState.Running)
            {
                if (e.ChangedButton == MouseButton.Left || e.ChangedButton == MouseButton.Right)
                {
                    e.Handled = true;
                    return;
                }
            }

            if (e.ChangedButton == MouseButton.Left)
            {
                if (_buildMode)
                {
                    TryPlaceBuilding();
                    e.Handled = true;
                    return;
                }

                _selecting = true;
                _selectStart = e.GetPosition(this);
                _selectNow = _selectStart;
                _selectRect = new Rect(_selectStart, _selectStart);
                CaptureMouse();
                InvalidateVisual();
                e.Handled = true;
                return;
            }

            if (e.ChangedButton == MouseButton.Right)
            {
                if (_buildMode)
                {
                    _buildMode = false;
                    _ghostOk = false;
                    InvalidateVisual();
                    e.Handled = true;
                    return;
                }

                var p = e.GetPosition(this);
                var (wx, wy) = ScreenToWorld(p.X, p.Y);

                if (TrySetRallyPoint(wx, wy))
                {
                    InvalidateVisual();
                    e.Handled = true;
                    return;
                }

                int wreckId = HitTestWreckageId(wx, wy);
                if (wreckId != 0 && IssueReclaimCommand(wreckId))
                {
                    InvalidateVisual();
                    e.Handled = true;
                    return;
                }

                int friendId = HitTestFriendlyId(wx, wy);
                if (friendId != 0)
                {
                    var t = FindUnitById(friendId);
                    if (t != null && t.Hp > 0)
                    {
                        if (t.UnderConstruction)
                        {
                            IssueAssistBuildCommand(friendId);
                            InvalidateVisual();
                            e.Handled = true;
                            return;
                        }

                        if (t.Hp < t.Stats.MaxHp * 0.999)
                        {
                            IssueRepairCommand(friendId);
                            InvalidateVisual();
                            e.Handled = true;
                            return;
                        }

                        if (t.Stats.IsFactory)
                        {
                            IssueAssistFactoryCommand(friendId);
                            InvalidateVisual();
                            e.Handled = true;
                            return;
                        }
                    }
                }

                int enemyId = HitTestEnemyId(wx, wy);
                if (enemyId != 0)
                {
                    IssueAttackTargetCommand(enemyId);
                    e.Handled = true;
                    return;
                }

                if (_q && HasSelectedMobiles())
                {
                    IssueAttackMoveCommand(wx, wy);
                    e.Handled = true;
                    return;
                }

                IssueMoveCommand(wx, wy);
                e.Handled = true;
                return;
            }

            base.OnMouseDown(e);
        }

        int HitTestEnemyId(double wx, double wy)
        {
            int bestId = 0;
            double bestD2 = double.MaxValue;

            for (int i = 0; i < _units.Count; i++)
            {
                var u = _units[i];
                if (u.Hp <= 0) continue;
                if (u.Team == PlayerTeam) continue;

                double r = u.Stats.Radius;
                double dx = u.X - wx;
                double dy = u.Y - wy;
                double d2 = dx * dx + dy * dy;
                if (d2 <= r * r && d2 < bestD2)
                {
                    bestD2 = d2;
                    bestId = u.Id;
                }
            }

            return bestId;
        }

        int HitTestFriendlyId(double wx, double wy)
        {
            int bestId = 0;
            double bestD2 = double.MaxValue;

            for (int i = 0; i < _units.Count; i++)
            {
                var u = _units[i];
                if (u.Hp <= 0) continue;
                if (u.Team != PlayerTeam) continue;

                double r = u.Stats.Radius;
                double dx = u.X - wx;
                double dy = u.Y - wy;
                double d2 = dx * dx + dy * dy;
                if (d2 <= r * r && d2 < bestD2)
                {
                    bestD2 = d2;
                    bestId = u.Id;
                }
            }

            return bestId;
        }

        int HitTestWreckageId(double wx, double wy)
        {
            int bestId = 0;
            double bestD2 = double.MaxValue;

            for (int i = 0; i < _wrecks.Count; i++)
            {
                var w = _wrecks[i];
                double dx = w.X - wx;
                double dy = w.Y - wy;
                double d2 = dx * dx + dy * dy;
                double r = w.Radius;
                if (d2 <= r * r && d2 < bestD2)
                {
                    bestD2 = d2;
                    bestId = w.Id;
                }
            }

            return bestId;
        }


        void IssueAttackTargetCommand(int enemyId)
        {
            var target = FindUnitById(enemyId);
            if (target == null) return;
            if (target.Team == PlayerTeam) return;

            var selected = _units.Where(u => u.Selected && u.Team == PlayerTeam && !u.Stats.IsStructure).ToList();
            if (selected.Count == 0) return;

            for (int i = 0; i < selected.Count; i++)
            {
                ClearBuilderTasks(selected[i], true);
                selected[i].ClearAttackMove();
                selected[i].SetOrderTarget(enemyId);
                selected[i].AggroTargetId = enemyId;
                selected[i].AggroTimeLeft = 0;
            }

            InvalidateVisual();
        }

        void ClearBuilderTasks(Unit u, bool clearQueue)
        {
            u.BuildTargetId = 0;
            u.RepairTargetId = 0;
            u.AssistFactoryId = 0;
            if (clearQueue) u.BuildQueueIds.Clear();
        }

        void IssueAssistBuildCommand(int targetId)
        {
            var t = FindUnitById(targetId);
            if (t == null) return;
            if (!t.UnderConstruction) return;
            if (t.Team != PlayerTeam) return;

            var builders = _units.Where(u => u.Selected && u.Team == PlayerTeam && u.Stats.CanBuild).ToList();
            if (builders.Count == 0) return;

            bool shift = (Keyboard.Modifiers & ModifierKeys.Shift) != 0;

            for (int i = 0; i < builders.Count; i++)
            {
                var b = builders[i];
                b.ClearAttackMove();
                b.ClearOrderTarget();

                if (!shift)
                {
                    ClearBuilderTasks(b, true);
                    b.BuildTargetId = targetId;
                }
                else
                {
                    if (b.BuildTargetId == 0)
                        b.BuildTargetId = targetId;
                    else
                    {
                        int cur = (b.BuildTargetId != 0 || b.RepairTargetId != 0) ? 1 : 0;
                        if (cur + b.BuildQueueIds.Count < 10)
                            b.BuildQueueIds.Add(targetId);
                    }
                }

                b.SetMoveTarget(t.X, t.Y);
            }
        }

        void IssueRepairCommand(int targetId)
        {
            var t = FindUnitById(targetId);
            if (t == null) return;
            if (t.Team != PlayerTeam) return;
            if (t.UnderConstruction) return;
            if (t.Hp >= t.Stats.MaxHp * 0.999) return;

            var builders = _units.Where(u => u.Selected && u.Team == PlayerTeam && u.Stats.CanBuild).ToList();
            if (builders.Count == 0) return;

            bool shift = (Keyboard.Modifiers & ModifierKeys.Shift) != 0;

            for (int i = 0; i < builders.Count; i++)
            {
                var b = builders[i];
                b.ClearAttackMove();
                b.ClearOrderTarget();

                if (!shift)
                {
                    ClearBuilderTasks(b, true);
                    b.RepairTargetId = targetId;
                }
                else
                {
                    if (b.RepairTargetId == 0 && b.BuildTargetId == 0)
                        b.RepairTargetId = targetId;
                    else
                    {
                        int cur = (b.BuildTargetId != 0 || b.RepairTargetId != 0) ? 1 : 0;
                        if (cur + b.BuildQueueIds.Count < 10)
                            b.BuildQueueIds.Add(-targetId);
                    }
                }

                b.SetMoveTarget(t.X, t.Y);
            }
        }

        void IssueAssistFactoryCommand(int factoryId)
        {
            var f = FindUnitById(factoryId);
            if (f == null) return;
            if (f.Team != PlayerTeam) return;
            if (!f.Stats.IsFactory) return;
            if (f.UnderConstruction) return;

            var builders = _units.Where(u => u.Selected && u.Team == PlayerTeam && u.Stats.CanBuild).ToList();
            if (builders.Count == 0) return;

            for (int i = 0; i < builders.Count; i++)
            {
                var b = builders[i];
                b.ClearAttackMove();
                b.ClearOrderTarget();
                ClearBuilderTasks(b, true);
                b.AssistFactoryId = factoryId;
                b.SetMoveTarget(f.X, f.Y);
            }
        }

        bool HasSelectedMobiles()
        {
            for (int i = 0; i < _units.Count; i++)
            {
                var u = _units[i];
                if (!u.Selected) continue;
                if (u.Team != PlayerTeam) continue;
                if (u.Stats.IsStructure) continue;
                return true;
            }
            return false;
        }

        void IssueAttackMoveCommand(double wx, double wy)
        {
            var selected = _units.Where(u => u.Selected && u.Team == PlayerTeam && !u.Stats.IsStructure).ToList();
            if (selected.Count == 0) return;

            for (int i = 0; i < selected.Count; i++)
            {
                ClearBuilderTasks(selected[i], true);
                selected[i].ClearOrderTarget();
            }

            int n = selected.Count;
            int cols = (int)Math.Ceiling(Math.Sqrt(n));
            int rows = (int)Math.Ceiling(n / (double)cols);

            double spacing = 42;

            int idx = 0;
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    if (idx >= n) break;

                    double ox = (c - (cols - 1) * 0.5) * spacing;
                    double oy = (r - (rows - 1) * 0.5) * spacing;

                    var p = SnapToLand(wx + ox, wy + oy);
                    selected[idx].SetAttackMoveGoal(p.x, p.y);
                    idx++;
                }
            }
        }

        bool TrySetRallyPoint(double wx, double wy)
        {
            var selectedMobiles = _units.Any(u => u.Selected && u.Team == PlayerTeam && !u.Stats.IsStructure);
            if (selectedMobiles) return false;

            var facs = _units.Where(u => u.Selected && u.Team == PlayerTeam && u.Stats.IsFactory && !u.UnderConstruction && (u.Type == UnitType.LandFactoryT1 || u.Type == UnitType.AirFactoryT1)).ToList();
            if (facs.Count == 0) return false;

            for (int i = 0; i < facs.Count; i++)
            {
                var p = SnapToLand(wx, wy);
                facs[i].RallyX = p.x;
                facs[i].RallyY = p.y;
            }

            return true;
        }

        protected override void OnMouseUp(MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Middle && _panning)
            {
                _panning = false;
                ReleaseMouseCapture();
                e.Handled = true;
                return;
            }

            if (e.ChangedButton == MouseButton.Left && _selecting)
            {
                _selecting = false;
                ReleaseMouseCapture();

                double dx = _selectRect.Width;
                double dy = _selectRect.Height;

                if (dx >= 6 && dy >= 6)
                {
                    SelectUnitsInBox(_selectRect);
                }
                else
                {
                    var p = e.GetPosition(this);
                    SelectSingleAt(p.X, p.Y);
                }

                _selectRect = Rect.Empty;
                InvalidateVisual();
                e.Handled = true;
                return;
            }

            base.OnMouseUp(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            _mouse = e.GetPosition(this);

            if (_panning)
            {
                var p = _mouse;
                double dx = p.X - _panStart.X;
                double dy = p.Y - _panStart.Y;

                double oldX = _camX;
                double oldY = _camY;

                _camX = _panCamX - dx / _zoom;
                _camY = _panCamY - dy / _zoom;

                ClampCamera();

                if (Math.Abs(_camX - oldX) > 0.0001 || Math.Abs(_camY - oldY) > 0.0001)
                {
                    InvalidateVisual();
                    RaiseCameraChanged();
                }
                return;
            }

            if (_selecting)
            {
                _selectNow = _mouse;
                _selectRect = MakeRect(_selectStart, _selectNow);
                InvalidateVisual();
                return;
            }

            if (_buildMode)
            {
                UpdateGhostFromMouse();
                InvalidateVisual();
                return;
            }

            base.OnMouseMove(e);
        }

        void UpdateGhostFromMouse()
        {
            if (_map == null)
            {
                _ghostOk = false;
                return;
            }

            var (wx, wy) = ScreenToWorld(_mouse.X, _mouse.Y);

            int ts = _map.TileSize;

            int tx = (int)Math.Floor(wx / ts);
            int ty = (int)Math.Floor(wy / ts);

            if (tx < 0) tx = 0;
            if (ty < 0) ty = 0;
            if (tx >= _map.TilesX) tx = _map.TilesX - 1;
            if (ty >= _map.TilesY) ty = _map.TilesY - 1;

            double gx = tx * ts + ts * 0.5;
            double gy = ty * ts + ts * 0.5;

            if (_buildType == UnitType.MexT1 && _resourceSpots != null)
            {
                double sx, sy;
                if (_resourceSpots.TrySnapToSpot(wx, wy, _map.TileSize * 2.0, out sx, out sy))
                {
                    gx = sx;
                    gy = sy;
                }
            }

            _ghostX = gx;
            _ghostY = gy;

            _ghostOk = CanPlaceAt(gx, gy, _buildType);
        }

        bool CanPlaceAt(double x, double y, UnitType type)
        {
            return CanPlaceAtNoCost(x, y, type);
        }

        void TryPlaceBuilding()
        {
            if (!_ghostOk) return;

            var builders = _units.Where(u => u.Selected && u.Team == PlayerTeam && u.Stats.CanBuild).ToList();
            if (builders.Count == 0) return;

            bool shift = (Keyboard.Modifiers & ModifierKeys.Shift) != 0;
            double px = _ghostX;
            double py = _ghostY;

            if (_buildType == UnitType.MexT1)
            {
                if (_resourceSpots == null) return;
                double sx, sy;
                if (!_resourceSpots.CanPlaceMex(px, py, _units, _map.TileSize * 2.0, out sx, out sy))
                    return;
                px = sx;
                py = sy;
            }

            var b = AddUnit(_buildType, px, py, PlayerTeam);
            b.UnderConstruction = true;
            b.BuildProgress01 = 0.0;

            for (int i = 0; i < builders.Count; i++)
            {
                var bu = builders[i];
                bu.ClearAttackMove();
                bu.ClearOrderTarget();

                int cur = (bu.BuildTargetId != 0 || bu.RepairTargetId != 0) ? 1 : 0;
                if (shift)
                {
                    if (cur + bu.BuildQueueIds.Count >= 10) continue;
                }

                if (!shift)
                {
                    ClearBuilderTasks(bu, true);
                    bu.BuildTargetId = b.Id;
                }
                else
                {
                    if (bu.BuildTargetId == 0 && bu.RepairTargetId == 0)
                        bu.BuildTargetId = b.Id;
                    else
                        bu.BuildQueueIds.Add(b.Id);
                }

                bu.SetMoveTarget(b.X, b.Y);
            }

            EconomyChanged?.Invoke(new EconomySnapshot
            {
                MassStored = _massStored,
                MassNet = _massNet,
                EnergyStored = _energyStored,
                EnergyNet = _energyNet
            });

            InvalidateVisual();
        }

        protected override void OnMouseWheel(MouseWheelEventArgs e)
        {
            if (_map == null) return;

            double factor = e.Delta > 0 ? 1.12 : 1.0 / 1.12;
            double nz = _zoom * factor;
            nz = Clamp(nz, 0.004, 2.5);

            var p = e.GetPosition(this);
            var (wx, wy) = ScreenToWorld(p.X, p.Y);

            double oldZ = _zoom;
            double oldX = _camX;
            double oldY = _camY;

            _zoom = nz;

            var (sx2, sy2) = WorldToScreen(wx, wy);
            double dx = p.X - sx2;
            double dy = p.Y - sy2;

            _camX -= dx / _zoom;
            _camY -= dy / _zoom;

            ClampCamera();

            if (Math.Abs(_zoom - oldZ) > 0.0000001 || Math.Abs(_camX - oldX) > 0.0001 || Math.Abs(_camY - oldY) > 0.0001)
            {
                InvalidateVisual();
                RaiseCameraChanged();
            }

            if (_buildMode)
            {
                UpdateGhostFromMouse();
                InvalidateVisual();
            }

            base.OnMouseWheel(e);
        }

        void SelectSingleAt(double sx, double sy)
        {
            var (wx, wy) = ScreenToWorld(sx, sy);

            Unit best = null;
            double bestD2 = double.MaxValue;

            for (int i = 0; i < _units.Count; i++)
            {
                var u = _units[i];
                if (u.Team != PlayerTeam) continue;

                double r = Math.Max(10, u.Stats.Radius);
                double dx = u.X - wx;
                double dy = u.Y - wy;
                double d2 = dx * dx + dy * dy;
                if (d2 <= r * r && d2 < bestD2)
                {
                    best = u;
                    bestD2 = d2;
                }
            }

            for (int i = 0; i < _units.Count; i++)
                _units[i].Selected = false;

            if (best != null)
                best.Selected = true;

            UpdateSelectionSnapshot();
        }

        void SelectUnitsInBox(Rect screenRect)
        {
            for (int i = 0; i < _units.Count; i++)
                _units[i].Selected = false;

            for (int i = 0; i < _units.Count; i++)
            {
                var u = _units[i];
                if (u.Team != PlayerTeam) continue;

                double sx = (u.X - _camX) * _zoom;
                double sy = (u.Y - _camY) * _zoom;
                if (screenRect.Contains(sx, sy))
                    u.Selected = true;
            }

            UpdateSelectionSnapshot();
        }

        bool IssueReclaimCommand(int wreckId)
        {
            if (wreckId == 0) return false;

            var wreck = _wrecks.FirstOrDefault(w => w.Id == wreckId);
            if (wreck == null) return false;

            var selected = _units.Where(u => u.Selected && u.Team == PlayerTeam && u.Hp > 0).ToList();
            if (selected.Count == 0) return false;

            bool any = false;
            for (int i = 0; i < selected.Count; i++)
            {
                var u = selected[i];
                if (u.Stats.BuildPower <= 0) continue;

                _reclaimOrders[u.Id] = wreckId;

                u.ClearOrderTarget();
                u.ClearAttackMove();
                u.HasMoveTarget = true;
                u.TargetX = ClampWorldX(wreck.X);
                u.TargetY = ClampWorldY(wreck.Y);

                any = true;
            }

            return any;
        }

        void TickReclaim(double dt)
        {
            if (_reclaimOrders.Count == 0) return;

            var keys = _reclaimOrders.Keys.ToArray();
            for (int i = 0; i < keys.Length; i++)
            {
                int uid = keys[i];
                var u = FindUnitById(uid);
                if (u == null || u.Hp <= 0 || u.Team == 0)
                {
                    _reclaimOrders.Remove(uid);
                    continue;
                }

                if (u.Team != PlayerTeam)
                {
                    _reclaimOrders.Remove(uid);
                    continue;
                }

                if (u.Stats.BuildPower <= 0)
                {
                    _reclaimOrders.Remove(uid);
                    continue;
                }

                int wid = _reclaimOrders[uid];
                var w = _wrecks.FirstOrDefault(x => x.Id == wid);
                if (w == null || w.MassLeft <= 0)
                {
                    _reclaimOrders.Remove(uid);
                    continue;
                }

                double dx = w.X - u.X;
                double dy = w.Y - u.Y;
                double dist2 = dx * dx + dy * dy;
                double r = Math.Max(40, u.Stats.BuildRange);
                if (dist2 > r * r)
                {
                    if (!u.HasMoveTarget)
                    {
                        u.HasMoveTarget = true;
                        u.TargetX = ClampWorldX(w.X);
                        u.TargetY = ClampWorldY(w.Y);
                    }
                    continue;
                }

                double rate = Math.Max(1.0, u.Stats.BuildPower) * 2.5;
                double take = rate * dt;
                if (take > w.MassLeft) take = w.MassLeft;

                w.MassLeft -= take;
                _eco.AddMass(PlayerTeam, take);

                if (w.MassLeft <= 0)
                {
                    for (int k = _wrecks.Count - 1; k >= 0; k--)
                        if (_wrecks[k].Id == w.Id)
                            _wrecks.RemoveAt(k);

                    for (int k = 0; k < keys.Length; k++)
                        if (_reclaimOrders.ContainsKey(keys[k]) && _reclaimOrders[keys[k]] == w.Id)
                            _reclaimOrders.Remove(keys[k]);
                }
            }
        }

        void IssueMoveCommand(double wx, double wy)
        {
            var selected = _units.Where(u => u.Selected && u.Team == PlayerTeam && !u.Stats.IsStructure).ToList();
            if (selected.Count == 0) return;

            for (int i = 0; i < selected.Count; i++)
            {
                ClearBuilderTasks(selected[i], true);
                selected[i].ClearAttackMove();
                selected[i].ClearOrderTarget();
            }

            int n = selected.Count;
            int cols = (int)Math.Ceiling(Math.Sqrt(n));
            int rows = (int)Math.Ceiling(n / (double)cols);

            double spacing = 42;

            int idx = 0;
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    if (idx >= n) break;

                    double ox = (c - (cols - 1) * 0.5) * spacing;
                    double oy = (r - (rows - 1) * 0.5) * spacing;

                    var p = SnapToLand(wx + ox, wy + oy);
                    selected[idx].SetMoveTarget(p.x, p.y);
                    idx++;
                }
            }
        }

        void UpdateSelectionSnapshot()
        {
            var sel = _units.Where(u => u.Selected && u.Team == PlayerTeam).ToList();
            _selCount = sel.Count;

            if (_selCount == 0)
            {
                _selTitle = "Selected: none";
                _selHp = 1.0;
            }
            else if (_selCount == 1)
            {
                var u = sel[0];

                if (u.Stats.IsFactory)
                {
                    int q = u.Queue.Count + (u.IsProducing ? 1 : 0);
                    _selTitle = "Selected: " + u.Type.ToString() + "  T" + u.TechLevel.ToString() + "  Queue: " + q.ToString();
                    _selHp = u.IsUpgrading ? Clamp01(u.UpgradeProgress01) : (u.IsProducing ? Clamp01(u.ProduceProgress01) : 1.0);
                }
                else
                {
                    _selTitle = "Selected: " + u.Type.ToString();
                    _selHp = u.Hp <= 0 ? 0 : (u.Hp / u.Stats.MaxHp);
                    if (_selHp > 1) _selHp = 1;
                }
            }
            else
            {
                _selTitle = "Selected: group";
                double sum = 0;
                for (int i = 0; i < sel.Count; i++)
                {
                    var u = sel[i];
                    double hp01 = u.Hp <= 0 ? 0 : (u.Hp / u.Stats.MaxHp);
                    if (hp01 > 1) hp01 = 1;
                    sum += hp01;
                }
                _selHp = sum / sel.Count;
            }

            SelectionChanged?.Invoke(new SelectionSnapshot { Title = _selTitle, Count = _selCount, Hp01 = _selHp });
        }




        void EmitMinimapUnits()
        {
            if (_map == null) return;

            double worldW = _map.TilesX * _map.TileSize;
            double worldH = _map.TilesY * _map.TileSize;
            if (worldW <= 0 || worldH <= 0) return;

            var list = new List<MinimapUnitDot>(Math.Min(_units.Count, 512));

            for (int i = 0; i < _units.Count; i++)
            {
                var u = _units[i];
                if (u.Hp <= 0) continue;

                double nx = u.X / worldW;
                double ny = u.Y / worldH;

                if (nx < 0) nx = 0; else if (nx > 1) nx = 1;
                if (ny < 0) ny = 0; else if (ny > 1) ny = 1;

                list.Add(new MinimapUnitDot
                {
                    NX = nx,
                    NY = ny,
                    Team = u.Team,
                    IsStructure = u.Stats.IsStructure
                });
            }

            MinimapUnitsChanged?.Invoke(new MinimapUnitsSnapshot { Units = list });
        }

        void PushStatus(string text)
        {
            if (!string.IsNullOrWhiteSpace(text))
                StatusChanged?.Invoke(text);
        }

        bool TryGetGroupCenter(int group, out double x, out double y)
        {
            x = 0;
            y = 0;

            var ids = _groups.Get(group);
            if (ids.Count == 0) return false;

            double sx = 0;
            double sy = 0;
            int n = 0;

            for (int i = 0; i < ids.Count; i++)
            {
                var u = FindUnitById(ids[i]);
                if (u == null) continue;
                if (u.Hp <= 0) continue;

                sx += u.X;
                sy += u.Y;
                n++;
            }

            if (n <= 0) return false;

            x = sx / n;
            y = sy / n;
            return true;
        }

        static int GetDigitKey(Key k)
        {
            if (k >= Key.D1 && k <= Key.D9) return (int)(k - Key.D0);
            if (k >= Key.NumPad1 && k <= Key.NumPad9) return (int)(k - Key.NumPad0);
            return -1;
        }

        void ApplySelectionFromIds(List<int> ids, bool additive)
        {
            if (!additive)
            {
                for (int i = 0; i < _units.Count; i++)
                    _units[i].Selected = false;
            }

            for (int i = 0; i < ids.Count; i++)
            {
                int id = ids[i];
                var u = FindUnitById(id);
                if (u == null) continue;
                if (u.Team != PlayerTeam) continue;
                if (u.Hp <= 0) continue;
                u.Selected = true;
            }
        }

        static Rect MakeRect(Point a, Point b)
        {
            double x = Math.Min(a.X, b.X);
            double y = Math.Min(a.Y, b.Y);
            double w = Math.Abs(a.X - b.X);
            double h = Math.Abs(a.Y - b.Y);
            return new Rect(x, y, w, h);
        }

        void GenerateDecals(int seed, WorldMap map, List<Decal> decals)
        {
            var list = new List<BitmapSource>();

            void Add(string rel)
            {
                var img = _store.LoadFromContent(rel);
                if (img != null) list.Add(img);
            }

            Add("Assets/Decals/explosionFunnel.png");
            Add("Assets/Decals/crack.png");
            Add("Assets/Decals/samllStones.png");
            Add("Assets/Decals/ashes.png");
            Add("Assets/Decals/gravelSpot.png");
            Add("Assets/Decals/decalSpot.png");

            if (list.Count == 0) return;

            var rnd = new Random(seed);

            double worldW = map.TilesX * map.TileSize;
            double worldH = map.TilesY * map.TileSize;

            int count = 220;

            for (int i = 0; i < count; i++)
            {
                var img = list[rnd.Next(list.Count)];
                double x = rnd.NextDouble() * worldW;
                double y = rnd.NextDouble() * worldH;
                double sc = 0.45 + rnd.NextDouble() * 0.95;
                double op = 0.35 + rnd.NextDouble() * 0.45;
                decals.Add(new Decal { X = x, Y = y, Img = img, Scale = sc, Opacity = op });
            }
        }


        double ClampWorldX(double x)
        {
            double worldW = _map.TilesX * _map.TileSize;
            double b = _map.TileSize;
            return Clamp(x, b, worldW - b);
        }

        double ClampWorldY(double y)
        {
            double worldH = _map.TilesY * _map.TileSize;
            double b = _map.TileSize;
            return Clamp(y, b, worldH - b);
        }

        void ClampUnitToPlayable(Unit u)
        {
            double worldW = _map.TilesX * _map.TileSize;
            double worldH = _map.TilesY * _map.TileSize;
            double b = _map.TileSize;
            u.X = Clamp(u.X, b, worldW - b);
            u.Y = Clamp(u.Y, b, worldH - b);
        }

        bool IsWaterTile(int tx, int ty)
        {
            if (_map == null) return true;
            if (tx < 0 || ty < 0 || tx >= _map.TilesX || ty >= _map.TilesY) return true;
            byte t = _map.GetTile(tx, ty);
            return t == 0 || t == 1;
        }

        (double x, double y) SnapToLand(double wx, double wy)
        {
            int ts = _map.TileSize;
            int cx = (int)(wx / ts);
            int cy = (int)(wy / ts);

            if (!IsWaterTile(cx, cy))
                return (wx, wy);

            for (int r = 1; r < 25; r++)
            {
                for (int y = -r; y <= r; y++)
                {
                    for (int x = -r; x <= r; x++)
                    {
                        int nx = cx + x;
                        int ny = cy + y;
                        if (!IsWaterTile(nx, ny))
                            return ((nx + 0.5) * ts, (ny + 0.5) * ts);
                    }
                }
            }

            return (wx, wy);
        }

        void TickUnitMove(Unit u, double dt)
        {
            if (!u.HasMoveTarget) return;
            if (u.Stats.IsStructure) return;

            double dx = u.TargetX - u.X;
            double dy = u.TargetY - u.Y;
            double d2 = dx * dx + dy * dy;

            if (d2 < 4)
            {
                u.HasMoveTarget = false;
                return;
            }

            double len = Math.Sqrt(d2);
            dx /= len;
            dy /= len;
            double stepBase = u.Stats.MoveSpeed * dt * 2.0;

            int ts = _map.TileSize;
            double worldW = _map.TilesX * ts;
            double worldH = _map.TilesY * ts;

            double border = ts * 1.0;
            double minX = border;
            double minY = border;
            double maxX = worldW - border;
            double maxY = worldH - border;

            if (u.TargetX < minX) u.TargetX = minX;
            if (u.TargetY < minY) u.TargetY = minY;
            if (u.TargetX > maxX) u.TargetX = maxX;
            if (u.TargetY > maxY) u.TargetY = maxY;

            int tgtTx = (int)(u.TargetX / ts);
            int tgtTy = (int)(u.TargetY / ts);
            if (IsWaterTile(tgtTx, tgtTy))
            {
                var snapped = SnapToLand(u.TargetX, u.TargetY);
                u.TargetX = snapped.x;
                u.TargetY = snapped.y;

                dx = u.TargetX - u.X;
                dy = u.TargetY - u.Y;
                d2 = dx * dx + dy * dy;
                if (d2 < 4)
                {
                    u.HasMoveTarget = false;
                    return;
                }

                len = System.Math.Sqrt(d2);
                dx /= len;
                dy /= len;
            }

            bool moved = false;

            for (int pass = 0; pass < 3 && !moved; pass++)
            {
                double step = stepBase * (pass == 0 ? 1.0 : (pass == 1 ? 0.5 : 0.25));

                double nx = u.X + dx * step;
                double ny = u.Y + dy * step;

                int tx = (int)(nx / ts);
                int ty = (int)(ny / ts);

                if (!IsWaterTile(tx, ty))
                {
                    u.X = nx;
                    u.Y = ny;
                    moved = true;
                    break;
                }

                double tryX = u.X + dx * step;
                if (!IsWaterTile((int)(tryX / ts), (int)(u.Y / ts)))
                {
                    u.X = tryX;
                    moved = true;
                    break;
                }

                double tryY = u.Y + dy * step;
                if (!IsWaterTile((int)(u.X / ts), (int)(tryY / ts)))
                {
                    u.Y = tryY;
                    moved = true;
                    break;
                }

                double baseAng = System.Math.Atan2(dy, dx);
                double angStep = 0.30;
                for (int i = 1; i <= 12; i++)
                {
                    double a = angStep * i;

                    double ax = System.Math.Cos(baseAng + a);
                    double ay = System.Math.Sin(baseAng + a);
                    nx = u.X + ax * step;
                    ny = u.Y + ay * step;
                    if (!IsWaterTile((int)(nx / ts), (int)(ny / ts)))
                    {
                        u.X = nx;
                        u.Y = ny;
                        moved = true;
                        break;
                    }

                    ax = System.Math.Cos(baseAng - a);
                    ay = System.Math.Sin(baseAng - a);
                    nx = u.X + ax * step;
                    ny = u.Y + ay * step;
                    if (!IsWaterTile((int)(nx / ts), (int)(ny / ts)))
                    {
                        u.X = nx;
                        u.Y = ny;
                        moved = true;
                        break;
                    }
                }
            }

            if (!moved)
            {
                if (u.X < minX) u.X = minX;
                else if (u.X > maxX) u.X = maxX;

                if (u.Y < minY) u.Y = minY;
                else if (u.Y > maxY) u.Y = maxY;
            }

        }

        static double Clamp(double v, double a, double b) => v < a ? a : (v > b ? b : v);
        static double Clamp01(double v) => v < 0 ? 0 : (v > 1 ? 1 : v);
    }
}