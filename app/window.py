import ctypes

from PySide6.QtCore import QPointF, QRectF, QSettings, QSize, Qt
from PySide6.QtGui import QAction, QColor, QFont, QFontMetricsF, QIcon, QPainter, QPainterPath, QPen
from PySide6.QtWidgets import QAbstractButton, QApplication, QMenu, QSystemTrayIcon, QWidget

import theme

BACKDROPS = (0.0, 0.45, 0.85)
FONT_SIZES = (20, 24, 28, 34, 40, 48)
HEADER_PX = 40
EDGE_PX = 10
KEEP_LINES = 50
WDA_NONE, WDA_EXCLUDEFROMCAPTURE = 0x0, 0x11


class IconButton(QAbstractButton):
    """A flat icon drawn in code. The tooltip is also its accessible name."""

    def __init__(self, parent: QWidget, kind: str, tip: str, action):
        super().__init__(parent)
        self.kind = kind
        self.setFixedSize(30, 28)
        self.setCursor(Qt.PointingHandCursor)
        self.set_tip(tip)
        self.clicked.connect(action)

    def set_tip(self, tip: str):
        self.setToolTip(tip)
        self.setAccessibleName(tip)

    def paintEvent(self, _):
        p = QPainter(self)
        p.setRenderHint(QPainter.Antialiasing)
        active = self.underMouse() or self.hasFocus()
        colour = theme.AMBER if active else theme.TEXT
        p.setPen(QPen(colour, 2, Qt.SolidLine, Qt.RoundCap, Qt.RoundJoin))
        c = QPointF(self.width() / 2, self.height() / 2)
        if self.kind == "close":
            p.drawLine(c + QPointF(-5, -5), c + QPointF(5, 5))
            p.drawLine(c + QPointF(-5, 5), c + QPointF(5, -5))
        elif self.kind == "backdrop":
            box = QRectF(c.x() - 8, c.y() - 6, 16, 12)
            p.drawRect(box)
            p.fillRect(QRectF(box.left(), box.center().y(), 16, 6), colour)
        elif self.kind in ("smaller", "larger"):
            p.setFont(QFont(self.font().family(), 13 if self.kind == "smaller" else 19))
            p.drawText(self.rect(), Qt.AlignCenter, "A")
        elif self.kind in ("hidden", "shown"):
            eye = QPainterPath(c + QPointF(-9, 0))
            eye.quadTo(c + QPointF(0, -11), c + QPointF(9, 0))
            eye.quadTo(c + QPointF(0, 11), c + QPointF(-9, 0))
            p.drawPath(eye)
            p.setBrush(colour)
            p.drawEllipse(c, 2, 2)
            if self.kind == "hidden":
                p.drawLine(c + QPointF(-8, 8), c + QPointF(8, -8))


