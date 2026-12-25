import argparse
import ctypes
import sys

from PySide6.QtCore import QDir, QLockFile
from PySide6.QtGui import QFont, QFontDatabase, QIcon
from PySide6.QtWidgets import QApplication

import theme
from rtx_link import RtxLink
from window import CaptionWindow


def main() -> int:
    ap = argparse.ArgumentParser(description="Live captions for your mic, transcribed on the RTX computer.")
    ap.add_argument("--mic", default="HyperX SoloCast", help="part of the microphone's name")
    ap.add_argument("--test-file", help="play a 16 kHz mono 16-bit WAV instead of the mic, then quit")
    args = ap.parse_args()

    # NOTE: Without its own ID, Windows groups the app under Python and shows Python's taskbar icon.
    ctypes.windll.shell32.SetCurrentProcessExplicitAppUserModelID("dreadwing5.LiveCaptions")
    app = QApplication(sys.argv[:1])
    app.setQuitOnLastWindowClosed(False)
    lock = QLockFile(QDir.temp().filePath("live-captions.lock"))
    if not lock.tryLock(100):
        return 1
    family = QFontDatabase.applicationFontFamilies(
        QFontDatabase.addApplicationFont(str(theme.ASSETS / "Rajdhani-Medium.ttf")))[0]
    app.setFont(QFont(family, 12))

    window = CaptionWindow(QIcon(str(theme.ASSETS / "icon.ico")))
    link = RtxLink(args.mic, args.test_file)
    link.status.connect(window.set_state)
    link.partial.connect(window.set_partial)
    link.final.connect(window.add_final)
    link.finished.connect(app.quit)
    app.aboutToQuit.connect(window.save)
    app.aboutToQuit.connect(link.stop)
    window.show()
    link.start()
    return app.exec()


if __name__ == "__main__":
    sys.exit(main())
