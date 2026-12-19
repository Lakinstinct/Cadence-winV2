// Reads the five display settings the macOS references were drawn with, and exits non-zero if any is on.
//
// It asks NSWorkspace, which is the same source the app's own snapshot test reads, so this is a check of the real setting
// rather than of the preference file we just wrote. Prints one `name=value` line per setting for the log.
import AppKit

let workspace = NSWorkspace.shared
let settings: [(String, Bool)] = [
    ("reduceMotion", workspace.accessibilityDisplayShouldReduceMotion),
    ("reduceTransparency", workspace.accessibilityDisplayShouldReduceTransparency),
    ("increaseContrast", workspace.accessibilityDisplayShouldIncreaseContrast),
    ("differentiateWithoutColor", workspace.accessibilityDisplayShouldDifferentiateWithoutColor),
    ("invertColors", workspace.accessibilityDisplayShouldInvertColors),
]

var anyOn = false
for (name, value) in settings {
    print("\(name)=\(value)")
    if value { anyOn = true }
}
exit(anyOn ? 1 : 0)
