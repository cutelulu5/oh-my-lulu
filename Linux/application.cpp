#include "desktop.h"
#include <QApplication>
#include <QFontDatabase>
#include <QLocalServer>
#include <QLocalSocket>
#include <QLockFile>
#include <QMenu>
#include <QScreen>
#include <QStandardPaths>
#include <QSystemTrayIcon>
#include <QTimer>
#include <QThread>
#include <memory>

Dispatch dispatch = nullptr;
namespace {
QApplication *application;
QTimer *timer;
QSystemTrayIcon *tray;
QMenu *trayMenu;
std::unique_ptr<QLockFile> instance;
std::unique_ptr<QLocalServer> listener;

int startInstance() {
    // The socket only means "show yourself". No commands, paths or data
    // are accepted from another instance, even on a shared computer.
    QString base = QStandardPaths::writableLocation(QStandardPaths::RuntimeLocation);
    if (base.isEmpty()) { qWarning("找不到用户运行目录，请检查 XDG_RUNTIME_DIR。"); return -1; }
    const QString name = base+"/oh-my-lulu";
    instance.reset(new QLockFile(name+".lock"));
    if (!instance->tryLock(0)) {
        if (instance->error()!=QLockFile::LockFailedError) {
            qWarning("无法创建本地锁，请检查用户运行目录的权限。");
            return -1;
        }
        // The first instance can still be between locking and listening.
        for (int i=0;i<10;++i) {
            QLocalSocket peer;
            peer.connectToServer(name);
            if (peer.waitForConnected(100)) { peer.disconnectFromServer(); return 0; }
            QThread::msleep(50);
        }
        qWarning("启动中的桌宠还没有响应，请稍后重试。");
        return -1;
    }
    listener.reset(new QLocalServer);
    listener->setSocketOptions(QLocalServer::UserAccessOption);
    QLocalServer::removeServer(name);
    if (!listener->listen(name)) {
        qWarning("无法创建本地唤回入口。");
        return -1;
    }
    QObject::connect(listener.get(), &QLocalServer::newConnection, [] {
        while (auto *peer = listener->nextPendingConnection()) {
            peer->close();
            peer->deleteLater();
            dispatch(nullptr,RestorePet,0,0,nullptr);
        }
    });
    return 1;
}

void watchScreen(QScreen *screen) {
    auto resize = [] { dispatch(nullptr,LayoutChanged,0,0,nullptr); };
    QObject::connect(screen,&QScreen::availableGeometryChanged,resize);
    QObject::connect(screen,&QScreen::geometryChanged,resize);
    QObject::connect(screen,&QScreen::logicalDotsPerInchChanged,resize);
}
}

extern "C" {
// mode 0 is a normal launch, 1 is a short live display check, 2 renders
// offscreen for packaging and tests. The latter two never own the login socket.
int qtInit(Dispatch handler, int mode) {
    dispatch=handler;
    static int argc=1;
    static char name[]="oh-my-lulu";
    static char *argv[]={name,nullptr};
    if (mode!=2 && !XDesktop::start()) {
        std::fprintf(stderr,"无法打开支持 SHAPE 1.1 的 X11 桌面，请检查 DISPLAY 和当前会话。\n");
        return -1;
    }
    qputenv("QT_QPA_PLATFORM",mode==2 ? "offscreen" : "xcb");
    QApplication::setAttribute(Qt::AA_EnableHighDpiScaling);
    QApplication::setAttribute(Qt::AA_UseHighDpiPixmaps);
    application=new QApplication(argc,argv);
    // Keep spin controls and drop-downs consistent with the planner styling
    // even if the desktop theme reserves wider button margins.
    QApplication::setStyle("Fusion");
    application->setQuitOnLastWindowClosed(false);
    application->setApplicationDisplayName("Oh My Lulu 噜噜桌宠");
    application->setDesktopFileName("oh-my-lulu");
    if (QFontDatabase().families().contains("Noto Sans CJK SC")) {
        QFont font=application->font();
        font.setFamily("Noto Sans CJK SC");
        application->setFont(font);
    }
    if (mode==0) { int state=startInstance(); if (state!=1) return state; }
    timer=new QTimer(application);
    timer->setTimerType(Qt::PreciseTimer);
    QObject::connect(timer,&QTimer::timeout,[] { dispatch(nullptr,Tick,0,0,nullptr); });
    for (auto *screen : application->screens()) watchScreen(screen);
    QObject::connect(application,&QGuiApplication::screenAdded,[](QScreen *s) {
        watchScreen(s);
        dispatch(nullptr,LayoutChanged,0,0,nullptr);
    });
    QObject::connect(application,&QGuiApplication::screenRemoved,[] {
        dispatch(nullptr,LayoutChanged,0,0,nullptr);
    });
    return 1;
}
void qtFinish() {
    listener.reset();
    instance.reset();
    delete tray;
    delete trayMenu;
    delete application;
    XDesktop::stop();
}
int qtRun() { return application->exec(); }
void qtQuit() { application->quit(); }
void qtTimer(int ms) {
    if (!ms) timer->stop();
    else if (!timer->isActive() || timer->interval()!=ms) timer->start(ms);
}
int doubleClickMs() { return application->doubleClickInterval(); }
void trayCreate() {
    tray = new QSystemTrayIcon;
    trayMenu = new QMenu;
    trayMenu->addAction("打开面板",[] { dispatch(nullptr,TrayClick,1,0,nullptr); });
    trayMenu->addAction("显示桌宠并关闭穿透",[] { dispatch(nullptr,RestorePet,0,0,nullptr); });
    trayMenu->addSeparator();
    trayMenu->addAction("退出",[] { dispatch(nullptr,ExitPet,0,0,nullptr); });
    tray->setContextMenu(trayMenu);
    QObject::connect(tray,&QSystemTrayIcon::activated,[](QSystemTrayIcon::ActivationReason reason) {
        if (reason==QSystemTrayIcon::Trigger) dispatch(nullptr,TrayClick,0,0,nullptr);
    });
}
void trayUpdate(QImage *portrait, const char *caption) {
    if (!tray) return;
    QIcon icon(QPixmap::fromImage(portrait->scaled(128,128,Qt::KeepAspectRatio,Qt::SmoothTransformation)));
    QApplication::setWindowIcon(icon);
    tray->setIcon(icon);
    tray->setToolTip(QString::fromUtf8(caption));
    tray->show();
}
void trayWarn(const char *message) {
    qWarning("%s",message);
    if (tray) tray->showMessage("噜噜桌宠",QString::fromUtf8(message),QSystemTrayIcon::Warning,4000);
}
void displayInfo() {
    auto *s=QGuiApplication::primaryScreen();
    auto area=s->availableGeometry().size()*s->devicePixelRatio();
    std::printf("Qt %s, %s, work area %dx%d px, scale %.2f, logical DPI %.1f, compositor %s, tray %s, idle clock %s\n",
        qVersion(),qPrintable(QGuiApplication::platformName()),area.width(),area.height(),
        s->devicePixelRatio(),s->logicalDotsPerInch(),XDesktop::compositing() ? "yes" : "no",
        QSystemTrayIcon::isSystemTrayAvailable() ? "yes" : "no",XDesktop::hasIdleClock() ? "yes" : "no");
}
}
