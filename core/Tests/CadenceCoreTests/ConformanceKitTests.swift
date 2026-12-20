import Testing

@testable import CadenceCore

/// The ledger conformance kit's fixtures, run against this core.
///
/// `Tests/Vectors/conformance/hashes.json` is the kit's own file, copied unchanged: three events whose canonical text,
/// `data_digest` and `hash` were computed by an implementation written from the contract in Python rather than from any
/// C# or Swift code. It is the only digest fixture in this repository that this core did not produce itself, so it is
/// the check that the ledger is byte-compatible with something outside this tree.
///
/// The kit's other half, its twenty-type payload vector, is already `Tests/Vectors/payloads/golden.json`, record for
/// record, so the payload round trip below is that vector parsed and written back by this core's codec.
@Suite struct ConformanceKitTests {
    static func fixtures() throws -> [(name: String, value: JSONValue)] {
        let file = try Vectors.json("conformance/hashes.json")
        let fixtures = try #require(file["fixtures"]?.objectValue)
        return fixtures.sorted { $0.key < $1.key }.map { (name: $0.key, value: $0.value) }
    }

    @Test func theKitCarriesThreeIndependentlyComputedEvents() throws {
        let fixtures = try Self.fixtures()
        #expect(fixtures.count == 3)
        #expect(fixtures.map(\.name) == ["entry", "genesis", "unicode"])
    }

    @Test func everyFixtureCanonicalisesToTheKitsText() throws {
        for (name, value) in try Self.fixtures() {
            let data = try #require(value["data"])
            let want = try #require(value["canonical_data"]?.stringValue)
            #expect(try CanonicalJSON.string(data) == want, "\(name) canonical data")
        }
    }

    @Test func everyFixtureDigestAndHashMatch() throws {
        let hashing = EventHashing()
        for (name, value) in try Self.fixtures() {
            let data = try #require(value["data"])
            let wantDigest = try #require(value["data_digest"]?.stringValue)
            let wantHash = try #require(value["hash"]?.stringValue)
            let digest = try hashing.dataDigest(data)
            #expect(digest == wantDigest, "\(name) data_digest")
            let actor = try #require(value["actor"]?.stringValue.flatMap(Actor.init(rawValue:)))
            let hash = try hashing.eventHash(
                v: 1, seq: try #require(value["seq"]?.intValue), id: try #require(value["id"]?.stringValue),
                at: try #require(value["at"]?.stringValue), actor: actor,
                type: try #require(value["type"]?.stringValue), subject: value["subject"]?.stringValue,
                dataDigest: digest, prev: try #require(value["prev"]?.stringValue))
            #expect(hash == wantHash, "\(name) hash")
        }
    }

    @Test func everyFixtureParsesAsItsOwnPayloadType() throws {
        for (name, value) in try Self.fixtures() {
            let type = try #require(value["type"]?.stringValue)
            let payload = try EventPayload(type: type, data: try #require(value["data"]))
            #expect(payload.type == type, "\(name)")
        }
    }

    @Test func theMacsTwentyTypeVectorRoundTripsThroughThisCodec() throws {
        guard case .array(let records) = try Vectors.json("payloads/golden.json") else {
            Issue.record("payloads/golden.json is not an array")
            return
        }
        #expect(records.count == 20)
        var seen = Set<String>()
        for record in records {
            let type = try #require(record["type"]?.stringValue)
            let data = try #require(record["data"])
            seen.insert(type)
            let payload = try EventPayload(type: type, data: data)
            #expect(try CanonicalJSON.string(payload.data) == CanonicalJSON.string(data), "\(type) round trip")
        }
        #expect(seen == Set(EventPayload.allTypes), "the fixture's types are exactly this core's vocabulary")
    }

    /// A type outside the twenty is refused at the writer, which the kit names as the better outcome.
    @Test func aTypeOutsideTheTwentyIsRefused() {
        #expect(throws: CadenceError.self) {
            _ = try EventPayload(type: "activity.log", data: .object([:]))
        }
    }
}
