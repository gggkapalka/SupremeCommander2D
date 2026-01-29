using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace SupremeCommander2D.UI.Fx
{
    public sealed class FxManager
    {
        readonly List<FxSprite> _fx = new List<FxSprite>(256);
        readonly FxLibrary _lib;

        double _shakeT;
        double _shakeAmp;
        double _shakeSeed;

        public FxManager(Func<string, BitmapSource> loader)
        {
            _lib = new FxLibrary(loader);
        }

        public void Tick(double dt)
        {
            if (_fx.Count > 0)
            {
                for (int i = _fx.Count - 1; i >= 0; i--)
                {
                    var f = _fx[i];
                    f.Age += dt;
                    if (f.Age >= f.Life)
                    {
                        _fx.RemoveAt(i);
                        continue;
                    }

                    double p = f.Age / f.Life;
                    if (p < 0) p = 0;
                    if (p > 1) p = 1;

                    if (f.Img == _lib.Smoke)
                    {
                        f.Scale *= 1.0 + dt * 0.45;
                        f.Opacity = 0.55 * (1.0 - p);
                    }
                    else if (f.Img == _lib.Tracer)
                    {
                        f.Opacity = 0.95 * (1.0 - p);
                    }
                    else
                    {
                        f.Opacity = 1.0 - p;
                    }
                }
            }

            if (_shakeT > 0)
            {
                _shakeT -= dt;
                if (_shakeT < 0) _shakeT = 0;
            }
        }

        public (double SX, double SY) GetShake()
        {
            if (_shakeT <= 0 || _shakeAmp <= 0) return (0, 0);

            _shakeSeed += 0.37;
            double a = _shakeAmp * (_shakeT);
            double sx = Math.Sin(_shakeSeed * 12.3) * a;
            double sy = Math.Cos(_shakeSeed * 9.7) * a;
            return (sx, sy);
        }

        public void OnShot(double ax, double ay, double tx, double ty, double damage, bool targetIsStructure, bool targetIsAcu)
        {
            AddFlash(ax, ay, damage);
            AddTracer(ax, ay, tx, ty);
            AddImpact(tx, ty, damage, targetIsStructure, targetIsAcu);
        }

        public void OnDeath(double x, double y, bool isStructure, bool isAcu)
        {
            if (isAcu || isStructure) AddExplosionBig(x, y);
            else AddExplosionSmall(x, y);

            AddSmoke(x, y);

            if (isAcu) AddShake(14, 0.35);
            else if (isStructure) AddShake(9, 0.22);
            else AddShake(4, 0.12);
        }

        void AddShake(double amp, double time)
        {
            if (amp > _shakeAmp) _shakeAmp = amp;
            if (time > _shakeT) _shakeT = time;
        }

        void AddFlash(double x, double y, double damage)
        {
            if (_lib.ShotFlash == null) return;

            double sc = 0.7 + Math.Min(1.2, damage / 60.0) * 0.55;
            _fx.Add(new FxSprite
            {
                Img = _lib.ShotFlash,
                X = x,
                Y = y,
                Scale = sc,
                Opacity = 1.0,
                Life = 0.05,
                Age = 0
            });
        }

        void AddTracer(double ax, double ay, double tx, double ty)
        {
            if (_lib.Tracer == null) return;

            double mx = (ax + tx) * 0.5;
            double my = (ay + ty) * 0.5;

            _fx.Add(new FxSprite
            {
                Img = _lib.Tracer,
                X = mx,
                Y = my,
                Scale = 1.0,
                Opacity = 1.0,
                Life = 0.10,
                Age = 0
            });
        }

        void AddImpact(double x, double y, double damage, bool structure, bool acu)
        {
            if (acu || structure)
            {
                AddExplosionSmall(x, y);
                if (damage >= 45) AddSmoke(x, y);
                if (acu && damage >= 45) AddShake(7, 0.14);
            }
            else
            {
                if (damage >= 20) AddExplosionSmall(x, y);
            }
        }

        void AddExplosionSmall(double x, double y)
        {
            if (_lib.ExplosionSmall == null) return;
            _fx.Add(new FxSprite
            {
                Img = _lib.ExplosionSmall,
                X = x,
                Y = y,
                Scale = 0.9,
                Opacity = 1.0,
                Life = 0.18,
                Age = 0
            });
        }

        void AddExplosionBig(double x, double y)
        {
            if (_lib.ExplosionBig == null) return;
            _fx.Add(new FxSprite
            {
                Img = _lib.ExplosionBig,
                X = x,
                Y = y,
                Scale = 1.25,
                Opacity = 1.0,
                Life = 0.28,
                Age = 0
            });
        }

        void AddSmoke(double x, double y)
        {
            if (_lib.Smoke == null) return;
            _fx.Add(new FxSprite
            {
                Img = _lib.Smoke,
                X = x,
                Y = y,
                Scale = 0.9,
                Opacity = 0.55,
                Life = 1.1,
                Age = 0
            });
        }

        public void Draw(DrawingContext dc, double camX, double camY, double zoom)
        {
            if (_fx.Count == 0) return;

            for (int i = 0; i < _fx.Count; i++)
            {
                var f = _fx[i];
                var img = f.Img;
                if (img == null) continue;

                double sx = (f.X - camX) * zoom;
                double sy = (f.Y - camY) * zoom;

                double w = img.PixelWidth * f.Scale * zoom;
                double h = img.PixelHeight * f.Scale * zoom;

                if (w < 1 || h < 1) continue;

                dc.PushOpacity(f.Opacity);
                dc.DrawImage(img, new Rect(sx - w * 0.5, sy - h * 0.5, w, h));
                dc.Pop();
            }
        }
    }
}
