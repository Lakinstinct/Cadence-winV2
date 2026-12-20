// Ported from Sources/CadenceUI/Charts/CountTiles.swift: the figures only. A few small counts, each in its own tile with
// its words. A count that is unknown gets no tile, so no empty box ever stands for a target or a zero.
import CadenceCore
import Foundation

public struct CountTileFigures: ChartFigures {
    public struct Tile: Sendable, Equatable {
        /// What the tile prints: "19", or "2 of 4".
        public var value: String
        public var label: String
        public var family: Family

        public init(value: String, label: String, family: Family) {
            self.value = value
            self.label = label
            self.family = family
        }
    }

    public var tiles: [Tile]

    /// The tiles whose value is known. Pass nil for a count that is unknown and its tile is left out.
    public init(_ tiles: [Tile?]) {
        self.tiles = tiles.compactMap { $0 }
    }

    public var summary: String {
        guard !tiles.isEmpty else { return String(localized: "No counts recorded.") }
        return tiles.map { "\($0.label): \($0.value)" }.joined(separator: ". ") + "."
    }

    public var table: ChartTable {
        ChartTable(columns: [String(localized: "Count"), String(localized: "Value")], rows: tiles.map { [$0.label, $0.value] })
    }
}
