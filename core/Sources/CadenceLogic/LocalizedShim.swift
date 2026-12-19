import Foundation

#if !canImport(Darwin)
// swift-corelibs Foundation has no `String(localized:)`. The port has one language (English, docs/SPEC.md), so the key is the
// text: this keeps every call site as it is on the Mac and returns the interpolated string.
public struct LocalizedKey: ExpressibleByStringInterpolation, Sendable {
    public let text: String

    public init(stringLiteral value: String) { text = value }

    public init(stringInterpolation: Interpolation) { text = stringInterpolation.text }

    public struct Interpolation: StringInterpolationProtocol {
        var text = ""
        public init(literalCapacity: Int, interpolationCount: Int) { text.reserveCapacity(literalCapacity) }
        public mutating func appendLiteral(_ literal: String) { text += literal }
        public mutating func appendInterpolation<T>(_ value: T) { text += "\(value)" }
    }
}

extension String {
    public init(localized key: LocalizedKey) { self = key.text }
}
#endif
