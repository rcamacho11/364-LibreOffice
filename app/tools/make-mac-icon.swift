// Makes the macOS app icon (AppIcon.icns) from docs/assets/readme/logo.svg.
// NSImage draws the SVG's shapes, but ignores font-weight on text, so the "364" is drawn here
// in Helvetica Bold at the SVG's own position, size and letter spacing (x 120, baseline 138, size 88, spacing -2).
// Usage: swift make-mac-icon.swift <logo.svg> <out.icns>
import AppKit

let args = CommandLine.arguments
guard args.count == 3, let svgText = try? String(contentsOfFile: args[1], encoding: .utf8) else {
    FileHandle.standardError.write("usage: make-mac-icon <logo.svg> <out.icns>\n".data(using: .utf8)!); exit(1)
}
// The SVG without its <text>, which is drawn below instead.
let shapesOnly = svgText.replacingOccurrences(of: "<text[^>]*>[^<]*</text>", with: "", options: .regularExpression)
guard let shapes = NSImage(data: shapesOnly.data(using: .utf8)!) else { fatalError("can't read the SVG") }

func render(_ size: Int) -> Data {
    let rep = NSBitmapImageRep(bitmapDataPlanes: nil, pixelsWide: size, pixelsHigh: size, bitsPerSample: 8, samplesPerPixel: 4,
                               hasAlpha: true, isPlanar: false, colorSpaceName: .deviceRGB, bytesPerRow: 0, bitsPerPixel: 0)!
    NSGraphicsContext.saveGraphicsState()
    NSGraphicsContext.current = NSGraphicsContext(bitmapImageRep: rep)
    let s = CGFloat(size) / 240                      // SVG units to pixels
    shapes.draw(in: NSRect(x: 0, y: 0, width: size, height: size))
    let font = NSFont(name: "Helvetica-Bold", size: 88 * s) ?? NSFont.boldSystemFont(ofSize: 88 * s)
    let text = NSAttributedString(string: "364", attributes: [.font: font, .foregroundColor: NSColor.white, .kern: -2 * s])
    let w = text.size().width
    // AppKit's origin is bottom-left; the SVG's baseline is 138 from the top.
    text.draw(at: NSPoint(x: 120 * s - w / 2, y: CGFloat(size) - 138 * s + font.descender))
    NSGraphicsContext.restoreGraphicsState()
    return rep.representation(using: .png, properties: [:])!
}

let iconset = URL(fileURLWithPath: NSTemporaryDirectory()).appendingPathComponent("AppIcon-\(getpid()).iconset")
try FileManager.default.createDirectory(at: iconset, withIntermediateDirectories: true)
for base in [16, 32, 128, 256, 512] {
    try render(base).write(to: iconset.appendingPathComponent("icon_\(base)x\(base).png"))
    try render(base * 2).write(to: iconset.appendingPathComponent("icon_\(base)x\(base)@2x.png"))
}
let p = Process()
p.executableURL = URL(fileURLWithPath: "/usr/bin/iconutil")
p.arguments = ["-c", "icns", iconset.path, "-o", args[2]]
try p.run(); p.waitUntilExit()
try? FileManager.default.removeItem(at: iconset)
exit(p.terminationStatus)
