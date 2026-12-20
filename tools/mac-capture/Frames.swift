// Frame-by-frame capture for the animations that take a time parameter (docs/SPEC.md sections 4.1 and 5.7).
//
// Dropped into the macOS app's own snapshot target by the capture workflow, so it draws through the same renderer as the
// reference stills. It writes PNGs to $CADENCE_FRAMES_DIR and never compares anything: a filmstrip is new evidence, not a
// regression test. The mark and Tempo are drawn from a time value, so their motion is captured exactly; motion that a
// SwiftUI view drives from its own state (a sheet's sweep, a tile stagger, a panel opening) cannot be drawn this way and
// needs the screen recorder, which probe-gui.sh tests separately.
import AppKit
import CadenceCore
import SwiftUI
import Testing

@testable import CadenceUI

extension Snapshots {
    @Suite("frames") struct Frames {
        /// Where the filmstrips go. Without it the suite does nothing, so a normal `swift test` stays cheap.
        static let directory = ProcessInfo.processInfo.environment["CADENCE_FRAMES_DIR"].map {
            URL(fileURLWithPath: $0, isDirectory: true)
        }

        /// A strip of `count` frames across a duration, as fractions of it.
        static func fractions(_ count: Int) -> [Double] {
            (0...count).map { Double($0) / Double(count) }
        }

        static func write(_ bitmap: SnapshotBitmap, to url: URL) throws {
            try FileManager.default.createDirectory(at: url.deletingLastPathComponent(), withIntermediateDirectories: true)
            guard let data = bitmap.png() else { throw CocoaError(.fileWriteUnknown) }
            try data.write(to: url)
        }

        /// The mark rising after a tick: from a level to the next, 300 ms, eased.
        @MainActor @Test func markRise() throws {
            guard let directory = Self.directory else { return }
            for specimen in MarkSpecimen.all where specimen.form.water != nil {
                let target = specimen.form.water?.level ?? 0
                let from = max(0, target - 0.35)
                for step in Self.fractions(10) {
                    var form = specimen.form
                    form.water?.level = from + (target - from) * CadenceMotion.easeProgress(step)
                    let motion = MarkMotion(riseFrom: from, rise: step)
                    try Self.drawMark(form, motion: motion, name: "mark-rise/\(Snapshot.slug(specimen.name))-\(Int(step * 100))", directory: directory)
                }
            }
        }

        /// The seal: the water closing into a disc over 600 ms.
        @MainActor @Test func markSeal() throws {
            guard let directory = Self.directory else { return }
            let form = MarkForm(state: .sealed, level: 1, allResolved: true, discreet: false)
            for step in Self.fractions(10) {
                try Self.drawMark(form, motion: MarkMotion(seal: step), name: "mark-seal/\(Int(step * 100))", directory: directory)
            }
        }

        /// Attention breathing three times over 1.6 s each, then holding.
        @MainActor @Test func markBreath() throws {
            guard let directory = Self.directory else { return }
            let form = MarkForm(state: .wrapUpDue, level: 0.6, allResolved: false, discreet: false)
            for step in Self.fractions(12) {
                try Self.drawMark(form, motion: MarkMotion(breath: step), name: "mark-breath/\(Int(step * 100))", directory: directory)
            }
        }

        /// The crossfade between two states, 450 ms, eased.
        @MainActor @Test func markCrossfade() throws {
            guard let directory = Self.directory else { return }
            let from = MarkForm(state: .inRhythm, level: 0.6, allResolved: false, discreet: false)
            let to = MarkForm(state: .sealed, level: 1, allResolved: true, discreet: false)
            for step in Self.fractions(10) {
                let t = CadenceMotion.easeProgress(step)
                var blended = step < 0.5 ? from : to
                blended.water?.level = (from.water?.level ?? 0) * (1 - t) + (to.water?.level ?? 1) * t
                blended.water?.softness = 1 - t
                try Self.drawMark(blended, motion: MarkMotion(seal: t), name: "mark-crossfade/\(Int(step * 100))", directory: directory)
            }
        }

        /// Tempo's gesture, one frame per quarter beat across 8 beats, for every pose.
        @MainActor @Test func tempoGestures() throws {
            guard let directory = Self.directory else { return }
            for pose in TempoPose.all {
                for beat in stride(from: 0.0, through: 8.0, by: 0.25) {
                    // The pinned commit's period is whole milliseconds per beat, and TempoSpec takes no `moves` flag:
                    // the pose alone decides how it moves.
                    let spec = TempoSpec(pose: pose.name)
                    let elapsed = beat * (Double(spec.period) / 1000)
                    let view = TempoCanvas(spec: spec, elapsed: elapsed)
                        .frame(width: 96, height: TempoView.height(forWidth: 96))
                    for theme in SnapshotTheme.allCases {
                        guard let bitmap = Snapshot.render(
                            view, theme: theme, scales: [.one], path: .imageRenderer, margin: CadenceSpace.s24)[.one]
                        else { continue }
                        let name = "tempo/\(Snapshot.slug(pose.name.rawValue, camelCase: true))-beat\(String(format: "%05.2f", beat))-\(theme.rawValue)"
                        try Self.write(bitmap, to: directory.appendingPathComponent("\(name).png"))
                    }
                }
            }
        }

        @MainActor
        static func drawMark(_ form: MarkForm, motion: MarkMotion, name: String, directory: URL) throws {
            for theme in SnapshotTheme.allCases {
                let bar = MarkBar(appearance: NSAppearance(named: theme == .dark ? .darkAqua : .aqua)!, increaseContrast: false)
                let image = Image(nsImage: MarkRenderer.image(form, bar: bar, motion: motion))
                    .frame(width: CadenceMarkTokens.side + CadenceSpace.s16, height: CadenceMarkTokens.side + CadenceSpace.s8)
                    .background(Color(nsColor: ColorToken.resolve(bar.palette.reference)))
                guard let bitmap = Snapshot.render(
                    image, theme: theme, scales: [.two], path: .imageRenderer, margin: 0)[.two]
                else { continue }
                try write(bitmap, to: directory.appendingPathComponent("\(name)-\(theme.rawValue).png"))
            }
        }
    }
}
