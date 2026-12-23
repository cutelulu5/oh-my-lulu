#include "desktop.h"
#include <QCoreApplication>
#include <QElapsedTimer>
#include <QGuiApplication>
#include <QScreen>
#include <algorithm>
#include <cstring>
#include <cmath>
#include <memory>
#include <X11/Xlib.h>
#include <X11/extensions/sync.h>

namespace {
xcb_connection_t *connection = nullptr;
xcb_window_t root;
xcb_atom_t compositeManager, activeWindow, processId, windowType, desktopType, normalType, extents, states, fullScreen;
xcb_atom_t skipTaskbarState, skipPagerState;
Display *clockDisplay = nullptr;
XSyncCounter idleCounter = 0;
QElapsedTimer compositionCheck;
bool composed = false;

// Use checked XCB replies for other clients' windows. They may have gone
// away between reading _NET_ACTIVE_WINDOW and asking for the frame geometry.
template <typename T> auto own(T *p) {
    return std::unique_ptr<T, decltype(&std::free)>(p, std::free);
}
xcb_atom_t atom(const QByteArray &name) {
    auto cookie = xcb_intern_atom(connection, false, name.size(), name.constData());
    auto reply = own(xcb_intern_atom_reply(connection, cookie, nullptr));
    return reply ? reply->atom : 0;
}
QVector<uint32_t> property(xcb_window_t win, xcb_atom_t id, xcb_atom_t type) {
    auto cookie = xcb_get_property(connection, false, win, id, type, 0, 32);
    auto reply = own(xcb_get_property_reply(connection, cookie, nullptr));
    if (!reply || reply->format != 32 || reply->type != type) return {};
    auto *p = static_cast<uint32_t *>(xcb_get_property_value(reply.get()));
    return QVector<uint32_t>(p,p+xcb_get_property_value_length(reply.get())/4);
}

// IDLETIME is a duration maintained by the server. Never subscribe to global
// keyboard or pointer events. The extra Xlib connection is for XSync only.
void openClock() {
    clockDisplay = XOpenDisplay(nullptr);
    int major, minor, count;
    if (!clockDisplay || !XSyncInitialize(clockDisplay, &major, &minor)) return;
    auto *counters = XSyncListSystemCounters(clockDisplay, &count);
    if (!counters) return;
    for (int i=0; i<count; ++i)
        if (!std::strcmp(counters[i].name, "IDLETIME")) idleCounter=counters[i].counter;
    XSyncFreeSystemCounterList(counters);
}
}

namespace XDesktop {
bool start() {
    int screen = 0;
    connection = xcb_connect(nullptr,&screen);
    if (xcb_connection_has_error(connection)) return false;
    auto it = xcb_setup_roots_iterator(xcb_get_setup(connection));
    for (int i=0; i<screen && it.rem; ++i) xcb_screen_next(&it);
    if (!it.rem) return false;
    root = it.data->root;
    // SHAPE 1.1 introduced the independent input region. Without it a
    // transparent window could still intercept clicks intended for the desktop.
    auto version = own(xcb_shape_query_version_reply(connection,xcb_shape_query_version(connection),nullptr));
    if (!version || (version->major_version==1 && version->minor_version<1)) return false;
    compositeManager=atom("_NET_WM_CM_S"+QByteArray::number(screen));
    activeWindow=atom("_NET_ACTIVE_WINDOW");
    processId=atom("_NET_WM_PID");
    windowType=atom("_NET_WM_WINDOW_TYPE");
    desktopType=atom("_NET_WM_WINDOW_TYPE_DESKTOP");
    normalType=atom("_NET_WM_WINDOW_TYPE_NORMAL");
    extents=atom("_NET_FRAME_EXTENTS");
    states=atom("_NET_WM_STATE");
    fullScreen=atom("_NET_WM_STATE_FULLSCREEN");
    skipTaskbarState=atom("_NET_WM_STATE_SKIP_TASKBAR");
    skipPagerState=atom("_NET_WM_STATE_SKIP_PAGER");
    openClock();
    return true;
}
void stop() {
    if (clockDisplay) XCloseDisplay(clockDisplay);
    if (connection) xcb_disconnect(connection);
    connection=nullptr;
    clockDisplay=nullptr;
    idleCounter=0;
}
bool hasIdleClock() { return idleCounter!=0; }
bool compositing() {
    if (!compositionCheck.isValid() || compositionCheck.elapsed()>2000) {
        auto reply = own(xcb_get_selection_owner_reply(connection,
            xcb_get_selection_owner(connection,compositeManager),nullptr));
        composed = reply && reply->owner;
        compositionCheck.start();
    }
    return composed;
}

void skipTaskbar(xcb_window_t window) {
    if (!connection || !window) return;
    // KWin can list even Qt::Tool windows. Set the hints before each map,
    // preserving Qt's other states (in particular, always-on-top).
    auto current=property(window,states,XCB_ATOM_ATOM);
    QVector<xcb_atom_t> missing;
    for (auto id : {skipTaskbarState,skipPagerState})
        if (!current.contains(id)) missing.append(id);
    if (missing.isEmpty()) return;
    auto cookie=xcb_change_property_checked(connection,XCB_PROP_MODE_APPEND,window,
        states,XCB_ATOM_ATOM,32,missing.size(),missing.constData());
    // Qt maps the window on a different X connection.
    if (auto error=own(xcb_request_check(connection,cookie)))
        qWarning("Could not set taskbar hints (X11 error %d)",error->error_code);
}

void applyShape(xcb_window_t window, const QImage &image, bool passive) {
    if (!connection || !window || image.isNull()) return;
    bool alpha = compositing();
    QVector<xcb_rectangle_t> rows;
    // Both the rendered frame and X Shape rectangles use device pixels.
    if (!passive || !alpha) {
        rows.reserve(image.height()*2);
        const int threshold = alpha ? 0 : 112;
        for (int y=0; y<image.height(); ++y) {
            auto *line = reinterpret_cast<const QRgb *>(image.constScanLine(y));
            for (int x=0; x<image.width();) {
                while (x<image.width() && qAlpha(line[x])<=threshold) ++x;
                if (x==image.width()) break;
                int left=x;
                while (x<image.width() && qAlpha(line[x])>threshold) ++x;
                if (!rows.isEmpty()) {
                    auto &last=rows.last();
                    if (last.x==left && last.width==x-left && last.y+last.height==y) {
                        ++last.height;
                        continue;
                    }
                }
                rows.append({int16_t(left),int16_t(y),uint16_t(x-left),1});
            }
        }
    }
    auto setRegion = [&](int kind, bool empty) {
        xcb_shape_rectangles(connection,XCB_SHAPE_SO_SET,kind,XCB_CLIP_ORDERING_UNSORTED,
                             window,0,0,empty ? 0 : rows.size(),rows.constData());
    };
    if (!alpha) setRegion(XCB_SHAPE_SK_BOUNDING,false);
    else xcb_shape_mask(connection,XCB_SHAPE_SO_SET,XCB_SHAPE_SK_BOUNDING,window,0,0,XCB_NONE);
    setRegion(XCB_SHAPE_SK_INPUT,passive);
    xcb_flush(connection);
}

// The shared renderer, geometry and input map all use native pixels. Convert
// at the QWidget boundary only, keeping fractional-scale labels and edges sharp.
QScreen *screenAt(QPoint native) {
    for (QScreen *s : QGuiApplication::screens())
        if (QRect(s->geometry().topLeft(),s->size()*s->devicePixelRatio()).contains(native)) return s;
    return QGuiApplication::primaryScreen();
}
QRect toLogical(const QRect &native) {
    auto *s=screenAt(native.center());
    const auto p=s->geometry().topLeft();
    qreal d=s->devicePixelRatio();
    return QRect(p+(native.topLeft()-p)/d,
                 QSize(std::ceil(native.width()/d),std::ceil(native.height()/d)));
}
}

