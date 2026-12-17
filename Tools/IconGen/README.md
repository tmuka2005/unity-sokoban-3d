# MouseGuide の生成

`originals/` の Google Material Symbols（[mouse](https://fonts.google.com/icons?selected=Material+Symbols+Outlined:mouse) と [360](https://fonts.google.com/icons?selected=Material+Symbols+Outlined:360)、[Apache License 2.0](../../Licenses/Apache-2.0.txt)）を合成し、左ボタンを塗りつぶす。

1. リポジトリのルートで `uv run --no-project Tools/IconGen/generate_mouse.py` を実行する。
2. Unity の Project で `Assets/Game/Guides/mouse.svg` を選び、**Assets > Bake SDF from Sprite** を実行する。
3. 生成した `mouse.svg` と `mouse_sdf.png`、変更されたインポート設定を一緒にコミットする。

スクリプトは同梱の SVG のパス構造に合わせている。原画を更新するときはパスの分割位置も確認する。
