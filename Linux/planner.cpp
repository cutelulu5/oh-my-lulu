#include "desktop.h"
#include <QAbstractItemView>
#include <QApplication>
#include <QBoxLayout>
#include <QCheckBox>
#include <QComboBox>
#include <QDateTimeEdit>
#include <QDialog>
#include <QGuiApplication>
#include <QLabel>
#include <QLineEdit>
#include <QListWidget>
#include <QPainter>
#include <QPainterPath>
#include <QPushButton>
#include <QResizeEvent>
#include <QScreen>
#include <QScrollArea>
#include <QScrollBar>
#include <QShowEvent>
#include <QSpinBox>
#include <QStyledItemDelegate>
#include <QTimer>

namespace {
enum Operation { Refresh = 1, Preview, Save, Remove, Undo, Daily };
enum ItemField { Index = Qt::UserRole, Title, Date, Minutes, Pattern, Time, Detail };
struct Input { const char *title; int date, minutes, pattern; };

QLabel *label(const QString &text, const QString &style="") {
    auto *l=new QLabel(text);
    l->setTextFormat(Qt::PlainText);
    l->setObjectName(style);
    return l;
}
QPushButton *button(const QString &text,const QString &style="") {
    auto *b=new QPushButton(text);
    b->setObjectName(style);
    b->setAutoDefault(false);
    b->setCursor(Qt::PointingHandCursor);
    return b;
}
QHBoxLayout *row(QBoxLayout *layout,int gap=8) {
    auto *r=new QHBoxLayout;
    r->setSpacing(gap);
    layout->addLayout(r);
    return r;
}
QVBoxLayout *card(QBoxLayout *columns,int stretch) {
    auto *widget=new QWidget;
    widget->setObjectName("card");
    columns->addWidget(widget,stretch);
    auto *layout=new QVBoxLayout(widget);
    layout->setContentsMargins(16,15,16,15);
    layout->setSpacing(8);
    return layout;
}
void divider(QBoxLayout *layout) {
    auto *line=new QWidget;
    line->setFixedHeight(1);
    line->setStyleSheet("background:#f1e7df;");
    layout->addWidget(line);
}
// When styling the sub-controls Qt delegates their arrow artwork to the
// application. Keep the native field, selection, wheel and calendar behavior.
template<class T, bool spin> class Field final : public T {
protected:
    void paintEvent(QPaintEvent *event) override {
        T::paintEvent(event);
        QPainter p(this);
        p.setRenderHint(QPainter::Antialiasing);
        p.setPen(QPen(QColor(this->isEnabled() ? "#765947" : "#b7aaa1"),
                      1.5,Qt::SolidLine,Qt::RoundCap,Qt::RoundJoin));
        auto arrow=[&](qreal y,int direction) {
            qreal x=this->width()-(spin ? 11 : 12);
            QPointF points[]={{x-3.5,y-1.5*direction},{x,y+1.5*direction},{x+3.5,y-1.5*direction}};
            p.drawPolyline(points,3);
        };
        if (spin) { arrow(this->height()*.26,-1); arrow(this->height()*.74,1); }
        else arrow(this->height()*.5,1);
    }
};
int minuteOf(const QTimeEdit *field) { return field->time().hour()*60+field->time().minute(); }
QTimeEdit *clockField(const QString &name) {
    auto *field=new Field<QTimeEdit,true>;
    field->setDisplayFormat("HH:mm");
    field->setAccessibleName(name);
    field->setMinimumWidth(110);
    field->setKeyboardTracking(false);
    return field;
}

class Switch final : public QCheckBox {
public:
    explicit Switch(const QString &name) {
        setAccessibleName(name);
        setFixedSize(44,28);
        setCursor(Qt::PointingHandCursor);
    }
protected:
    bool hitButton(const QPoint &p) const override { return rect().contains(p); }
    void paintEvent(QPaintEvent *) override {
        QPainter p(this);
        p.setRenderHint(QPainter::Antialiasing);
        p.setPen(Qt::NoPen);
        p.setBrush(QColor(isChecked() ? "#e97128" : "#cec6bd"));
        p.drawRoundedRect(3,3,38,22,11,11);
        p.setBrush(Qt::white);
        p.drawEllipse(isChecked() ? 21 : 5,5,18,18);
        if (hasFocus()) {
            p.setPen(QColor("#984822"));
            p.setBrush(Qt::NoBrush);
            p.drawRoundedRect(1,1,42,26,13,13);
        }
    }
};

class ListRow final : public QStyledItemDelegate {
public:
    using QStyledItemDelegate::QStyledItemDelegate;
    QSize sizeHint(const QStyleOptionViewItem &,const QModelIndex &) const override { return {240,54}; }
    void paint(QPainter *p,const QStyleOptionViewItem &opt,const QModelIndex &item) const override {
        p->save();
        p->setRenderHint(QPainter::Antialiasing);
        p->translate(opt.rect.topLeft());
        int w=opt.rect.width();
        bool selected=opt.state & QStyle::State_Selected;
        p->setBrush(QColor(selected ? "#ffefdc" : "#faf8f5"));
        p->setPen(Qt::NoPen);
        p->drawRoundedRect(0,1,w,51,10,10);
        p->fillRect(72,11,2,31,QColor(selected ? "#eda974" : "#e6dbd1"));
        QFont font=opt.font;
        font.setBold(true);
        font.setPixelSize(15);
        p->setFont(font);
        p->setPen(QColor("#b84a11"));
        p->drawText(QRect(0,0,72,53),Qt::AlignCenter,item.data(Time).toString());
        p->setPen(QColor("#3f3026"));
        font.setPixelSize(14);
        p->setFont(font);
        p->drawText(QRect(86,2,w-95,26),Qt::AlignVCenter,
            QFontMetrics(font).elidedText(item.data(Title).toString(),Qt::ElideRight,w-95));
        font.setBold(false);
        font.setPixelSize(12);
        p->setFont(font);
        p->setPen(QColor("#816e60"));
        p->drawText(QRect(86,25,w-95,24),Qt::AlignVCenter,item.data(Detail).toString());
        p->restore();
    }
};

const char theme[] = R"(
    QDialog, QWidget#sheet, QScrollArea { background:#fff8ef; }
    QWidget#card { background:white; border:1px solid #f0e2d5; border-radius:17px; }
    QLabel, QCheckBox { color:#423128; font-size:14px; background:transparent; }
    QLabel#heading { font-weight:bold; font-size:21px; }
    QLabel#section { font-weight:bold; font-size:17px; }
    QLabel#strong { font-weight:bold; }
    QLabel#muted { font-size:13px; color:#806b5a; }
    QLabel#work { padding:6px 15px; color:#256657; background:#e5f3e9;
        font-size:13px; font-weight:bold; border-radius:15px; }
    QLabel#empty { color:#856b59; background:#fdf9f3; border-radius:10px; }
    QLineEdit, QDateTimeEdit, QComboBox, QSpinBox {
        background:white; color:#3f3026; border:1px solid #d7c8bb; padding:4px 7px;
        border-radius:7px; min-height:23px; font-size:14px; selection-background-color:#e76d26; }
    QAbstractSpinBox::up-button, QAbstractSpinBox::down-button {
        background:#f9f3ed; border:0; width:19px; margin:1px 1px 1px 0; }
    QAbstractSpinBox::up-button { border-top-right-radius:6px; }
    QAbstractSpinBox::down-button { border-bottom-right-radius:6px; }
    QComboBox::drop-down, QDateEdit::drop-down { background:#f9f3ed; border:0; width:22px;
        border-top-right-radius:6px; border-bottom-right-radius:6px; }
    QAbstractSpinBox QLineEdit { border:none; padding:0; min-height:0; }
    QCheckBox::indicator:unchecked { width:13px; height:13px;
        border:1px solid #cbbbac; border-radius:3px; background:#fffdfb; }
    QLineEdit:focus, QDateTimeEdit:focus, QComboBox:focus, QSpinBox:focus { border:1px solid #df710f; }
    QDateTimeEdit:disabled, QSpinBox:disabled, QCheckBox:disabled { color:#a79c95; background:#faf8f5; }
    QPushButton { font-weight:bold; color:#ae4918; background:#fff0df; padding:5px 10px;
        border:1px solid transparent; border-radius:9px; font-size:13px; min-height:18px; }
    QPushButton#preview { border-radius:14px; font-size:12px; }
    QPushButton#save { color:white; background:#d95c16; padding:6px 15px; font-size:14px; }
    QPushButton:focus, QPushButton#save:focus { border:1px solid #9c3a0a; }
    QPushButton:pressed { background:#ffddb2; }
    QPushButton#save:pressed { background:#b9480c; }
    QListWidget { background:white; border:0; }
)";

class Planner final : public QDialog {
    QLabel *portrait=label(""), *work=label("","work"), *count=label("","strong"),
           *empty=label("添加第一条日程，到点我会来提醒你。","empty"),
           *status=label("日程仅保存在这台电脑上。","muted");
    QLineEdit *title=new QLineEdit;
    QDateEdit *date=new Field<QDateEdit,false>;
    QTimeEdit *start=clockField("开始时间"), *lunch=clockField("午饭时间"), *finish=clockField("下班时间");
    QSpinBox *interval=new Field<QSpinBox,true>;
    QComboBox *repeat=new Field<QComboBox,false>;
    QListWidget *list=new QListWidget;
    QPushButton *save=button("添加日程","save"), *cancel=button("取消编辑"),
                *remove=button("删除日程"), *undo=button("撤销删除");
    QCheckBox *breaks=new Switch("休息提醒"), *meals=new Switch("午饭提醒"), *closing=new Switch("下班提醒"),
              *weekdays=new QCheckBox("午饭和下班仅周一至周五提醒");
    QBoxLayout *columns=new QBoxLayout(QBoxLayout::LeftToRight);
    QScrollArea *scroll=new QScrollArea;
    int editing=-1, scrollTop=0;
    bool loading=true;
    int eventToPet(int action,int index=0,const void *data=nullptr) {
        return dispatch(this,PlannerEvent,action,index,data);
    }
    QPushButton *previewButton(int kind, const QString &name) {
        auto *b=button("▶  预览","preview");
        b->setAccessibleName("预览"+name);
        connect(b,&QPushButton::clicked,this,[this,kind]{eventToPet(Preview,kind);});
        return b;
    }
    void control(QVBoxLayout *layout,int kind,const QString &text,QCheckBox *toggle) {
        auto *r=row(layout);
        r->addWidget(label(text,"strong"));
        r->addStretch();
        r->addWidget(previewButton(kind,text));
        r->addWidget(toggle);
    }
    void buildEditor() {
        auto *left=card(columns,4);
        auto *heading=row(left);
        heading->addWidget(label("我的日程","section"));
        heading->addStretch();
        heading->addWidget(previewButton(0,"日程提醒"));
        title->setAccessibleName("日程名称");
        title->setPlaceholderText("例如，和噜噜的橘子茶会");
        left->addWidget(label("日程名称","muted"));
        left->addWidget(title);
        date->setAccessibleName("开始日期");
        date->setMinimumDate(QDate(1753,1,1));
        date->setMaximumDate(QDate(9998,12,31));
        date->setDisplayFormat("yyyy-MM-dd");
        date->setCalendarPopup(true);
        date->setMinimumWidth(132);
        repeat->setAccessibleName("重复方式");
        repeat->addItems({"仅一次","每天","工作日","每周"});
        auto *fields=row(left);
        auto addField=[&](const QString &caption,QWidget *field,int stretch){
            auto *group=new QVBoxLayout;
            group->setSpacing(4);
            group->addWidget(label(caption,"muted"));
            group->addWidget(field);
            fields->addLayout(group,stretch);
        };
        addField("开始日期",date,4);
        addField("开始时间",start,3);
        addField("重复",repeat,3);
        auto *actions=row(left);
        actions->addWidget(cancel);
        actions->addWidget(remove);
        actions->addStretch();
        actions->addWidget(save);
        divider(left);
        left->addWidget(count);
        list->setAccessibleName("日程列表");
        list->setMinimumHeight(118);
        list->setHorizontalScrollBarPolicy(Qt::ScrollBarAlwaysOff);
        list->setItemDelegate(new ListRow(list));
        list->setVerticalScrollMode(QAbstractItemView::ScrollPerPixel);
        left->addWidget(list,1);
        empty->setAlignment(Qt::AlignCenter);
        empty->setMinimumHeight(118);
        left->addWidget(empty,1);
        connect(save,&QPushButton::clicked,this,[this]{saveItem();});
        connect(title,&QLineEdit::returnPressed,this,[this]{saveItem();});
        connect(cancel,&QPushButton::clicked,this,[this]{clearEditor(); message("已取消编辑。",false);});
        connect(remove,&QPushButton::clicked,this,[this]{
            if (editing>=0 && eventToPet(Remove,editing)) { clearEditor(); undo->show(); }
        });
        connect(undo,&QPushButton::clicked,this,[this]{
            if (eventToPet(Undo)) undo->hide();
        });
        connect(list,&QListWidget::currentItemChanged,this,[this](QListWidgetItem *item){
            if (!item || loading) return;
            editing=item->data(Index).toInt();
            title->setText(item->data(Title).toString());
            int d=item->data(Date).toInt();
            date->setDate(QDate(d/10000,d/100%100,d%100));
            start->setTime(QTime(0,0).addSecs(60*item->data(Minutes).toInt()));
            repeat->setCurrentIndex(item->data(Pattern).toInt());
            save->setText("保存修改");
            cancel->show(); remove->show();
            message("正在编辑日程。",false);
        });
    }
    void clearEditor() {
        editing=-1;
        list->setCurrentRow(-1);
        title->clear();
        auto when=QDateTime::currentDateTime().addSecs(600);
        date->setDate(when.date());
        start->setTime(when.time());
        repeat->setCurrentIndex(0);
        save->setText("添加日程");
        cancel->hide(); remove->hide();
        title->setFocus();
    }
    void saveItem() {
        auto text=title->text().toUtf8();
        auto d=date->date();
        Input data{text.constData(),d.year()*10000+d.month()*100+d.day(),minuteOf(start),repeat->currentIndex()};
        if (eventToPet(Save,editing,&data)) clearEditor();
    }
    void buildDaily() {
        auto *right=card(columns,3);
        auto *heading=row(right);
        heading->addWidget(label("日常提醒","section"));
        heading->addStretch();
        heading->addWidget(label("自动保存","muted"));
        right->addStretch();
        control(right,1,"休息提醒",breaks);
        interval->setAccessibleName("休息提醒间隔，分钟");
        interval->setRange(1,480);
        interval->setKeyboardTracking(false);
        interval->setMinimumWidth(94);
        auto *r=row(right);
        r->addWidget(label("每")); r->addWidget(interval);
        r->addWidget(label("分钟提醒一次")); r->addStretch();
        right->addWidget(label("连续 5 分钟未操作键鼠，重新计时。","muted"));
        right->addStretch();
        divider(right);
        control(right,2,"午饭提醒",meals);
        r=row(right);
        r->addWidget(label("午饭时间","muted")); r->addStretch(); r->addWidget(lunch);
        right->addStretch();
        divider(right);
        control(right,3,"下班提醒",closing);
        r=row(right);
        r->addWidget(label("下班时间","muted")); r->addStretch(); r->addWidget(finish);
        right->addStretch();
        divider(right);
        right->addWidget(weekdays);
        for (auto *toggle : {breaks,meals,closing,weekdays})
            connect(toggle,&QCheckBox::toggled,this,[this]{dailyChanged();});
        for (auto *field : {lunch,finish})
            connect(field,&QTimeEdit::timeChanged,this,[this]{dailyChanged();});
        connect(interval,QOverload<int>::of(&QSpinBox::valueChanged),this,[this]{dailyChanged();});
    }
    void dailyChanged() {
        interval->setEnabled(breaks->isChecked());
        lunch->setEnabled(meals->isChecked());
        finish->setEnabled(closing->isChecked());
        weekdays->setEnabled(meals->isChecked() || closing->isChecked());
        if (loading) return;
        int data[]={breaks->isChecked(),interval->value(),meals->isChecked(),minuteOf(lunch),
                    closing->isChecked(),minuteOf(finish),weekdays->isChecked()};
        eventToPet(Daily,0,data);
    }
protected:
    void showEvent(QShowEvent *e) override {
        if (!e->spontaneous()) XDesktop::skipTaskbar(winId());
        QDialog::showEvent(e);
    }
    void resizeEvent(QResizeEvent *e) override {
        const bool narrow=width()<740;
        columns->setDirection(narrow ? QBoxLayout::TopToBottom : QBoxLayout::LeftToRight);
        work->setVisible(!narrow);
        QDialog::resizeEvent(e);
    }
public:
    Planner(int limit,QRect pet) {
        setWindowTitle("日程与提醒 · 噜噜桌宠");
        setWindowFlags(Qt::Window);
        setStyleSheet(QString::fromUtf8(theme));
        title->setMaxLength(limit);
        auto *outer=new QVBoxLayout(this);
        outer->setContentsMargins(0,0,0,0);
        scroll->setWidgetResizable(true);
        scroll->setFrameShape(QFrame::NoFrame);
        auto *sheet=new QWidget;
        sheet->setObjectName("sheet");
        auto *content=new QVBoxLayout(sheet);
        content->setContentsMargins(18,14,18,12);
        content->setSpacing(12);
        auto *header=row(content,12);
        header->addWidget(portrait);
        auto *heading=new QVBoxLayout;
        heading->setSpacing(1);
        heading->addWidget(label("日程与提醒","heading"));
        heading->addWidget(label("日程开始前 3 分钟，桌宠会来提醒你。","muted"));
        header->addLayout(heading);
        header->addStretch();
        header->addWidget(work,0,Qt::AlignVCenter);
        columns->setSpacing(14);
        content->addLayout(columns,1);
        buildEditor(); buildDaily();
        auto *footer=row(content);
        status->setSizePolicy(QSizePolicy::Ignored,QSizePolicy::Preferred);
        status->setMinimumHeight(28);
        footer->addWidget(status,1);
        footer->addWidget(undo);
        undo->hide();
        clearEditor();
        scroll->setWidget(sheet);
        outer->addWidget(scroll);
        auto *screen=QGuiApplication::screenAt(QCursor::pos());
        if (!screen) screen=QGuiApplication::primaryScreen();
        auto area=screen->availableGeometry();
        resize(QSize(800,568).boundedTo(area.size()-QSize(32,80)));
        QRect box(area.center()-rect().center(),size());
        if (!pet.isEmpty() && box.intersects(pet)) {
            // Leave the native frame, title bar and any always-on-top pet
            // clear of the footer actions if there is space next to the pet.
            auto safe=area.adjusted(12,44,-12,-12);
            if (pet.left()-safe.left()>=width()+12) box.moveRight(pet.left()-12);
            else if (safe.right()-pet.right()>=width()+12) box.moveLeft(pet.right()+12);
            else if (pet.top()-safe.top()>=height()+12) box.moveBottom(pet.top()-12);
            else if (safe.bottom()-pet.bottom()>=height()+44) box.moveTop(pet.bottom()+44);
        }
        move(box.topLeft());
        auto *timer=new QTimer(this);
        connect(timer,&QTimer::timeout,this,[this]{if (isVisible()) eventToPet(Refresh);});
        timer->start(30000);
    }
    void setDaily(int rest,int period,int meal,int atLunch,int end,int atFinish,int monFri) {
        loading=true;
        breaks->setChecked(rest);
        interval->setValue(period);
        meals->setChecked(meal); lunch->setTime(QTime(0,0).addSecs(60*atLunch));
        closing->setChecked(end); finish->setTime(QTime(0,0).addSecs(60*atFinish));
        weekdays->setChecked(monFri);
        dailyChanged();
        loading=false;
    }
    void portraits(QImage *boy,QImage *girl,bool female) {
        QPixmap icon(172,116);
        icon.fill(Qt::transparent);
        QPainter p(&icon);
        p.setRenderHints(QPainter::Antialiasing | QPainter::SmoothPixmapTransform);
        for (int i=0;i<2;i++) {
            bool pink=female==bool(i);
            p.setBrush(QColor(pink ? "#ffe0df" : "#ffebbe"));
            p.setPen(QPen(Qt::white,4));
            QRectF box(2+i*60,4,108,108);
            p.drawEllipse(box);
            p.save();
            QPainterPath clip;
            clip.addEllipse(box);
            p.setClipPath(clip);
            p.drawImage(box,pink ? *girl : *boy);
            p.restore();
        }
        p.end();
        icon.setDevicePixelRatio(2);
        portrait->setPixmap(icon);
    }
    void beginRows(const QString &info, int n) {
        loading=true;
        work->setText(info);
        count->setText(QString("日程列表  ·  %1").arg(n));
        scrollTop=list->verticalScrollBar()->value();
        list->setUpdatesEnabled(false);
        list->clear();
        list->setVisible(n>0);
        empty->setVisible(n==0);
    }
    void addRow(int index,const QString &name,const QString &when,const QString &detail,int day,int mins,int pattern) {
        auto *item=new QListWidgetItem(list);
        item->setData(Index,index);
        item->setData(Title,name);
        item->setData(Date,day);
        item->setData(Minutes,mins);
        item->setData(Pattern,pattern);
        item->setData(Time,when);
        item->setData(Detail,detail);
        item->setData(Qt::AccessibleTextRole,when+" "+name+" "+detail);
        item->setToolTip(name.toHtmlEscaped());
        if (editing==index) list->setCurrentItem(item);
    }
    void endRows() {
        list->setUpdatesEnabled(true);
        list->verticalScrollBar()->setValue(scrollTop);
        loading=false;
    }
    void message(const QString &line, bool error) {
        status->setText(line);
        status->setStyleSheet(error ? "color:#b33921;" : "");
    }
};
}

extern "C" {
Planner *plannerCreate(int max,int x,int y,int w,int h) {
    return new Planner(max,XDesktop::toLogical(QRect(x,y,w,h)));
}
void plannerDaily(Planner *p,int rest,int work,int meal,int lunch,int end,int finish,int weekdays) {
    p->setDaily(rest,work,meal,lunch,end,finish,weekdays);
}
void plannerStartRows(Planner *p,const char *text,int count) { p->beginRows(QString::fromUtf8(text),count); }
void plannerRow(Planner *p,int index,const char *name,const char *at,const char *detail,int date,int mins,int pattern) {
    p->addRow(index,QString::fromUtf8(name),QString::fromUtf8(at),QString::fromUtf8(detail),date,mins,pattern);
}
void plannerEndRows(Planner *p) { p->endRows(); }
void plannerPortraits(Planner *p,QImage *boy,QImage *girl,int female) { p->portraits(boy,girl,female); }
void plannerMessage(Planner *p,const char *text,int error) { p->message(QString::fromUtf8(text),error); }
void plannerShow(Planner *p) { p->showNormal(); p->raise(); p->activateWindow(); }
int plannerVisible(Planner *p) { return p->isVisible() && !p->isMinimized(); }
void plannerFree(Planner *p) { delete p; }
}
