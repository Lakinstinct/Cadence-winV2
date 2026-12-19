import Foundation

// The numbers of Tempo, the water-glass character, that the day story and the recap use. Colours and drawing stay with the view.
public enum CadenceTempoTokens {

    // MARK: Motion

    public enum Motion {
        /// A pose with no period of its own beats this slowly, in milliseconds.
        public static let defaultPeriod = 800
        /// The water rocks this many degrees at the top of a slosh.
        public static let sloshChoppy: Double = 14
        public static let sloshCalm: Double = 6
        public static let sloshWave: Double = 12
        /// Bubbles: each rises for 1.6 s, six times over, only on lively days and only while water is above this.
        public static let bubbleRise: TimeInterval = 1.6
        public static let bubbleRises = 6
        public static let bubbleLevel: Double = 0.15
        public static let bubbleOpacity: Double = 0.85
        /// A foot lifts this far on its step; a hop lifts the whole body this far; a rock turns this many degrees.
        public static let step: CGFloat = 3
        public static let hop: CGFloat = 7
        public static let rock: Double = 4
    }

    // MARK: Composition

    /// How the day adapts the walking poses (docs/SPEC.md section 5.3). Periods are milliseconds per beat.
    public enum Pace {
        /// Above usual: 480 ms, 30 ms quicker per item over, never quicker than 340.
        public static let briskBase = 480
        public static let briskStep = 30
        public static let briskFloor = 340
        /// Below usual: 1,100 ms, 80 ms slower per item under, never slower than 1,600.
        public static let slowBase = 1100
        public static let slowStep = 80
        public static let slowCeiling = 1600
        /// In rhythm: 650 ms at noon, 10 ms slower for each hour after it.
        public static let rhythmBase = 650
        public static let rhythmNoon = 12
        public static let rhythmStep = 10
        /// One bubble per item above usual, at most this many.
        public static let bubbleCap = 3
    }

    /// The morning stretch gives way to "ponder" at this hour.
    public static let ponderHour = 11
    /// A quieter day carries a lantern from this hour.
    public static let lanternHour = 18
}


enum CadenceMotion {
    /// Tempo plays its one gesture for this many beats when a surface opens or the state changes, then holds.
    static let tempoBeats = 8
}

enum CadenceSpace {
    static let s8: CGFloat = 8
}

enum TempoGeometry {
    /// The bubbles: x, radius, and delay in seconds. A lively day shows the first one to three.
    static let bubbles: [(x: CGFloat, radius: CGFloat, delay: TimeInterval)] = [(40, 2.2, 0), (58, 1.6, 0.42), (64, 2.6, 0.9)]
}
