// Makes films out of raw pictures and looks into finished ones. Run it through Tools/review/film, which builds it when it changed.
//   film encode <out.mp4> <width> <height> <per second>    BGRA pictures through stdin, bottom row first (as Unity keeps them), sRGB. Also writes out_small.mp4 and out.jpg for the page
//   film sheet <in.mp4> <out.jpg> [12] [from] [to]         that many pictures of a film on one sheet, evenly spaced, with their times (seconds)
//   film picture <in.mp4> <out.png> <n>                    picture n of a film, counted from 0
//   film check <in.mp4>                                    is the motion even? Lists wrong times and pictures that are the same as the one before
import AVFoundation
import AppKit

func fail(_ m: String) -> Never { FileHandle.standardError.write((m + "\n").data(using: .utf8)!); exit(1) }
func save(_ i: CGImage, _ path: String, _ quality: Double = 0.85) {
    let png = path.hasSuffix(".png"), d = CGImageDestinationCreateWithURL(URL(fileURLWithPath: path) as CFURL, (png ? "public.png" : "public.jpeg") as CFString, 1, nil)!
    CGImageDestinationAddImage(d, i, [kCGImageDestinationLossyCompressionQuality: quality] as CFDictionary); if !CGImageDestinationFinalize(d) { fail("cannot write " + path) }
}
/// Every picture of a film in order, as BGRA.
func each(_ path: String, _ body: (Int, CMTime, CVPixelBuffer) -> Bool) {
    let asset = AVURLAsset(url: URL(fileURLWithPath: path)); guard let track = asset.tracks(withMediaType: .video).first, let r = try? AVAssetReader(asset: asset) else { fail("not a film: " + path) }
    let o = AVAssetReaderTrackOutput(track: track, outputSettings: [kCVPixelBufferPixelFormatTypeKey as String: kCVPixelFormatType_32BGRA]); r.add(o); r.startReading(); var n = 0
    while let s = o.copyNextSampleBuffer() { if let p = CMSampleBufferGetImageBuffer(s) { if !body(n, CMSampleBufferGetPresentationTimeStamp(s), p) { return }; n += 1 } }
}
func image(_ p: CVPixelBuffer) -> CGImage {
    CVPixelBufferLockBaseAddress(p, .readOnly); defer { CVPixelBufferUnlockBaseAddress(p, .readOnly) }
    return CGContext(data: CVPixelBufferGetBaseAddress(p), width: CVPixelBufferGetWidth(p), height: CVPixelBufferGetHeight(p), bitsPerComponent: 8, bytesPerRow: CVPixelBufferGetBytesPerRow(p), space: CGColorSpace(name: CGColorSpace.sRGB)!,
                     bitmapInfo: CGImageAlphaInfo.noneSkipFirst.rawValue | CGBitmapInfo.byteOrder32Little.rawValue)!.makeImage()!
}

