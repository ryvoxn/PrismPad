import SwiftUI
import GameController
import Combine
import UIKit
import WebKit

struct InputsView: UIViewRepresentable {
    func makeUIView(context: Context) -> WKWebView {
        let view = WKWebView()
        if let url = Bundle.module.url(forResource: "Inputs", withExtension: "html") {
            view.loadFileURL(url, allowingReadAccessTo: url)
        }
        return view
    }
    func updateUIView(_ view: WKWebView, context: Context) {}
}

@main
struct PrismPadApp: App {
    var body: some Scene { WindowGroup { PrismView() } }
}

struct PrismView: View {
    @Environment(\.scenePhase) private var phase
    @State private var pads = GCController.controllers()
    @State private var selected: GCController?
    @State private var previous: GCColor?
    @State private var testing = false
    @State private var live = false
    @State private var color = Color.cyan
    @State private var brightness = 0.7
    @State private var period = 5.0
    @State private var mode = 0
    @State private var slot = 1
    @State private var message = "Preview only"
    @State private var preview = Color.cyan
    private let clock = Timer.publish(every: 1.0/15, on: .main, in: .common).autoconnect()

    func refresh() {
        pads = GCController.controllers()
        if let pad = selected, !pads.contains(where: { $0 === pad }) {
            stop()
            selected = nil
            message = "Controller disconnected"
        }
    }
    func stop() {
        if live, let original = previous { selected?.light?.color = original }
        previous = nil
        live = false
        message = "Preview only"
    }
    func rgb(_ value: Color) -> [Double] {
        var r: CGFloat = 0, g: CGFloat = 0, b: CGFloat = 0, a: CGFloat = 0
        UIColor(value).getRed(&r, green: &g, blue: &b, alpha: &a)
        return [Double(r), Double(g), Double(b)]
    }
    func update(_ time: Date) {
        let t = (time.timeIntervalSinceReferenceDate / period).truncatingRemainder(dividingBy: 1)
        let base = mode == 1 ? Color(hue: t, saturation: 1, brightness: 1) : color
        let factor = brightness * (mode == 2 ? 0.55 + 0.45 * cos(t * 2 * .pi) : 1)
        let c = rgb(base).map { max(0, min(1, $0 * factor)) }
        preview = Color(red: c[0], green: c[1], blue: c[2])
        guard live else { return }
        guard let pad = selected, let light = pad.light, pads.contains(where: { $0 === pad }) else {
            stop()
            return
        }
        light.color = GCColor(red: Float(c[0]), green: Float(c[1]), blue: Float(c[2]))
    }
    var body: some View {
        ScrollView {
            VStack(alignment: .leading, spacing: 16) {
                Image("Logo", bundle: .module).resizable().scaledToFit()
                    .frame(maxWidth: .infinity, maxHeight: 180).accessibilityLabel("PrismPad")
                Button("Input tester  /  Auto switch") { testing = true }
                    .fullScreenCover(isPresented: $testing) {
                        VStack { Button("Done") { testing = false }; InputsView() }.preferredColorScheme(.dark)
                    }
                Text("Connected Devices").font(.title2.bold())
                if pads.isEmpty { Text("Pair a game controller in Settings.").foregroundStyle(.secondary) }
                ForEach(Array(pads.enumerated()), id: \.offset) { index, pad in
                    Button {
                        stop()
                        selected = pad
                        message = pad.light == nil ? "Lighting unavailable" : "Preview only"
                    } label: {
                        HStack {
                            VStack(alignment: .leading) {
                                Text("\(index + 1)   \(pad.vendorName ?? "Controller")")
                                Text(pad.light == nil ? "Lighting unverified" : "Light available").font(.caption)
                            }
                            Spacer()
                            if selected === pad { Image(systemName: "checkmark.circle.fill") }
                        }.padding().background(Color.white.opacity(0.08), in: RoundedRectangle(cornerRadius: 14))
                    }
                }
                RoundedRectangle(cornerRadius: 9).fill(preview).frame(height: 32)
                Picker("Effect", selection: $mode) {
                    Text("Solid").tag(0)
                    Text("Rainbow").tag(1)
                    Text("Breathe").tag(2)
                }.pickerStyle(.segmented)
                ColorPicker("Light color", selection: $color, supportsOpacity: false).disabled(mode == 1)
                Text("Brightness    \(Int(brightness * 100))%")
                Slider(value: $brightness, in: 0...1)
                if mode != 0 {
                    Text("Cycle    \(Int(period)) seconds")
                    Slider(value: $period, in: 1...20, step: 1)
                }
                Text(message).font(.callout).foregroundStyle(.mint)
                HStack {
                    Button("Apply live") {
                        guard let light = selected?.light else { return }
                        previous = light.color
                        live = true
                        message = "Sending RGB • Check your controller"
                    }.disabled(live || selected?.light == nil)
                    Button("Stop output") { stop() }.disabled(!live)
                }.buttonStyle(.bordered)
                Stepper("Local preset \(slot)", value: $slot, in: 1...4)
                HStack {
                    Button("Save") {
                        UserDefaults.standard.set(rgb(color) + [brightness, period, Double(mode)], forKey: "preset-\(slot)")
                        message = "Saved preset \(slot) on this phone"
                    }
                    Button("Load") {
                        guard let v = UserDefaults.standard.array(forKey: "preset-\(slot)") as? [Double], v.count == 6 else {
                            message = "Empty preset"
                            return
                        }
                        color = Color(red: v[0], green: v[1], blue: v[2])
                        brightness = v[3]
                        period = v[4]
                        mode = Int(v[5])
                        message = "Loaded preset \(slot)"
                    }
                }.buttonStyle(.bordered)
                Text("PrismPad • iPhone preview 1.1  |  NEW - Foreground input tester\nLighting requires an iOS controller light. Hardware support untested. Audio routing, adaptive triggers and remapping are unavailable.").font(.footnote).foregroundStyle(.secondary)
            }.padding(22)
        }.preferredColorScheme(.dark).tint(.mint)
        .onReceive(clock) { date in if phase == .active { update(date) } }
        .onReceive(NotificationCenter.default.publisher(for: .GCControllerDidConnect)) { _ in refresh() }
        .onReceive(NotificationCenter.default.publisher(for: .GCControllerDidDisconnect)) { _ in refresh() }
        .onChange(of: phase) { value in if value == .active { refresh() } else { stop() } }
        .onDisappear { stop() }
    }
}