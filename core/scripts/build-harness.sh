#!/usr/bin/env bash
# Builds the bridge harness on this box and runs it.
#
# The package manager will not do a second build in a warm tree here (core/README.md), so the modules are emitted by hand:
# CadenceCore, then CadenceLogic, then CadenceBridge, each as a library with its module, and the harness links against the
# three. The one flag that matters is -parse-as-library, which SwiftPM passes and a plain swiftc does not; without it the
# Mac's main-actor default arguments are rejected (DayClock.swift:244, WindowNavigation.swift:43).
#
# The harness itself is built in Swift 5 language mode: its top-level code is the script, and Swift 6 makes top-level state
# main-actor isolated, which the server's @Sendable closures cannot reach.
set -euo pipefail

SWIFTC="${SWIFTC:-$HOME/swift-dl/swift-6.2-RELEASE-ubuntu22.04/usr/bin/swiftc}"
B=".build/x86_64-unknown-linux-gnu/debug"
OUT="${OUT:-/tmp/cl}"
HOME_FOR_RUN="${HOME_FOR_RUN:-/tmp/harness-home}"
MAPS=(-Xcc "-fmodule-map-file=$B/CCadenceShim.build/module.modulemap" -Xcc "-fmodule-map-file=$B/CSQLite.build/module.modulemap")
CRYPTO=$(find "$B/CCryptoBoringSSL.build" "$B/CCryptoBoringSSLShims.build" "$B/Crypto.build" \
  "$B/CryptoBoringWrapper.build" "$B/SwiftASN1.build" "$B/_CryptoExtras.build" "$B/CCred.build" -name '*.o' 2>/dev/null)

mkdir -p "$OUT" /tmp/harness-src

echo "== CadenceCore"
"$SWIFTC" -parse-as-library -swift-version 6 -Onone -emit-library -emit-module -module-name CadenceCore \
  -emit-module-path "$OUT/CadenceCore.swiftmodule" -I "$B/Modules" "${MAPS[@]}" \
  $(find Sources/CadenceCore -name '*.swift') \
  "$B/CSQLite.build/sqlite3.c.o" "$B/CCadenceShim.build/shim.c.o" $CRYPTO \
  -o "$OUT/libCadenceCore.so" -lstdc++ -lm

echo "== CadenceLogic"
"$SWIFTC" -parse-as-library -swift-version 6 -Onone -emit-library -emit-module -module-name CadenceLogic \
  -emit-module-path "$OUT/CadenceLogic.swiftmodule" -I "$OUT" -I "$B/Modules" "${MAPS[@]}" \
  $(find Sources/CadenceLogic -name '*.swift') -L "$OUT" -lCadenceCore -o "$OUT/libCadenceLogic.so" -lstdc++ -lm

echo "== CadenceIngest, CadenceMCP and ArgumentParser (for the CLI's own typecheck)"
"$SWIFTC" -parse-as-library -swift-version 6 -Onone -emit-module -module-name CadenceIngest \
  -emit-module-path "$OUT/CadenceIngest.swiftmodule" -I "$OUT" -I "$B/Modules" "${MAPS[@]}" \
  $(find Sources/CadenceIngest -name '*.swift')
"$SWIFTC" -parse-as-library -swift-version 6 -Onone -emit-module -module-name CadenceMCP \
  -emit-module-path "$OUT/CadenceMCP.swiftmodule" -I "$OUT" -I "$B/Modules" "${MAPS[@]}" \
  $(find Sources/CadenceMCP -name '*.swift')
if [ ! -f "$OUT/ArgumentParser.swiftmodule" ]; then
  find .build/checkouts/swift-argument-parser/Sources/ArgumentParserToolInfo -name '*.swift' -print0 |
    xargs -0 "$SWIFTC" -parse-as-library -swift-version 6 -Onone -emit-module \
      -module-name ArgumentParserToolInfo -emit-module-path "$OUT/ArgumentParserToolInfo.swiftmodule"
  find .build/checkouts/swift-argument-parser/Sources/ArgumentParser -name '*.swift' -print0 |
    xargs -0 "$SWIFTC" -parse-as-library -swift-version 6 -Onone -emit-module \
      -module-name ArgumentParser -emit-module-path "$OUT/ArgumentParser.swiftmodule" -I "$OUT"
fi

echo "== CadenceBridge"
"$SWIFTC" -parse-as-library -swift-version 6 -Onone -emit-library -emit-module -module-name CadenceBridge \
  -emit-module-path "$OUT/CadenceBridge.swiftmodule" -I "$OUT" -I "$B/Modules" "${MAPS[@]}" \
  Sources/CadenceBridge/*.swift -L "$OUT" -lCadenceCore -lCadenceLogic -o "$OUT/libCadenceBridge.so" -lstdc++ -lm

echo "== the CLI, typechecked"
"$SWIFTC" -typecheck -parse-as-library -swift-version 6 -I "$OUT" -I "$B/Modules" "${MAPS[@]}" \
  Sources/cadence/*.swift

echo "== harness"
cp Sources/BridgeHarness/main.swift /tmp/harness-src/main.swift
"$SWIFTC" -swift-version 5 -Onone -I "$OUT" -I "$B/Modules" "${MAPS[@]}" /tmp/harness-src/main.swift \
  -L "$OUT" -lCadenceBridge -lCadenceCore -lCadenceLogic -o /tmp/bridge-harness \
  -Xlinker -rpath -Xlinker "$OUT" -Xlinker --allow-shlib-undefined -lstdc++ -lm

rm -rf "$HOME_FOR_RUN"
mkdir -p "$HOME_FOR_RUN"
HOME="$HOME_FOR_RUN" /tmp/bridge-harness
