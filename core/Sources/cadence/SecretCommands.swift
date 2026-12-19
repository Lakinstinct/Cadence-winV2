import ArgumentParser
import CadenceCore
import Foundation

/// Named secrets in Windows Credential Manager, the Keychain twin (SecretStore). The value never appears in logs;
/// `secret get` prints it to stdout because read-back is the point.
struct SecretCommand: ParsableCommand {
    static let configuration = CommandConfiguration(
        commandName: "secret",
        abstract: "Named secrets kept by the OS for this user (Windows Credential Manager).",
        subcommands: [SecretSet.self, SecretGet.self, SecretDelete.self])
}

struct SecretSet: ParsableCommand {
    static let configuration = CommandConfiguration(
        commandName: "set", abstract: "Save a secret under a name, replacing what was there.")

    @Argument(help: "A fixed identifier such as collectors/usage-token.") var name: String
    @Option(help: "The secret value. Omit it to read one line from stdin, so it stays out of the process list.")
    var value: String?

    func run() throws {
        let secret = value ?? readLine(strippingNewline: true) ?? ""
        do {
            try SecretStore.save(name, secret: secret)
            print("saved \(name)")
        } catch let failure {
            throw CadenceError.validation("secret: \(failure.rawValue)")
        }
    }
}

struct SecretGet: ParsableCommand {
    static let configuration = CommandConfiguration(commandName: "get", abstract: "Read a secret back.")

    @Argument(help: "The name.") var name: String

    func run() throws {
        do {
            print(try SecretStore.read(name))
        } catch let failure {
            throw CadenceError.validation("secret: \(failure.rawValue)")
        }
    }
}

struct SecretDelete: ParsableCommand {
    static let configuration = CommandConfiguration(commandName: "delete", abstract: "Remove a secret.")

    @Argument(help: "The name.") var name: String

    func run() throws {
        do {
            try SecretStore.delete(name)
            print("deleted \(name)")
        } catch let failure {
            throw CadenceError.validation("secret: \(failure.rawValue)")
        }
    }
}
