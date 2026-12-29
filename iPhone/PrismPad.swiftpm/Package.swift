// swift-tools-version: 5.9
import PackageDescription
import AppleProductTypes
let package = Package(
    name: "PrismPad",
    platforms: [.iOS("16.0")],
    products: [
        .iOSApplication(name: "PrismPad", targets: ["AppModule"],
            bundleIdentifier: "app.prismpad.mobile", displayVersion: "1.1", bundleVersion: "2",
            appIcon: .asset("AppIcon"), accentColor: .presetColor(.blue),
            supportedDeviceFamilies: [.phone, .pad],
            supportedInterfaceOrientations: [.portrait, .landscapeLeft, .landscapeRight, .portraitUpsideDown(.when(deviceFamilies: [.pad]))])
    ],
    targets: [.executableTarget(name: "AppModule", path: ".", resources: [.process("Assets.xcassets"), .copy("Inputs.html")])]
)