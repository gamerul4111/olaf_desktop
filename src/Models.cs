namespace PisicaDesktop
{
    internal enum CatCoat
    {
        Olaf = 0,
        Tabby = 1,
        Tuxedo = 2,
        BritishGrey = 3
    }

    internal enum CatState
    {
        Walk,
        ChaseMouse,
        JumpToCursor,
        PawBat,
        Stand,
        Sit,
        Loaf,
        Lounge,
        Sleep,
        Groom,
        Happy,
        Startled,
        Dragged,
        Falling
    }

    internal enum ParticleKind
    {
        Heart,
        Zzz,
        Exclaim
    }

    internal struct Particle
    {
        public bool Active;
        public ParticleKind Kind;
        public float X;
        public float Y;
        public float Vy;
        public float Phase;
        public int Life;
        public int MaxLife;
    }
}