func encode(_ out: String, _ w: Int, _ h: Int, _ fps: Int) {
    let base = String(out.dropLast(4)), small = 640, colour = [AVVideoColorPrimariesKey: AVVideoColorPrimaries_ITU_R_709_2, AVVideoTransferFunctionKey: AVVideoTransferFunction_IEC_sRGB, AVVideoYCbCrMatrixKey: AVVideoYCbCrMatrix_ITU_R_709_2]
    // Short stretches between whole pictures and none that depend on later ones: every single picture can be reached quickly while scrubbing.
    // Written elsewhere and moved here when they are whole: the system leaves half files behind.
    let made = FileManager.default.temporaryDirectory.appendingPathComponent("film_\(getpid())").path; try? FileManager.default.createDirectory(atPath: made, withIntermediateDirectories: true); defer { try? FileManager.default.removeItem(atPath: made) }
    let films = [(made + "/film.mp4", w, h, 14_000_000), (made + "/small.mp4", small, Int((Double(small) * Double(h) / Double(w) / 2).rounded()) * 2, 2_500_000)].map { (path, w, h, rate) -> (AVAssetWriter, AVAssetWriterInputPixelBufferAdaptor) in
        guard let f = try? AVAssetWriter(outputURL: URL(fileURLWithPath: path), fileType: .mp4) else { fail("cannot write " + path) }
        let i = AVAssetWriterInput(mediaType: .video, outputSettings: [AVVideoCodecKey: AVVideoCodecType.h264, AVVideoWidthKey: w, AVVideoHeightKey: h, AVVideoColorPropertiesKey: colour, AVVideoCompressionPropertiesKey:
            [AVVideoAverageBitRateKey: rate, AVVideoProfileLevelKey: AVVideoProfileLevelH264HighAutoLevel, AVVideoExpectedSourceFrameRateKey: fps, AVVideoMaxKeyFrameIntervalKey: fps / 3, AVVideoAllowFrameReorderingKey: false] as [String: Any]])
        i.expectsMediaDataInRealTime = false; f.shouldOptimizeForNetworkUse = true; f.add(i)
        let a = AVAssetWriterInputPixelBufferAdaptor(assetWriterInput: i, sourcePixelBufferAttributes: nil); if !f.startWriting() { fail("cannot start: \(f.error?.localizedDescription ?? "?")") }; f.startSession(atSourceTime: .zero); return (f, a)
    }
    var pool: CVPixelBufferPool?; CVPixelBufferPoolCreate(nil, nil, [kCVPixelBufferPixelFormatTypeKey: kCVPixelFormatType_32BGRA, kCVPixelBufferWidthKey: w, kCVPixelBufferHeightKey: h, kCVPixelBufferIOSurfacePropertiesKey: [:] as [String: Any]] as CFDictionary, &pool)
    let size = w * h * 4, raw = UnsafeMutableRawPointer.allocate(byteCount: size, alignment: 64); var n = 0
    while true {
        var have = 0; while have < size { let r = read(0, raw + have, size - have); if r < 0 && errno == EINTR { continue }; if r <= 0 { break }; have += r }
        if have == 0 { break }; if have < size { fail("the last picture is not whole") }
        var made: CVPixelBuffer?; CVPixelBufferPoolCreatePixelBuffer(nil, pool!, &made); let p = made!; CVPixelBufferLockBaseAddress(p, []); let to = CVPixelBufferGetBaseAddress(p)!, row = CVPixelBufferGetBytesPerRow(p)
        for y in 0..<h { memcpy(to + y * row, raw + (h - 1 - y) * w * 4, w * 4) }; CVPixelBufferUnlockBaseAddress(p, [])
        for (k, v) in [kCVImageBufferColorPrimariesKey: kCVImageBufferColorPrimaries_ITU_R_709_2, kCVImageBufferTransferFunctionKey: kCVImageBufferTransferFunction_sRGB, kCVImageBufferYCbCrMatrixKey: kCVImageBufferYCbCrMatrix_ITU_R_709_2] { CVBufferSetAttachment(p, k, v, .shouldPropagate) }
        for (f, a) in films { while !a.assetWriterInput.isReadyForMoreMediaData { usleep(500) }; if !a.append(p, withPresentationTime: CMTime(value: CMTimeValue(n), timescale: CMTimeScale(fps))) { fail("picture \(n): \(f.error?.localizedDescription ?? "?")") } }
        n += 1
    }
    if n == 0 { fail("no pictures came in") }
    for (f, a) in films { a.assetWriterInput.markAsFinished(); f.endSession(atSourceTime: CMTime(value: CMTimeValue(n), timescale: CMTimeScale(fps))); let s = DispatchSemaphore(value: 0); f.finishWriting { s.signal() }; s.wait(); if f.status != .completed { fail("\(f.error?.localizedDescription ?? "not finished")") } }
    for (from, to) in [("/film.mp4", out), ("/small.mp4", base + "_small.mp4")] { try? FileManager.default.removeItem(atPath: to); do { try FileManager.default.moveItem(atPath: made + from, toPath: to) } catch { fail("\(error.localizedDescription)") } }
    each(base + "_small.mp4") { i, _, p in if i < n / 2 { return true }; save(image(p), base + ".jpg", 0.8); return false }
    print("\(n) pictures")
}

