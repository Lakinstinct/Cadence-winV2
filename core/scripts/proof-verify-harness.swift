import CadenceCore
import Foundation

// The reverse direction of the proof check: the macOS repository's own proof fixtures, verified by this core's
// ProofVerifier. The two `valid` files must pass and every `tampered` file must be rejected. The fixtures come from
// ashwingopalsamy/Cadence at b720f224, Tests/Vectors/proofs.

let folder = URL(fileURLWithPath: CommandLine.arguments.count > 1 ? CommandLine.arguments[1] : ".")
let files = (try FileManager.default.contentsOfDirectory(at: folder, includingPropertiesForKeys: nil))
    .filter { $0.pathExtension == "json" }
    .sorted { $0.lastPathComponent < $1.lastPathComponent }

var wrong = 0
for file in files {
    let name = file.lastPathComponent
    guard let bytes = try? Data(contentsOf: file) else {
        print("FAIL  \(name): could not be read")
        wrong += 1
        continue
    }
    let report = ProofVerifier.verify(bytes: [UInt8](bytes))
    let expectValid = name.hasPrefix("valid")
    let verdict = report.passed ? "accepted" : "rejected"
    let firstProblem = report.fails.first.map { " - \($0)" } ?? ""
    if report.passed == expectValid {
        print("PASS  \(name): \(verdict)\(firstProblem)")
    } else {
        print("FAIL  \(name): expected \(expectValid ? "acceptance" : "rejection") but got \(verdict)\(firstProblem)")
        wrong += 1
    }
}
print(wrong == 0 ? "ALL PASS (\(files.count) fixtures)" : "\(wrong) FAILED of \(files.count)")
exit(wrong == 0 ? 0 : 1)
