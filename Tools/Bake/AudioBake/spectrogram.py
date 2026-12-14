#!/usr/bin/env python3
"""Renders spectrogram PNGs from WAV files written by the AudioBake tool.

Usage:
    python3 Tools/Bake/AudioBake/spectrogram.py OUT.png "Title" IN.wav [IN2.wav ...] [--max-hz 12000] [--log] [--tile 2]

Several WAV files are laid out side by side on a shared frequency axis (handy for
charge / loop / end triples). --tile N repeats every file N times end to end, which
puts the wrap point of a loop in the middle of the picture where a click would show
as a vertical line. Needs numpy and matplotlib (and uses Pillow, if present, to shrink
the PNG).
Nobody can listen in a headless container, so these pictures are how the structure
of a sound (rising charge, decaying explosion, bars of music) is sanity-checked.
"""
import sys
import wave

import numpy as np
import matplotlib

matplotlib.use("Agg")
import matplotlib.pyplot as plt


def read_wav(path):
    with wave.open(path, "rb") as w:
        rate = w.getframerate()
        channels = w.getnchannels()
        data = np.frombuffer(w.readframes(w.getnframes()), dtype="<i2").astype(np.float32) / 32768.0
    if channels > 1:
        data = data.reshape(-1, channels).mean(axis=1)
    return rate, data


def stft_db(x, size, hop):
    window = np.hanning(size).astype(np.float32)
    if len(x) < size:
        x = np.pad(x, (0, size - len(x)))
    frames = 1 + (len(x) - size) // hop
    idx = np.arange(size)[None, :] + hop * np.arange(frames)[:, None]
    spec = np.abs(np.fft.rfft(x[idx] * window, axis=1)) / (size / 4)
    return 20 * np.log10(np.maximum(spec, 1e-6)).T


def main(argv):
    args = [a for a in argv[1:] if not a.startswith("--")]
    max_hz = 12000.0
    log = "--log" in argv
    tile = 1
    if "--max-hz" in argv:
        max_hz = float(argv[argv.index("--max-hz") + 1])
        args.remove(argv[argv.index("--max-hz") + 1])
    if "--tile" in argv:
        tile = int(argv[argv.index("--tile") + 1])
        args.remove(argv[argv.index("--tile") + 1])
    out, title, wavs = args[0], args[1], args[2:]
    loaded = [read_wav(p) for p in wavs]
    loaded = [(r, np.tile(d, tile)) for r, d in loaded]
    widths = [max(0.25, len(d) / r) for r, d in loaded]
    fig, axes = plt.subplots(
        2, len(wavs), figsize=(min(16, 3.2 + 2.6 * len(wavs) + 0.9 * sum(widths)), 5.2), squeeze=False,
        gridspec_kw={"width_ratios": widths, "height_ratios": [1, 3.2]}, constrained_layout=True)
    for col, ((rate, data), path) in enumerate(zip(loaded, wavs)):
        seconds = len(data) / rate
        size = 1024 if seconds < 4 else 4096
        hop = max(1, size // 8 if seconds < 4 else size // 4)
        db = stft_db(data, size, hop)
        t = np.arange(len(data)) / rate
        top, bottom = axes[0][col], axes[1][col]
        top.plot(t, data, linewidth=0.4, color="#35618f")
        top.set_xlim(0, seconds)
        top.set_ylim(-1, 1)
        top.set_title(path.split("/")[-1].replace(".wav", "") + (" x%d" % tile if tile > 1 else ""), fontsize=9)
        for k in range(1, tile):
            top.axvline(seconds * k / tile, color="#c0392b", linewidth=0.6, linestyle=":")
        top.tick_params(labelsize=7)
        top.set_xticklabels([])
        image = bottom.imshow(db, origin="lower", aspect="auto", cmap="magma", vmin=-90, vmax=-10,
                              extent=[0, seconds, 0, rate / 2])
        if log:
            bottom.set_yscale("symlog", linthresh=200)
            bottom.set_ylim(40, max_hz)
        else:
            bottom.set_ylim(0, max_hz)
        bottom.set_xlabel("seconds", fontsize=8)
        bottom.tick_params(labelsize=7)
        if col == 0:
            bottom.set_ylabel("Hz", fontsize=8)
            top.set_ylabel("amplitude", fontsize=8)
    fig.colorbar(image, ax=axes[1, :], label="dB", shrink=0.9, pad=0.01)
    fig.suptitle(title, fontsize=10)
    fig.savefig(out, dpi=80)
    try:  # a 256-colour palette makes the files about a third of the size with no visible change
        from PIL import Image
        Image.open(out).convert("RGB").quantize(
            colors=256, method=Image.Quantize.FASTOCTREE, dither=Image.Dither.NONE).save(out, optimize=True)
    except ImportError:
        pass
    print("wrote", out)


if __name__ == "__main__":
    main(sys.argv)