func sheet(_ path: String, _ out: String, _ want: Int, _ from: Double, _ to: Double) {
    var times: [Double] = []; each(path) { _, t, _ in times.append(t.seconds); return true }
    let all = times.indices.filter { times[$0] >= from && times[$0] <= to }; if all.isEmpty { fail("no pictures there") }
    let count = min(want, all.count), pick = Set((0..<count).map { all[count == 1 ? 0 : $0 * (all.count - 1) / (count - 1)] }), columns = count <= 4 ? 2 : count <= 9 ? 3 : 4; var c: CGContext!, k = 0, cw = 0, ch = 0
    each(path) { i, t, p in
        if !pick.contains(i) { return true }; let pic = image(p)
        if c == nil { cw = 1920 / columns; ch = cw * pic.height / pic.width; c = CGContext(data: nil, width: cw * columns, height: ch * ((count + columns - 1) / columns), bitsPerComponent: 8, bytesPerRow: 0, space: CGColorSpace(name: CGColorSpace.sRGB)!, bitmapInfo: CGImageAlphaInfo.noneSkipLast.rawValue); c.interpolationQuality = .high; NSGraphicsContext.current = NSGraphicsContext(cgContext: c, flipped: false) }
        let at = CGRect(x: k % columns * cw, y: c.height - (k / columns + 1) * ch, width: cw, height: ch); c.draw(pic, in: at.insetBy(dx: 1, dy: 1)); (String(format: " %.2f s  #%d ", t.seconds, i) as NSString).draw(at: CGPoint(x: at.minX + 6, y: at.minY + 6), withAttributes: [.font: NSFont.monospacedDigitSystemFont(ofSize: 13, weight: .medium), .foregroundColor: NSColor.white, .backgroundColor: NSColor.black.withAlphaComponent(0.6)]); k += 1; return k < count
    }
    save(c.makeImage()!, out)
}

func check(_ path: String) {
    var last: [UInt8] = [], change: [Double] = [], wrong: [String] = [], n = 0, w = 0, h = 0; let fps = Double(AVURLAsset(url: URL(fileURLWithPath: path)).tracks(withMediaType: .video).first?.nominalFrameRate ?? 0)
    each(path) { i, t, p in
        CVPixelBufferLockBaseAddress(p, .readOnly); w = CVPixelBufferGetWidth(p); h = CVPixelBufferGetHeight(p); let b = CVPixelBufferGetBaseAddress(p)!.assumingMemoryBound(to: UInt8.self), row = CVPixelBufferGetBytesPerRow(p); var now: [UInt8] = []; now.reserveCapacity(w * h / 9)
        for y in stride(from: 1, to: h, by: 3) { for x in stride(from: 1, to: w, by: 3) { now.append(b[y * row + x * 4 + 1]) } }; CVPixelBufferUnlockBaseAddress(p, .readOnly)
        if i > 0 { var s = 0; for k in now.indices { s += abs(Int(now[k]) - Int(last[k])) }; change.append(Double(s) / Double(now.count)) }
        if abs(t.seconds - Double(i) / 60) > 0.0005 { wrong.append(String(format: "#%d at %.4f s", i, t.seconds)) }; last = now; n += 1; return true
    }
    // A picture that stands still between two that move is a doubled one. (The recorder itself makes sure that none is missing.)
    let same = change.indices.filter { i in i > 0 && i + 1 < change.count && min(change[i - 1], change[i + 1]) > 0.1 && change[i] < 0.12 * min(change[i - 1], change[i + 1]) }.map { "#\($0 + 1)" }, mid = change.sorted()[change.count / 2]
    print("\(n) pictures of \(w) x \(h), \(String(format: "%.2f", fps)) a second, \(String(format: "%.2f", Double(n) / 60)) s; change from one to the next: typical \(String(format: "%.2f", mid)), most \(String(format: "%.2f", change.max() ?? 0)) of 255"); print(wrong.isEmpty ? "times: all right" : "times WRONG: \(wrong.prefix(8))")
    print(same.isEmpty ? "doubled: none" : "DOUBLED: \(same.prefix(20))"); exit(wrong.isEmpty && same.isEmpty ? 0 : 1)
}

let a = CommandLine.arguments
switch a.count > 2 ? a[1] : "" {
case "encode" where a.count == 6: encode(a[2], Int(a[3])!, Int(a[4])!, Int(a[5])!)
case "sheet" where a.count > 3: sheet(a[2], a[3], a.count > 4 ? Int(a[4])! : 12, a.count > 5 ? Double(a[5])! : 0, a.count > 6 ? Double(a[6])! : 1e9)
case "picture" where a.count == 5: var done = false; each(a[2]) { i, _, p in if i < Int(a[4])! { return true }; save(image(p), a[3]); done = true; return false }; if !done { fail("the film is shorter") }
case "check": check(a[2])
default: fail("film encode | sheet | picture | check: see the top of Tools/review/film.swift")
}
