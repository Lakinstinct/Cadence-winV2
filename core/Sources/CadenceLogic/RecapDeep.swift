import Foundation

public struct RecapDeep: Sendable, Equatable, Identifiable {
    public let name: String
    public let bg: ColorToken
    public let ink: ColorToken

    public var id: String { name }

    init(_ name: String, bg: String, ink: String) {
        self.name = name
        self.bg = ColorToken(name: "deep-\(name)", role: "Recap frame", light: bg, dark: bg)
        self.ink = ColorToken(name: "deep-\(name)-ink", role: "Recap frame text", light: ink, dark: ink)
    }

    public static func == (a: RecapDeep, b: RecapDeep) -> Bool { a.name == b.name }

    /// Night grounds take the dark control appearance, so a date field on them reads light on dark.
    public var isNight: Bool { ink.light == "#FFFFFF" }
}

public enum CadenceDeep {
    public static let butter = RecapDeep("butter", bg: "#FFC53D", ink: "#1B1500")
    public static let blue = RecapDeep("blue", bg: "#0F2A78", ink: "#FFFFFF")
    public static let mint = RecapDeep("mint", bg: "#06402E", ink: "#FFFFFF")
    public static let rose = RecapDeep("rose", bg: "#A8124A", ink: "#FFFFFF")
    public static let lilac = RecapDeep("lilac", bg: "#2A1670", ink: "#FFFFFF")

    public static let all = [butter, blue, mint, rose, lilac]
}

/// The layout numbers the recap's figures use. The rest of the Mac `RecapTokens` is type and motion, which stay in the view.
public enum RecapTokens {
    /// A tile is never larger than this, so a frame with a few tiles keeps them small.
    public static let tileMax: CGFloat = 56
    /// The tile grid is never wider than this.
    public static let gridWidth: CGFloat = 400
    /// A frame with more tiles than this draws none, rather than a picture that is not the number.
    public static let maxTiles = 144
    public static let maxColumns = 12
    /// A frame shows this many delivered titles; the copy carries them all.
    public static let shownTitles = 6
}
