"""Crate 用の Albedo と Normal を生成する。"""

from pathlib import Path

import numpy as np
from PIL import Image

OUT = Path(__file__).resolve().parents[2] / "Assets/Game/StageObjects"
SIZE = 512
SATURATION = 0.78


def inside(distance, width=0.008):
    t = np.clip(0.5 - distance / width, 0, 1)
    return t * t * (3 - 2 * t)


def build():
    rng = np.random.default_rng(42)
    v, u = np.indices((SIZE, SIZE)) + 0.5
    x, y = abs(u - 256), abs(v - 256)
    edge = 256 - np.maximum(x, y)

    def grain(w, h):
        samples = rng.standard_normal((h, w)).astype("float32")
        return np.asarray(Image.fromarray(samples).resize((SIZE, SIZE), Image.Resampling.BICUBIC))

    def rect(a, b, w, h, radius=0):
        dx, dy = abs(a) - w + radius, abs(b) - h + radius
        return np.hypot(dx.clip(0), dy.clip(0)) + np.minimum(np.maximum(dx, dy), 0) - radius

    rgb = np.zeros((SIZE, SIZE, 3))
    height = np.zeros_like(x)

    # 距離場を重ねて色と高さを同じ輪郭に沿わせる。高さはピクセル単位。
    def layer(distance, color, level, bevel=3):
        mask = inside(distance, bevel)
        rgb[:] += (color - rgb) * mask[..., None]
        height[:] += (level - height) * mask

    # 段の筋、折り目、角の潰れ
    rgb[:] = [205, 155, 96]
    ripple = np.cos(u * np.pi / 7)
    height[:] = 0.22 * ripple
    fold = edge + 1.6 * grain(32, 32)
    layer(fold - 19, [222, 174, 112], 0)
    layer(fold - 13, [165, 112, 68], -2)
    layer(fold - 8, [192, 137, 82], -2)
    for n in range(7):
        crease = abs((256 - x) * rng.uniform(0.4, 1.7) - (256 - y) + 2 * grain(25, 25))
        layer(np.maximum(crease - 1, 440 + n * 7 - x - y), [159, 110, 69], -1)
    # 繊維入りガムテープと蓋の継ぎ目
    tape = x - 57 + grain(5, 40)
    layer(tape - 3, [133, 99, 62], 0)
    layer(tape, [65, 136, 136], 1)
    layer(tape + 6, [88, 157, 149], 1)
    rgb[tape < 0] += (6 * np.cos(u * 1.2) + 4 * np.cos(v * 0.8))[tape < 0, None]
    layer(x - 4, [43, 95, 100], -1)
    # 略式の荷札とバーコード
    a, b = u - 390 + 0.07 * (v - 151), v - 151 - 0.07 * (u - 390)
    label = rect(a, b, 65, 83, 5)
    layer(label - 2, [151, 110, 67], 0)
    layer(label, [239, 224, 192], 0.7)
    ink = [74, 70, 59]
    layer(rect(a, b + 57, 53, 13), [55, 117, 116], 0.7)
    for i, length in enumerate([94, 72, 85, 49]):
        layer(rect(a + 52 - length / 2, b + 28 - 12 * i, length / 2, 2), ink, 0.7)
    pos = -51
    while pos < 49:
        width = rng.integers(2, 6)
        layer(rect(a - pos, b - 46, width / 2, 21), ink, 0.7, 1)
        pos += width + rng.integers(2, 5)
    # 左下の識別用ライン
    for pos in (88, 107, 126):
        layer(rect(u - pos, v - 402, 5, 36), [139, 96, 60], 0)
    tone = 1 + 0.03 * ripple + 0.04 * grain(15, 15) + 0.055 * grain(512, 512)
    tone *= 0.8 + 0.2 * inside(6 - edge, 12)
    luma = (rgb @ [0.2126, 0.7152, 0.0722])[..., None]
    rgb = luma + SATURATION * (rgb - luma)
    return rgb * tone[..., None] / 255, height / SIZE


def main():
    rgb, height = build()
    dy, dx = np.gradient(height, 1 / SIZE)
    normal = np.stack([-dx, dy, np.ones_like(height)], axis=-1)
    normal /= np.linalg.norm(normal, axis=-1, keepdims=True)
    for name, data in [("Albedo", rgb), ("Normal", normal * 0.5 + 0.5)]:
        pixels = (np.clip(data, 0, 1) * 255).round().astype(np.uint8)
        Image.fromarray(pixels).save(OUT / f"Crate{name}.png")


if __name__ == "__main__":
    main()
