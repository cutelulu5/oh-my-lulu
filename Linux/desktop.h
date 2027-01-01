#pragma once
#include <QImage>
#include <QPoint>
#include <QRect>
#include <QScreen>
#include <QVector>
#include <xcb/shape.h>

// All callbacks run synchronously on the Qt GUI thread. Keep these values in
// sync with QtHost.cs. The pointer is borrowed for the duration of the call.
using Dispatch = int (*)(void *, int, int, int, const void *);
extern Dispatch dispatch;
enum Event {
    Tick = 1, RestorePet, TrayClick, ExitPet, LayoutChanged, CloseLayer,
    PanelLeave, PanelWheel, PanelKey, PanelEdit, PanelBlur, PlannerEvent,
    MouseMove = 0x200, LeftDown = 0x201, LeftUp = 0x202, RightDown = 0x204, RightUp = 0x205, Ungrab = 0x215
};

namespace XDesktop {
    bool start();
    void stop();
    bool compositing();
    bool hasIdleClock();
    void skipTaskbar(xcb_window_t window);
    void applyShape(xcb_window_t window, const QImage &image, bool passive);
    QScreen *screenAt(QPoint native);
    QRect toLogical(const QRect &native);
}
