using Cadence.DesignSystem.Colour;

namespace Cadence.DesignSystem.Tempo;

/// <summary>
/// Tempo's tokens (the Mac's <c>Tempo/CadenceTempoTokens.swift</c>, docs/SPEC.md sections 5.3 and 5.7): the colours, the
/// geometry in the prototype's own viewBox units, the sizes, the motion and the pace rules.
///
/// Tempo is the same in both themes - it is an illustration, not a surface - so nothing here is a <c>ColorToken</c> with a
/// light and a dark value. The numbers are the prototype's, carried across unchanged; a pose is drawn from them and the
/// result is compared against the Mac's own reference images.
/// </summary>
public static class CadenceTempoTokens
{
    // ---- Colour ----------------------------------------------------------------------------------------------------

    /// <summary>Limbs and water, light tone.</summary>
    public static readonly Rgba Coral = Rgba.FromHex("#FF7A45");
    /// <summary>Limbs, shade tone. Two flat tones carry the volume; there are no outlines.</summary>
    public static readonly Rgba Shade = Rgba.FromHex("#E2592B");
    /// <summary>Face, metre marks, the glass edge and dark prop details.</summary>
    public static readonly Rgba Ink = Rgba.FromHex("#2A1710");
    /// <summary>Sun badge, bell, lock and other warm accents.</summary>
    public static readonly Rgba Sun = Rgba.FromHex("#F5A524");
    /// <summary>The glass itself, slightly see-through.</summary>
    public static readonly Rgba Glass = Rgba.FromHex("#FFFFFF").WithAlpha(0.86);
    /// <summary>The inner rim, the highlight and its glint.</summary>
    public static readonly Rgba Highlight = Rgba.FromHex("#FFFFFF");
    /// <summary>The three metre marks on the left of the glass.</summary>
    public static readonly Rgba Metre = Ink.WithAlpha(0.22);
    /// <summary>The faint outer edge of the glass.</summary>
    public static readonly Rgba GlassEdge = Ink.WithAlpha(0.2);
    /// <summary>The lit line along the water's surface.</summary>
    public static readonly Rgba WaterSurface = Rgba.FromHex("#FFAF85");
    public static readonly Rgba Blush = Rgba.FromHex("#FF5F6D");
    public static readonly Rgba Tongue = Rgba.FromHex("#FF8C9A");
    public static readonly Rgba Shadow = Rgba.FromHex("#000000").WithAlpha(0.14);
    public static readonly Rgba BadgeShadow = Rgba.FromHex("#000000").WithAlpha(0.1);
    public static readonly Rgba Alarm = Rgba.FromHex("#D93B30");

    /// <summary>Prop colours, flat, named for what they are.</summary>
    public static class Prop
    {
        public static readonly Rgba Wood = Rgba.FromHex("#8B5A2B");
        public static readonly Rgba Board = Rgba.FromHex("#B07A47");
        public static readonly Rgba Clip = Rgba.FromHex("#7A7A86");
        public static readonly Rgba Rule = Rgba.FromHex("#C9C6D2");
        public static readonly Rgba Blue = Rgba.FromHex("#5B93FF");
        public static readonly Rgba BlueShade = Rgba.FromHex("#3E76E0");
        public static readonly Rgba Green = Rgba.FromHex("#22C98A");
        public static readonly Rgba Handle = Rgba.FromHex("#5A4A3F");
        public static readonly Rgba Lens = Rgba.FromHex("#CFE8FF");
        public static readonly Rgba SandGlass = Rgba.FromHex("#E6F1FF");
        public static readonly Rgba Red = Rgba.FromHex("#E5484D");
        public static readonly Rgba Yellow = Rgba.FromHex("#FFD95A");
        public static readonly Rgba Ice = Rgba.FromHex("#BDEBFF");
        public static readonly Rgba Juice = Rgba.FromHex("#FF9F43");
        public static readonly Rgba Pink = Rgba.FromHex("#FF5FA2");
        public static readonly Rgba Lamp = Rgba.FromHex("#FFC53D");
        public static readonly Rgba Metal = Rgba.FromHex("#9A9AA6");
        public static readonly Rgba Parchment = Rgba.FromHex("#E8E4D6");
        public static readonly Rgba Screen = Rgba.FromHex("#2A2A33");
        public static readonly Rgba Cardboard = Rgba.FromHex("#C8914F");
        public static readonly Rgba CardboardShade = Rgba.FromHex("#A9743A");
        public static readonly Rgba CardboardLight = Rgba.FromHex("#D9A262");
        public static readonly Rgba Tape = Rgba.FromHex("#F1D9B5");
        public static readonly Rgba Quilt = Rgba.FromHex("#8FB8FF");
    }

