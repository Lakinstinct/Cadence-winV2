import CadenceCore
import Foundation


/// The six sounds. The raw value is the file name in the app's Sounds folder, and the name in the spec table.
public enum CadenceSound: String, CaseIterable, Sendable {
    case dayStart = "day.start"
    case captureSaved = "capture.saved"
    case planCommitted = "plan.committed"
    case ringClosed = "ring.closed"
    case streakMilestone = "streak.milestone"
    case agentLogged = "agent.logged"
}

/// What the person chose. The level is the `sounds` key of config.json; `agentLogged` is the separate switch for
/// the sound of an agent logging work, off until asked.
public struct SoundSettings: Sendable, Equatable {
    public var level: Config.Sounds
    public var agentLogged: Bool

    public init(level: Config.Sounds = .subtle, agentLogged: Bool = false) {
        self.level = level
        self.agentLogged = agentLogged
    }
}

/// Which sounds play at which level, as pure logic.
public enum SoundPolicy {
    /// The files are normalised near -18 LUFS, so Full plays them as they are and Subtle plays them 9 dB under.
    public static let subtleVolume: Float = 0.35
    public static let fullVolume: Float = 1.0

    /// The volume to play `sound` at, or nil when it stays silent.
    public static func volume(for sound: CadenceSound, settings: SoundSettings) -> Float? {
        if sound == .agentLogged && !settings.agentLogged { return nil }
        switch settings.level {
        case .off: return nil
        case .subtle: return subtleVolume
        case .full: return fullVolume
        }
    }
}