class CaptionWindow(QWidget):
    def __init__(self, icon: QIcon):
        super().__init__(None, Qt.FramelessWindowHint | Qt.WindowStaysOnTopHint)
        self.setAttribute(Qt.WA_TranslucentBackground)
        self.setMouseTracking(True)
        self.setWindowTitle("Live Captions")
        self.setWindowIcon(icon)
        self.setMinimumSize(420, 130)
        self.settings = QSettings("dreadwing5", "Live Captions")
        self.backdrop = min(self.settings.value("backdrop", 0, int), len(BACKDROPS) - 1)
        self.size_index = min(self.settings.value("font_size", 2, int), len(FONT_SIZES) - 1)
        self.in_recordings = self.settings.value("in_recordings", False, bool)
        self.hovered, self.state, self.partial, self.lines = False, "", "", []

        self.eye = IconButton(self, "hidden", "", lambda: self.set_in_recordings(not self.in_recordings))
        self.buttons = [
            IconButton(self, "smaller", "Smaller text", lambda: self.change_size(-1)),
            IconButton(self, "larger", "Larger text", lambda: self.change_size(1)),
            IconButton(self, "backdrop", "Change background", self.next_backdrop),
            self.eye,
            IconButton(self, "close", "Close", QApplication.quit),
        ]
        self._build_tray(icon)
        self._show_buttons()
        if not self.restoreGeometry(self.settings.value("geometry", b"")):
            area = QApplication.primaryScreen().availableGeometry()
            size = QSize(min(900, area.width() - 40), 210)
            self.setGeometry(area.center().x() - size.width() // 2, area.bottom() - size.height() - 30,
                             size.width(), size.height())

    def _build_tray(self, icon: QIcon):
        self.tray = QSystemTrayIcon(icon, self)
        self.tray.setToolTip("Live Captions")
        menu = self.tray_menu = QMenu()
        self.recordings_action = QAction("Show in recordings", menu, checkable=True)
        self.recordings_action.triggered.connect(self.set_in_recordings)
        self.click_through_action = QAction("Let clicks pass through", menu, checkable=True)
        self.click_through_action.triggered.connect(self.set_click_through)
        menu.addActions([self.recordings_action, self.click_through_action])
        menu.addSeparator()
        menu.addAction("Quit", QApplication.quit)
        self.tray.setContextMenu(menu)
        self.tray.show()

    def save(self):
        for key, value in (("geometry", self.saveGeometry()), ("backdrop", self.backdrop),
                           ("font_size", self.size_index), ("in_recordings", self.in_recordings)):
            self.settings.setValue(key, value)

    def set_state(self, text: str):
        self.state = text
        self.tray.setToolTip(f"Live Captions: {text}")
        self.update()

    def set_partial(self, text: str):
        self.partial = text
        self.update()

    def add_final(self, text: str):
        self.lines = [*self.lines, text][-KEEP_LINES:]
        self.partial = ""
        self.update()

    def change_size(self, step: int):
        self.size_index = max(0, min(len(FONT_SIZES) - 1, self.size_index + step))
        self.update()

    def next_backdrop(self):
        self.backdrop = (self.backdrop + 1) % len(BACKDROPS)
        self.update()

    def set_click_through(self, on: bool):
        self.setWindowFlag(Qt.WindowTransparentForInput, on)
        self.hovered = False
        self._show_buttons()
        self.show()

    def set_in_recordings(self, on: bool):
        self.in_recordings = on
        self._apply_capture()

    def _apply_capture(self):
        mode = WDA_NONE if self.in_recordings else WDA_EXCLUDEFROMCAPTURE
        ok = ctypes.windll.user32.SetWindowDisplayAffinity(ctypes.c_void_p(int(self.winId())), mode)
        if not ok:
            self.in_recordings = True
        self.recordings_action.setChecked(self.in_recordings)
        self.eye.kind = "shown" if self.in_recordings else "hidden"
        self.eye.set_tip("Visible in recordings" if self.in_recordings else "Hidden from recordings")
        self.eye.update()

    def _show_buttons(self):
        for b in self.buttons:
            b.setVisible(self.hovered)

    def showEvent(self, _):
        self._apply_capture()

    def enterEvent(self, _):
        self.hovered = True
        self._show_buttons()
        self.update()

    def leaveEvent(self, _):
        self.hovered = False
        self._show_buttons()
        self.update()

    def resizeEvent(self, _):
        x = self.width() - 12
        for b in reversed(self.buttons):
            x -= b.width() + 2
            b.move(x, 8)

    def _edges(self, pos: QPointF) -> Qt.Edge:
        edges = Qt.Edge(0)
        if pos.x() < EDGE_PX:
            edges |= Qt.LeftEdge
        elif pos.x() > self.width() - EDGE_PX:
            edges |= Qt.RightEdge
        if pos.y() < EDGE_PX:
            edges |= Qt.TopEdge
        elif pos.y() > self.height() - EDGE_PX:
            edges |= Qt.BottomEdge
        return edges

    def mouseMoveEvent(self, e):
        edges = self._edges(e.position())
        if edges in (Qt.LeftEdge | Qt.TopEdge, Qt.RightEdge | Qt.BottomEdge):
            self.setCursor(Qt.SizeFDiagCursor)
        elif edges in (Qt.RightEdge | Qt.TopEdge, Qt.LeftEdge | Qt.BottomEdge):
            self.setCursor(Qt.SizeBDiagCursor)
        elif edges & (Qt.LeftEdge | Qt.RightEdge):
            self.setCursor(Qt.SizeHorCursor)
        elif edges & (Qt.TopEdge | Qt.BottomEdge):
            self.setCursor(Qt.SizeVerCursor)
        else:
            self.setCursor(Qt.ArrowCursor)

    def mousePressEvent(self, e):
        if e.button() != Qt.LeftButton:
            return
        if edges := self._edges(e.position()):
            self.windowHandle().startSystemResize(edges)
        else:
            self.windowHandle().startSystemMove()

    def paintEvent(self, _):
        p = QPainter(self)
        p.setRenderHint(QPainter.Antialiasing)
        # NOTE: Windows sends clicks straight through fully transparent pixels, so keep them barely visible.
        p.fillRect(self.rect(), QColor(0, 0, 0, 1))
        self._paint_panel(p)
        if self.hovered or self.state != "Listening":
            self._paint_status(p)
        self._paint_captions(p)

    def _paint_panel(self, p: QPainter):
        alpha = max(BACKDROPS[self.backdrop], 0.55 if self.hovered else 0)
        if not alpha:
            return
        r = QRectF(self.rect()).adjusted(2, 2, -2, -2)
        fill = QColor(theme.BACKGROUND)
        fill.setAlphaF(alpha)
        p.fillPath(theme.cut_corner_path(r, 16), fill)
        if self.hovered:
            p.setPen(QPen(theme.BORDER, 1.5))
            p.drawPath(theme.cut_corner_path(r, 16))
            p.setPen(QPen(theme.AMBER, 3))
            p.drawPolyline([QPointF(r.left(), r.top() + 34), QPointF(r.left(), r.top() + 16),
                            QPointF(r.left() + 16, r.top()), QPointF(r.left() + 34, r.top())])
            p.drawPolyline([QPointF(r.right(), r.bottom() - 34), QPointF(r.right(), r.bottom() - 16),
                            QPointF(r.right() - 16, r.bottom()), QPointF(r.right() - 34, r.bottom())])

    def _paint_status(self, p: QPainter):
        listening = self.state == "Listening"
        p.setPen(QPen(theme.OUTLINE, 2))
        p.setBrush(theme.BLUE if listening else theme.AMBER)
        p.drawEllipse(QPointF(30, 22), 5, 5)
        p.setBrush(Qt.NoBrush)
        font = QFont(self.font())
        font.setPixelSize(17)
        self._outlined(p, font, QPointF(43, 28), self.state, theme.TEXT, 3)

    def _paint_captions(self, p: QPainter):
        font = QFont(self.font())
        font.setPixelSize(FONT_SIZES[self.size_index])
        metrics = QFontMetricsF(font)
        step = metrics.height() * 1.02
        y = self.height() - 16 - metrics.descent()
        blocks = [(self.partial, theme.BLUE)] if self.partial else []
        blocks += [(t, theme.TEXT if i == 0 else theme.MUTED) for i, t in enumerate(reversed(self.lines))]
        for text, colour in blocks:
            for line in reversed(self._wrap(text, metrics, self.width() - 48)):
                if y - metrics.ascent() < HEADER_PX:
                    return
                self._outlined(p, font, QPointF(24, y), line, colour, 5)
                y -= step

    @staticmethod
    def _wrap(text: str, metrics: QFontMetricsF, width: float) -> list[str]:
        lines = [""]
        for word in text.split():
            joined = f"{lines[-1]} {word}".strip()
            if lines[-1] and metrics.horizontalAdvance(joined) > width:
                lines.append(word)
            else:
                lines[-1] = joined
        return lines

    @staticmethod
    def _outlined(p: QPainter, font: QFont, at: QPointF, text: str, colour: QColor, outline: float):
        path = QPainterPath()
        path.addText(at, font, text)
        p.strokePath(path, QPen(theme.OUTLINE, outline, Qt.SolidLine, Qt.RoundCap, Qt.RoundJoin))
        p.fillPath(path, colour)
