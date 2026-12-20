// swift-tools-version: 6.2
import PackageDescription

// Linux-safe targets. These build and test on Linux in the cloud and on macOS.
let core: [Target] = [
    // Vendored SQLite amalgamation (public domain). No system library or pkg-config needed, so the
    // same target builds on Windows and Linux. Apple platforms use the SDK's SQLite3 module.
    .target(
        name: "CSQLite",
        path: "Sources/CSQLite",
        exclude: ["README.md"],
        sources: ["sqlite3.c"],
        publicHeadersPath: "include",
        cSettings: [
            .define("SQLITE_THREADSAFE", to: "1"),
            .define("SQLITE_OMIT_LOAD_EXTENSION"),
            .define("SQLITE_DQS", to: "0"),
            .define("SQLITE_DEFAULT_FOREIGN_KEYS", to: "1"),
        ]
    ),
    // Tiny C shim for a glibc function the Swift Glibc module does not expose. Linux only.
    .target(name: "CCadenceShim", path: "Sources/CCadenceShim", publicHeadersPath: "include"),
    // Windows Credential Manager, the Keychain twin for named secrets. Windows only.
    .target(
        name: "CCred", path: "Sources/CCred", publicHeadersPath: "include",
        linkerSettings: [.linkedLibrary("Advapi32", .when(platforms: [.windows]))]),
    .target(
        name: "CadenceCore",
        dependencies: [
            .target(name: "CCadenceShim", condition: .when(platforms: [.linux])),
            .target(name: "CCred", condition: .when(platforms: [.windows])),
            .target(name: "CSQLite", condition: .when(platforms: [.linux, .windows])),
            .product(name: "Crypto", package: "swift-crypto", condition: .when(platforms: [.linux, .windows])),
        ],
        exclude: ["Store/Schema.sql"]
    ),
    .target(name: "CadenceIngest", dependencies: ["CadenceCore"]),
    // The protocol the shell speaks: JSON-RPC 2.0 framing, ids, cancellation and the contract's eight failure kinds.
    // The method table that answers each call is built on top of it.
    // advapi32 is where ConvertStringSecurityDescriptorToSecurityDescriptorW lives, which is how the pipe asks for an
    // owner-only DACL; nothing in the bridge used it before.
    .target(
        name: "CadenceBridge", dependencies: ["CadenceCore", "CadenceLogic"],
        linkerSettings: [.linkedLibrary("advapi32", .when(platforms: [.windows]))]),
    // The bridge's own proof: it drives the real method table through the real protocol against a real store, and it runs on
    // both platforms the core builds on. Swift 5 language mode, because its top-level code is the script and Swift 6 makes
    // top-level state main-actor isolated, which the server's @Sendable closures cannot reach.
    .executableTarget(
        name: "BridgeHarness", dependencies: ["CadenceBridge", "CadenceCore", "CadenceLogic"],
        swiftSettings: [.swiftLanguageMode(.v5)]),
    // The Foundation-only logic of the Mac CadenceUI target (day clock, notification plan, day model, writer, loaders),
    // ported so it builds and is tested on Windows. The SwiftUI and AppKit views stay in CadenceUI on macOS.
    .target(name: "CadenceLogic", dependencies: ["CadenceCore"]),
    .target(name: "CadenceMCP", dependencies: ["CadenceCore", "CadenceIngest"]),
    .executableTarget(
        name: "cadence",
        dependencies: [
            "CadenceCore", "CadenceIngest", "CadenceMCP", "CadenceBridge", "CadenceLogic",
            .product(name: "ArgumentParser", package: "swift-argument-parser"),
        ]
    ),
    // Tests read shared fixtures from Tests/Vectors via #filePath.
    .testTarget(name: "CadenceCoreTests", dependencies: ["CadenceCore"]),
    .testTarget(name: "CadenceIngestTests", dependencies: ["CadenceIngest"]),
    .testTarget(name: "CadenceLogicTests", dependencies: ["CadenceLogic", "CadenceCore"]),
    .testTarget(name: "CadenceMCPTests", dependencies: ["CadenceMCP"]),
    // Runs the built `cadence` binary against a temp CADENCE_HOME. The dependency on `cadence` makes
    // SwiftPM build the binary first; the tests find it next to the test bundle.
    .testTarget(name: "CadenceCLITests", dependencies: ["cadence", "CadenceCore"]),
]

let package = Package(
    name: "Cadence",
    platforms: [.macOS(.v26)],
    products: [.executable(name: "cadence", targets: ["cadence"])],
    dependencies: [
        .package(url: "https://github.com/apple/swift-argument-parser", from: "1.5.0"),
        .package(url: "https://github.com/apple/swift-crypto", from: "3.0.0"),
    ],
    targets: core
)

let swiftSettings: [SwiftSetting] = [
    .swiftLanguageMode(.v6),
]
for target in package.targets where target.type != .system {
    target.swiftSettings = (target.swiftSettings ?? []) + swiftSettings
}

#if os(macOS)
// The manifest is evaluated on the host, so Linux never sees the AppKit and SwiftUI targets.
package.targets += [
    .target(name: "CadenceUI", dependencies: ["CadenceCore"], swiftSettings: swiftSettings),
    .executableTarget(
        name: "CadenceApp",
        dependencies: ["CadenceUI", "CadenceCore", "CadenceIngest"],
        swiftSettings: swiftSettings
    ),
    .executableTarget(name: "CadenceTokenSheet", dependencies: ["CadenceUI"], swiftSettings: swiftSettings),
    .testTarget(name: "CadenceUITests", dependencies: ["CadenceUI"], swiftSettings: swiftSettings),
]
package.products += [.executable(name: "CadenceApp", targets: ["CadenceApp"])]
#endif
