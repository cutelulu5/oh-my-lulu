#include <QGuiApplication>
#include <QImage>
#include <QPainter>
#include <QPainterPath>

namespace {
QPen stroke(unsigned color, float width) {
    return QPen(QColor::fromRgba(color), width, Qt::SolidLine, Qt::RoundCap, Qt::RoundJoin);
}
QFont labelFont(float size, int bold) {
    QFont font = QGuiApplication::font();
    font.setPixelSize(qRound(size));
    font.setBold(bold);
    return font;
}
}

extern "C" {
QImage *imageCreate(int w, int h, int premultiplied) {
    auto *img = new QImage(w,h,premultiplied ? QImage::Format_ARGB32_Premultiplied : QImage::Format_ARGB32);
    if (img->isNull()) { delete img; return nullptr; }
    img->fill(Qt::transparent);
    return img;
}
void imageFree(QImage *img) { delete img; }
uchar *imagePixels(QImage *img) { return img->bits(); }
int imageSave(QImage *img, const char *path) { return img->save(QString::fromUtf8(path), "PNG"); }

QPainterPath *pathCreate() { return new QPainterPath; }
void pathFree(QPainterPath *path) { delete path; }
void pathClose(QPainterPath *path) { path->closeSubpath(); }
void pathArc(QPainterPath *path, float x, float y, float w, float h, float start, float sweep) {
    QRectF box(x,y,w,h);
    if (path->isEmpty()) path->arcMoveTo(box, -start);
    path->arcTo(box, -start, -sweep);
}
void pathCurve(QPainterPath *path, float x, float y, float a, float b, float c, float d, float u, float v) {
    if (path->isEmpty()) path->moveTo(x,y);
    path->cubicTo(a,b,c,d,u,v);
}
void pathEllipse(QPainterPath *path, float x, float y, float w, float h) { path->addEllipse(x,y,w,h); }

QPainter *painterBegin(QImage *image) { return new QPainter(image); }
void painterEnd(QPainter *p) { delete p; }
void painterSmooth(QPainter *p) {
    p->setRenderHints(QPainter::Antialiasing | QPainter::SmoothPixmapTransform | QPainter::TextAntialiasing);
}
void painterClear(QPainter *p, unsigned color) {
    p->save();
    p->setCompositionMode(QPainter::CompositionMode_Source);
    p->fillRect(p->viewport(), QColor::fromRgba(color));
    p->restore();
}
void painterSave(QPainter *p) { p->save(); }
void painterRestore(QPainter *p) { p->restore(); }
void painterTranslate(QPainter *p, float x, float y) { p->translate(x,y); }
void painterScale(QPainter *p, float x, float y) { p->scale(x,y); }
void painterRotate(QPainter *p, float angle) { p->rotate(angle); }
void painterClipRect(QPainter *p, float x, float y, float w, float h) { p->setClipRect(QRectF(x,y,w,h)); }
void painterClipPath(QPainter *p, QPainterPath *path) { p->setClipPath(*path,Qt::IntersectClip); }
void painterImage(QPainter *p, QImage *image, float x, float y, float w, float h) {
    p->drawImage(QRectF(x,y,w,h), *image);
}
void painterPath(QPainter *p, QPainterPath *path, unsigned color, float width) {
    if (width > 0) p->strokePath(*path,stroke(color,width));
    else p->fillPath(*path,QColor::fromRgba(color));
}
void painterRect(QPainter *p, unsigned color, float x, float y, float w, float h) {
    p->fillRect(QRectF(x,y,w,h),QColor::fromRgba(color));
}
void painterLine(QPainter *p, unsigned color, float width, float x, float y, float u, float v) {
    p->setPen(stroke(color,width));
    p->drawLine(QLineF(x,y,u,v));
}
void painterEllipse(QPainter *p, unsigned color, float width, float x, float y, float w, float h) {
    p->setPen(width > 0 ? stroke(color,width) : QPen(Qt::NoPen));
    p->setBrush(width > 0 ? QBrush(Qt::NoBrush) : QBrush(QColor::fromRgba(color)));
    p->drawEllipse(QRectF(x,y,w,h));
}
void painterArc(QPainter *p, unsigned color, float width, float x, float y, float w, float h, float start, float sweep) {
    if (width > 0) {
        p->setPen(stroke(color,width));
        p->drawArc(QRectF(x,y,w,h), qRound(-16*start), qRound(-16*sweep));
    } else {
        p->setPen(Qt::NoPen);
        p->setBrush(QColor::fromRgba(color));
        p->drawPie(QRectF(x,y,w,h), qRound(-16*start), qRound(-16*sweep));
    }
}
void painterPoly(QPainter *p, unsigned color, float width, const float *xy, int count) {
    QPolygonF points(count);
    for (int i=0; i<count; ++i) points[i]=QPointF(xy[2*i],xy[2*i+1]);
    if (width > 0) {
        p->setPen(stroke(color,width));
        p->drawPolyline(points);
    } else {
        p->setPen(Qt::NoPen);
        p->setBrush(QColor::fromRgba(color));
        p->drawPolygon(points);
    }
}
float painterMeasure(QPainter *p, const ushort *str, int len, float size, int bold) {
    QFontMetricsF metrics(labelFont(size,bold),p->device());
    return metrics.horizontalAdvance(QString::fromUtf16(str,len));
}
void painterLabel(QPainter *p, const ushort *str, int len, float size, int bold, unsigned color,
                  float x, float y, float w, float h, int center) {
    p->setFont(labelFont(size,bold));
    p->setPen(QColor::fromRgba(color));
    int flags = Qt::TextSingleLine | Qt::AlignVCenter | (center ? Qt::AlignHCenter : Qt::AlignLeft);
    p->drawText(QRectF(x,y,w,h),flags,QString::fromUtf16(str,len));
}
}