extern "C" void cursorPosition(int *x,int *y) {
    auto reply=own(xcb_query_pointer_reply(connection,xcb_query_pointer(connection,root),nullptr));
    *x=reply ? reply->root_x : 0;
    *y=reply ? reply->root_y : 0;
}
extern "C" float screenRect(int primary,int x,int y,int *out) {
    auto *s=primary ? QGuiApplication::primaryScreen() : XDesktop::screenAt(QPoint(x,y));
    const auto origin=s->geometry().topLeft();
    const auto area=s->availableGeometry();
    qreal d=s->devicePixelRatio();
    QRect(origin+(area.topLeft()-origin)*d,area.size()*d).getRect(out,out+1,out+2,out+3);
    QRect(origin,s->size()*d).getRect(out+4,out+5,out+6,out+7);
    return qBound(1.0,d*s->logicalDotsPerInch()/96.0,4.0);
}

extern "C" double idleSeconds() {
    XSyncValue idle;
    if (!idleCounter || !XSyncQueryCounter(clockDisplay,idleCounter,&idle)) return 0;
    return (XSyncValueHigh32(idle)*4294967296.0+XSyncValueLow32(idle))/1000.0;
}

// A zero return means that no eligible window is active. For desktop focus
// only the identifier is returned, so walking can still be scheduled.
extern "C" uintptr_t foreground(int *x,int *y,int *w,int *h) {
    *x=*y=*w=*h=0;
    if (!connection) return 0;
    auto win=property(root,activeWindow,XCB_ATOM_WINDOW).value(0);
    if (!win || win==root) return root;
    auto kind=property(win,windowType,XCB_ATOM_ATOM).value(0);
    if (kind==desktopType) return win;
    if ((kind && kind!=normalType) || property(win,processId,XCB_ATOM_CARDINAL).value(0)==QCoreApplication::applicationPid()
        || property(win,states,XCB_ATOM_ATOM).contains(fullScreen)) return 0;
    auto box=own(xcb_get_geometry_reply(connection,xcb_get_geometry(connection,win),nullptr));
    auto point=own(xcb_translate_coordinates_reply(connection,xcb_translate_coordinates(connection,win,root,0,0),nullptr));
    if (!box || !point || !point->same_screen) return 0;
    auto frame=property(win,extents,XCB_ATOM_CARDINAL);
    QRect rect(point->dst_x,point->dst_y,box->width,box->height);
    if (frame.size()==4 && *std::max_element(frame.begin(),frame.end())<512)
        rect.adjust(-int(frame[0]),-int(frame[2]),int(frame[1]),int(frame[3]));
    rect.getRect(x,y,w,h);
    return win;
}
