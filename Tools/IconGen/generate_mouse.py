from pathlib import Path
from xml.etree import ElementTree

HERE = Path(__file__).resolve().parent
OUTPUT = HERE.parents[1] / "Assets/Game/Guides/mouse.svg"


def path(name):
    return ElementTree.parse(HERE / "originals" / f"{name}.svg").find("{*}path").attrib["d"]


# Remove the left button cutout and restart the body at its absolute position.
outline, right, left, body = path("mouse").split("Zm", 3)
assert left.startswith("-240 0") and body.startswith("200 440")
mouse = outline + "Zm" + right + "ZM480-160" + body.removeprefix("200 440")

# Leave a gap behind the mouse on both sides of the rotation arrow.
start, tail = path("360").split("q0-83", 1)
end = tail.split("T160-480", 1)[1]
arrow = (start + "Q80-588 270-650V-566Q160-530 160-480" + end
         + "M690-650Q880-588 880-480q0 62-66.5 111T640-296v-82"
           "q77-20 118.5-49.5T800-480Q800-530 690-566Z")

OUTPUT.write_text(f'''<svg xmlns="http://www.w3.org/2000/svg" width="960" height="960" viewBox="0 0 960 960">
  <!-- Modified Google Material Symbols (Apache 2.0): filled left button and reshaped 360 arrow. -->
  <path fill="#ffffff" transform="translate(192 584) scale(0.6)" d="{mouse}"/>
  <path fill="#ffffff" transform="translate(0 1070)" d="{arrow}"/>
</svg>
''')
