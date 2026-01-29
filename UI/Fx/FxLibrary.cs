using System;
using System.Windows.Media.Imaging;

namespace SupremeCommander2D.UI.Fx
{
    public sealed class FxLibrary
    {
        readonly Func<string, BitmapSource> _load;

        public BitmapSource ExplosionSmall;
        public BitmapSource ExplosionBig;
        public BitmapSource ShotFlash;
        public BitmapSource Smoke;
        public BitmapSource Tracer;

        public FxLibrary(Func<string, BitmapSource> loader)
        {
            _load = loader;
            Reload();
        }

        public void Reload()
        {
            ExplosionSmall = _load("Assets/Images/explosion.png");
            ExplosionBig = _load("Assets/Images/explosion1.png");
            ShotFlash = _load("Assets/Images/shotFlash.png");
            Smoke = _load("Assets/Images/smoke.png");
            Tracer = _load("Assets/Images/tracer.png");
        }
    }
}
