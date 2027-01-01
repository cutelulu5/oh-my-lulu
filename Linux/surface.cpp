#include "desktop.h"
#include <QApplication>
#include <QCloseEvent>
#include <QIntValidator>
#include <QKeyEvent>
#include <QLineEdit>
#include <QMouseEvent>
#include <QPainter>
#include <QTimer>
#include <QWidget>
#include <QWindow>

namespace {
class Surface final : public QWidget {
    const bool panel;
    bool passive;
    bool onTop=true;
    bool closed=false;
    QImage frame;
    QLineEdit *editor=nullptr;
    int opacity=255;
    int send(int event,int x=0,int y=0) {
        return closed ? 0 : dispatch(this,event,x,y,nullptr);
    }
    void refreshShape() {
        if (isVisible() && !closed && !frame.isNull())
            XDesktop::applyShape(winId(),frame,passive);
    }
    void finishEdit(bool save) {
        if (!editor) return;
        auto *field=editor;
        editor=nullptr;
        bool valid=false;
        const bool text=!field->validator();
        const auto value=field->text().toInt(&valid);
        const auto input=field->text().toUtf8();
        field->hide();
        field->deleteLater();
        if (save && text && !closed) dispatch(this,PanelEdit,0,0,input.constData());
        else if (save && valid) send(PanelEdit,value);
    }
public:
    Surface(const char *title,bool menu,bool pass,Surface *owner)
        : QWidget(nullptr,Qt::Tool | Qt::FramelessWindowHint | Qt::NoDropShadowWindowHint),
          panel(menu),passive(pass) {
        setWindowTitle(QString::fromUtf8(title));
        setAttribute(Qt::WA_TranslucentBackground);
        setAttribute(Qt::WA_ShowWithoutActivating,!panel);
        setAttribute(Qt::WA_X11DoNotAcceptFocus,!panel);
        setWindowFlag(Qt::WindowDoesNotAcceptFocus,!panel);
        setWindowFlag(Qt::WindowStaysOnTopHint);
        setMouseTracking(panel);
        setCursor(Qt::PointingHandCursor);
        setFocusPolicy(panel ? Qt::StrongFocus : Qt::NoFocus);
        if (owner) {
            owner->winId();
            winId();
            windowHandle()->setTransientParent(owner->windowHandle());
        }
    }
    void drop() {
        closed=true;
        hide();
        deleteLater(); // A panel can close itself during a button event.
    }
    void present(QImage *img,int x,int y,int alpha) {
        // QImage is implicitly shared. The next draw detaches its pixel buffer,
        // so expose events always see a complete, immutable frame.
        frame=*img;
        opacity=alpha;
        QRect target=XDesktop::toLogical(QRect(QPoint(x,y),frame.size()));
        if (geometry()!=target) setGeometry(target);
        refreshShape();
        update();
    }
    void position(int x,int y) {
        move(XDesktop::toLogical(QRect(QPoint(x,y),frame.size())).topLeft());
    }
    void pointer(int event,QMouseEvent *e) {
        const auto p=(e->localPos()*devicePixelRatioF()).toPoint();
        send(event,p.x(),p.y());
    }
    void passThrough(bool value) {
        if (passive==value) return;
        passive=value;
        refreshShape();
    }
    void top(bool value) {
        if (onTop==value) return;
        onTop=value;
        // Recreating a QWidget would lose its X11 input region and the
        // relation to the effects window. Update the native window in place.
        if (windowHandle()) windowHandle()->setFlag(Qt::WindowStaysOnTopHint,value);
        else setWindowFlag(Qt::WindowStaysOnTopHint,value);
    }
    void edit(int x,int y,int w,int h,int n,const char *initial=nullptr,int limit=3) {
        finishEdit(true);
        editor=new QLineEdit(initial ? QString::fromUtf8(initial) : QString::number(n),this);
        editor->setMaxLength(limit);
        if (!initial) editor->setValidator(new QIntValidator(0,999,editor));
        editor->setAlignment(Qt::AlignCenter);
        const auto d=devicePixelRatioF();
        editor->setGeometry(QRect(QPoint(x,y)/d,QSize(w,h)/d));
        editor->setStyleSheet(QString("QLineEdit{background:#ffe8c8;color:#ad4309;border:1px solid #e17b37;"
                                      "border-radius:6px;font-weight:bold;font-size:%1px;}").arg(qRound(h*.55/d)));
        editor->setAccessibleName(initial && limit>7 ? "皮肤名称" : "输入数值");
        editor->installEventFilter(this);
        connect(editor,&QLineEdit::editingFinished,this,[this]{finishEdit(true);});
        editor->show();
        editor->setFocus();
        editor->selectAll();
    }
protected:
    void showEvent(QShowEvent *e) override {
        if (!e->spontaneous()) XDesktop::skipTaskbar(winId());
        QWidget::showEvent(e);
        QTimer::singleShot(0,this,[this]{refreshShape();});
    }
    void paintEvent(QPaintEvent *) override {
        QPainter p(this);
        p.setCompositionMode(QPainter::CompositionMode_Source);
        p.fillRect(rect(),Qt::transparent);
        if (XDesktop::compositing()) p.setOpacity(opacity/255.0);
        p.scale(1/devicePixelRatioF(),1/devicePixelRatioF());
        p.drawImage(0,0,frame);
    }
    void mousePressEvent(QMouseEvent *e) override {
        if (panel) finishEdit(true);
        if (e->button()==Qt::LeftButton) pointer(LeftDown,e);
        if (!panel && e->button()==Qt::RightButton) pointer(RightDown,e);
    }
    void mouseDoubleClickEvent(QMouseEvent *e) override { mousePressEvent(e); }
    void mouseMoveEvent(QMouseEvent *e) override { pointer(MouseMove,e); }
    void mouseReleaseEvent(QMouseEvent *e) override {
        if (e->button()==Qt::LeftButton) pointer(LeftUp,e);
        if (e->button()==Qt::RightButton) pointer(RightUp,e);
    }
    void leaveEvent(QEvent *) override { if (panel) send(PanelLeave); }
    void wheelEvent(QWheelEvent *e) override {
        if (panel) send(PanelWheel,e->angleDelta().y() ? e->angleDelta().y() : e->pixelDelta().y());
    }
    void keyPressEvent(QKeyEvent *e) override {
        if (!panel || !send(PanelKey,e->key(),bool(e->modifiers() & Qt::ShiftModifier)))
            QWidget::keyPressEvent(e);
    }
    bool eventFilter(QObject *source,QEvent *e) override {
        if (source==editor && e->type()==QEvent::KeyPress && static_cast<QKeyEvent *>(e)->key()==Qt::Key_Escape) {
            finishEdit(false);
            return true;
        }
        return QWidget::eventFilter(source,e);
    }
    bool event(QEvent *e) override {
        if (e->type()==QEvent::WindowDeactivate && panel) {
            finishEdit(true);
            send(PanelBlur);
        } else if (e->type()==QEvent::UngrabMouse) send(Ungrab);
        return QWidget::event(e);
    }
    void closeEvent(QCloseEvent *e) override {
        e->ignore();
        send(CloseLayer);
    }
};
}

extern "C" {
Surface *layerCreate(const char *name,Surface *owner,int panel,int passive) {
    return new Surface(name,panel,passive,owner);
}
void layerFree(Surface *s) { s->drop(); }
void layerShow(Surface *s,int v) { s->setVisible(v); }
void layerPass(Surface *s,int v) { s->passThrough(v); }
void layerTop(Surface *s,int v) { s->top(v); }
void layerPresent(Surface *s,QImage *img,int x,int y,int opacity) { s->present(img,x,y,opacity); }
void layerMove(Surface *s,int x,int y) { s->position(x,y); }
void layerGrab(Surface *s,int active) {
    if (active) s->grabMouse();
    else if (QWidget::mouseGrabber()==s) s->releaseMouse();
}
void layerActivate(Surface *s) {
    s->raise();
    s->activateWindow();
    s->setFocus(Qt::ActiveWindowFocusReason);
}
void layerCursor(Surface *s,int cursor) { s->setCursor(Qt::CursorShape(cursor)); }
void layerEdit(Surface *s,int x,int y,int w,int h,int value) { s->edit(x,y,w,h,value); }
void layerEditText(Surface *s,int x,int y,int w,int h,const char *value,int limit) {
    s->edit(x,y,w,h,0,value,limit);
}
}
