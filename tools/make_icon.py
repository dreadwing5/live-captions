"""Draws app/assets/icon.ico and icon.png. Run it again after changing the drawing."""
import struct
import sys
from pathlib import Path

from PySide6.QtCore import QBuffer, QPointF, QRectF, Qt
from PySide6.QtGui import QColor, QGuiApplication, QImage, QPainter, QPainterPath, QPen, QPolygonF

sys.path.insert(0, str(Path(__file__).parents[1] / "app"))
import theme

SIZES = (16, 24, 32, 48, 64, 128, 256)
# NOTE: The two ship blues and the engine orange, sampled by eye from the Space Kickers icon.
SHIP, SHIP_SHADE, ENGINE, ENGINE_SHADE = (QColor(c) for c in ("#4a8fd6", "#2f69ad", "#f5912b", "#c9681a"))


def draw(size: int) -> QImage:
    img = QImage(size, size, QImage.Format_ARGB32)
    img.fill(Qt.transparent)
    p = QPainter(img)
    p.setRenderHint(QPainter.Antialiasing)
    p.scale(size / 256, size / 256)
    p.fillPath(theme.cut_corner_path(QRectF(4, 4, 248, 248), 44), theme.BACKGROUND)
    bubble = theme.cut_corner_path(QRectF(34, 48, 188, 122), 28)
    tail = QPainterPath()
    tail.addPolygon(QPolygonF([QPointF(66, 160), QPointF(118, 160), QPointF(66, 214)]))
    tail.closeSubpath()
    shape = bubble.united(tail)
    p.fillPath(shape, SHIP)
    p.save()
    p.setClipPath(shape)
    p.fillRect(QRectF(0, 132, 256, 124), SHIP_SHADE)
    p.restore()
    outline = QPen(theme.OUTLINE, 14 if size <= 32 else 9, Qt.SolidLine, Qt.RoundCap, Qt.MiterJoin)
    p.strokePath(shape, outline)
    for x, y, w in ((64, 76, 128), (64, 116, 84)):
        bar = QRectF(x, y, w, 24)
        p.fillRect(bar, ENGINE)
        p.fillRect(QRectF(x, y + 15, w, 9), ENGINE_SHADE)
        if size > 32:
            p.setPen(QPen(theme.OUTLINE, 6, Qt.SolidLine, Qt.SquareCap, Qt.MiterJoin))
            p.drawRect(bar)
    p.end()
    return img


def png(img: QImage) -> bytes:
    b = QBuffer()
    b.open(QBuffer.WriteOnly)
    img.save(b, "PNG")
    return bytes(b.data())


app = QGuiApplication(sys.argv)
images = [png(draw(s)) for s in SIZES]
offset, entries = 6 + 16 * len(SIZES), b""
for s, data in zip(SIZES, images):
    entries += struct.pack("<BBBBHHII", s % 256, s % 256, 0, 0, 1, 32, len(data), offset)
    offset += len(data)
(theme.ASSETS / "icon.ico").write_bytes(struct.pack("<HHH", 0, 1, len(SIZES)) + entries + b"".join(images))
(theme.ASSETS / "icon.png").write_bytes(images[-1])
