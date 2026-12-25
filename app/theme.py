from pathlib import Path

from PySide6.QtCore import QPointF, QRectF
from PySide6.QtGui import QColor, QPainterPath

ASSETS = Path(__file__).parent / "assets"

# NOTE: Copied from Space Kickers' Theme.uss, so both apps look related.
BACKGROUND = QColor("#0b1020")
AMBER = QColor("#f2b03d")
BLUE = QColor("#73abff")
MUTED = QColor("#a8b8d6")
TEXT = QColor("#f7faff")
OUTLINE = QColor("#050814")
BORDER = QColor("#4d73c7")


def cut_corner_path(r: QRectF, cut: float) -> QPainterPath:
    """A rectangle with its top-left and bottom-right corners cut."""
    p = QPainterPath(QPointF(r.left() + cut, r.top()))
    for x, y in ((r.right(), r.top()), (r.right(), r.bottom() - cut), (r.right() - cut, r.bottom()),
                 (r.left(), r.bottom()), (r.left(), r.top() + cut)):
        p.lineTo(x, y)
    p.closeSubpath()
    return p