    /// <summary>The app icon's soft tile: a 160 degree gradient, corners at 24% of the side.</summary>
    public static class Tile
    {
        public static readonly Rgba Top = Rgba.FromHex("#FFE9DB");
        public static readonly Rgba Bottom = Rgba.FromHex("#FFC9AE");
        public const double Angle = 160;
        public const double CornerFraction = 0.24;
    }

    // ---- Geometry, in the prototype's viewBox units ----------------------------------------------------------------

    /// <summary>The drawing's box: x from 0, y from -12, 100 wide and 124 tall.</summary>
    public const double ViewBoxX = 0;
    public const double ViewBoxY = -12;
    public const double ViewBoxWidth = 100;
    public const double ViewBoxHeight = 124;

    /// <summary>The drawing may reach this far past its box on any side, as the prototype's SVG overflows visibly.</summary>
    public const double Overflow = 24;

    public const double GlassCenterX = 50;
    public const double GlassCenterY = 58;
    public const double GlassRadius = 36;
    /// <summary>The water's clip, inside the rim.</summary>
    public const double WaterRadius = 32.5;
    public const double ShoulderOffset = 33.5;
    public const double ShoulderY = 66;
    public const double UpperArm = 10.5;
    public const double Forearm = 9.5;
    /// <summary>Where the face sits: eye line, and the eyes 22 apart.</summary>
    public const double EyeLine = 54;
    /// <summary>Badges sit on a white disc at the top right.</summary>
    public const double BadgeCenterX = 83;
    public const double BadgeCenterY = 21;
    /// <summary>Body moves and tilt turn around the feet.</summary>
    public const double GroundPivotX = 50;
    public const double GroundPivotY = 100;

    // ---- Size, in points (the drawing's width; its height is 1.24 times that) --------------------------------------

    public static class Size
    {
        public const double Panel = 44;
        public const double Hero = 150;
        public const double Smallest = 72;
        public const double Largest = 190;
        public const double Sheet = 96;

        /// <summary>The height a drawing of this width takes, from the view box's own proportion.</summary>
        public static double HeightFor(double width) => width * (ViewBoxHeight / ViewBoxWidth);
    }

    // ---- Motion ----------------------------------------------------------------------------------------------------

    public static class Motion
    {
        /// <summary>A pose with no period of its own beats this slowly, in milliseconds.</summary>
        public const int DefaultPeriod = 800;
        /// <summary>The water rocks this many degrees at the top of a slosh.</summary>
        public const double SloshChoppy = 14;
        public const double SloshCalm = 6;
        public const double SloshWave = 12;
        /// <summary>Bubbles: each rises for 1.6 s, six times over, only on lively days and only while water is above this.</summary>
        public const double BubbleRiseMilliseconds = 1600;
        public const int BubbleRises = 6;
        public const double BubbleLevel = 0.15;
        public const double BubbleOpacity = 0.85;
        /// <summary>A foot lifts this far on its step; a hop lifts the whole body this far; a rock turns this many degrees.</summary>
        public const double Step = 3;
        public const double Hop = 7;
        public const double Rock = 4;
        public const double BreatheWidth = 1.025;
        public const double BreatheHeight = 0.975;
    }

    // ---- Composition -----------------------------------------------------------------------------------------------

    /// <summary>How the day adapts the walking poses (docs/SPEC.md section 5.3). Periods are milliseconds per beat.</summary>
    public static class Pace
    {
        /// <summary>Above usual: 480 ms, 30 ms quicker per item over, never quicker than 340.</summary>
        public const int BriskBase = 480;
        public const int BriskStep = 30;
        public const int BriskFloor = 340;
        /// <summary>Below usual: 1,100 ms, 80 ms slower per item under, never slower than 1,600.</summary>
        public const int SlowBase = 1100;
        public const int SlowStep = 80;
        public const int SlowCeiling = 1600;
        /// <summary>In rhythm: 650 ms at noon, 10 ms slower for each hour after it.</summary>
        public const int RhythmBase = 650;
        public const int RhythmNoon = 12;
        public const int RhythmStep = 10;
        /// <summary>One bubble per item above usual, at most this many.</summary>
        public const int BubbleCap = 3;
    }

    /// <summary>The morning stretch gives way to "ponder" at this hour.</summary>
    public const int PonderHour = 11;
    /// <summary>A quieter day carries a lantern from this hour.</summary>
    public const int LanternHour = 18;
}
