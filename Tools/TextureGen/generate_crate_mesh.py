"""段ボールの表示用メッシュ。各面に同じテクスチャを1枚ずつ貼る。"""

from collections import Counter
from pathlib import Path

import numpy as np

OUT = Path(__file__).resolve().parents[2] / "Assets/Game/StageObjects/Carton.obj"
RADIUS = 0.043
BOTTOM_RADIUS = 0.018
# 折り目と角に分割を集中させる。隣り合う面で同じ座標を使う。
HALF = [0, 0.16, 0.30, 0.39, 0.435, 0.457, 0.474, 0.488, 0.5]
GRID = np.array([-t for t in HALF[:0:-1]] + HALF)


def shape(p):
    x, y, z = p
    # 底付近だけ丸みと圧痕を弱め、接地面を広く保つ。
    radius = np.interp(y, [-0.474, -0.30], [BOTTOM_RADIUS, RADIUS])
    core = np.clip(p, radius - 0.5, 0.5 - radius)
    direction = p - core
    direction /= np.linalg.norm(direction)
    # 角の圧痕は三面にまたがるので、面ローカルの UV ではなく箱の座標で作る。
    corner = np.exp(-np.sum((0.5 - abs(p)) ** 2) / 0.006)
    crush = corner * (0.014 + 0.008 * np.sin(7 * x + 4 * y - 9 * z))
    point = core + direction * radius * (1 - crush / RADIUS)
    # 側面の中央をわずかにへこませ、上下の面は平らにする。
    for axis in (0, 2):
        across = p[2 - axis]
        bow = max(0, 1 - (y / 0.435) ** 2) * max(0, 1 - (across / 0.435) ** 2)
        point[axis] *= 1 - 0.017 * bow * (1 + 0.4 * np.sin(9 * across + 6 * y))
    return point


def main():
    vertices = {}
    uv = [(u + 0.5, v + 0.5) for v in GRID for u in GRID]
    triangles = []
    n = len(GRID)
    for axis in np.eye(3):
        up = np.array([0, 1, 0]) if axis[1] == 0 else np.array([0, 0, 1])
        for sign in (-1, 1):
            normal = axis * sign
            right = np.cross(up, normal)
            face = []
            for u, v in uv:
                p = normal * 0.5 + right * (u - 0.5) + up * (v - 0.5)
                key = tuple(p.round(6))
                face.append(vertices.setdefault(key, len(vertices)))
            for j in range(n - 1):
                for i in range(n - 1):
                    a = j * n + i
                    for indices in [(a, a + 1, a + n), (a + 1, a + n + 1, a + n)]:
                        triangles.append([(face[k], k) for k in indices])

    points = np.array([shape(np.array(key)) for key in vertices])
    normals = np.zeros_like(points)
    edges = Counter()
    for (a, _), (b, _), (c, _) in triangles:
        cross = np.cross(points[b] - points[a], points[c] - points[a])
        assert cross @ points[a] > 0
        normals[[a, b, c]] += cross / np.linalg.norm(cross)
        edges.update([(a, b), (b, c), (c, a)])
    assert all(count == edges[b, a] == 1 for (a, b), count in edges.items())
    assert np.allclose(points.min(axis=0), -0.5) and np.allclose(points.max(axis=0), 0.5)
    normals /= np.linalg.norm(normals, axis=1, keepdims=True)

    with OUT.open("w") as out:
        print("o Carton", file=out)
        for token, rows in [("v", points), ("vt", uv), ("vn", normals)]:
            for row in rows:
                print(token, *(f"{t:.7f}" for t in row), file=out)
        for tri in triangles:
            print("f", *(f"{i+1}/{k+1}/{i+1}" for i, k in tri), file=out)


if __name__ == "__main__":
    main()
