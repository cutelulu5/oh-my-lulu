#!/usr/bin/env python3
"""End-to-end tests on private X servers, never on the interactive desktop."""
import datetime as dt
import os
from pathlib import Path
import re
import shutil
import subprocess as sp
import sys
import tempfile
import time
import xml.etree.ElementTree as ET

PET = "噜噜桌宠"
DECOR = "LuluDesk • 光影"
PANEL = PET + " · 面板"
STUDIO = PET + " · 配色试衣间"
PLANNER = "日程与提醒 · " + PET
NOTICE = "噜噜提醒"


def run_isolated(binary, scale, composite):
    with tempfile.TemporaryDirectory(prefix="lulu-x11-") as temp:
        home = Path(temp)
        runtime = home / "run"
        runtime.mkdir(mode=0o700)
        auth = home / "Xauthority"
        auth.touch(mode=0o600)
        env = dict(os.environ)
        for key in ("SESSION_MANAGER", "DBUS_SESSION_BUS_ADDRESS", "XAUTHORITY", "DISPLAY",
                    "WAYLAND_DISPLAY", "QT_SCREEN_SCALE_FACTORS", "QT_STYLE_OVERRIDE"):
            env.pop(key, None)
        env.update(HOME=temp, XDG_CONFIG_HOME=temp+"/config", XDG_CACHE_HOME=temp+"/cache",
                   XDG_DATA_HOME=temp+"/data", XDG_RUNTIME_DIR=str(runtime), XDG_SESSION_TYPE="x11",
                   QT_QPA_PLATFORMTHEME="generic", QT_AUTO_SCREEN_SCALE_FACTOR="0",
                   QT_ENABLE_HIGHDPI_SCALING="0", QT_SCALE_FACTOR=str(scale),
                   NO_AT_BRIDGE="1", GTK_USE_PORTAL="0", GIO_USE_VFS="local", LANG="C.UTF-8",
                   LC_ALL="C.UTF-8")
        resolution = "1440x900" if scale == 1 else "2560x1600"
        cmd = ["xvfb-run", "-a", "-f", str(auth), "-s", f"-screen 0 {resolution}x24 -dpi 96 -nolisten tcp",
               "dbus-run-session", "--", sys.executable, __file__, str(binary), "--isolated", composite]
        result = sp.run(cmd, env=env, stderr=sp.PIPE, text=True)
        if result.returncode:
            raise RuntimeError(result.stderr[-4000:])


def tool(*args):
    return sp.check_output([str(x) for x in args], text=True, timeout=6).strip()


def mouse(*args):
    return tool("xdotool", *args)


def visible(title):
    result = sp.run(["xdotool", "search", "--onlyvisible", "--name", "^"+title+"$"],
                    stdout=sp.PIPE, text=True, timeout=4)
    return result.stdout.splitlines()


def wait_for(test, message, seconds=4):
    until = time.monotonic() + seconds
    while time.monotonic() < until:
        result = test()
        if result:
            return result
        time.sleep(.04)
    raise AssertionError(message)


def window(title):
    handles = wait_for(lambda: visible(title), "Missing window " + title)
    assert len(handles) == 1, (title, handles)
    return handles[0]


def check_taskbar(*titles):
    for title in titles:
        state = tool("xprop", "-id", window(title), "_NET_WM_STATE")
        assert "_NET_WM_STATE_SKIP_TASKBAR" in state, (title, state)
        assert "_NET_WM_STATE_SKIP_PAGER" in state, (title, state)


def bounds(title):
    # xdotool includes the window manager's decoration offset twice on Xfwm.
    geometry = tool("xwininfo", "-id", window(title))
    return tuple(int(re.search(r"\b"+field+r":\s+(-?\d+)", geometry).group(1))
                 for field in ("Absolute upper-left X", "Absolute upper-left Y", "Width", "Height"))


def point(title, x, y):
    left, top, w, h = bounds(title)
    size = {PANEL:(322,622), STUDIO:(1032,680), PLANNER:(800,568)}.get(title,(1,1))
    return round(left + w*x/size[0]), round(top + h*y/size[1])


def move(*coords):
    mouse("mousemove", *coords)
    time.sleep(.06)
    return re.search(r"WINDOW=(\d+)", mouse("getmouselocation", "--shell")).group(1)


def click(title, x, y, button=1):
    move(*point(title,x,y))
    mouse("click",button)
    time.sleep(.08)


def menu():
    click(PET,.5,.55,3)
    window(PANEL)


def closed(title):
    wait_for(lambda: not visible(title), "Still visible " + title)


def stop(proc):
    if proc.poll() is None:
        proc.terminate()
        try:
            proc.wait(timeout=3)
        except sp.TimeoutExpired:
            proc.kill()
            proc.wait()


def exercise(binary, home):
    config = home / "config" / "oh-my-lulu"
    config.mkdir(parents=True)
    prefs = config / "preferences.ini"
    book = config / "reminders.xml"
    login = home / "config" / "autostart" / "oh-my-lulu.desktop"
    prefs.write_text("walk=0\nperch=0\nsnack=0\ncheer=0\nfade=0\nidle=3\n")
    book.write_text('<reminders version="1" breakOn="1" work="60" lunchOn="0" finishOn="0" '
                    'weekdays="0" lunch="690" finish="1080" lastLunch="0001-01-01T00:00" '
                    'lastFinish="0001-01-01T00:00" />')
    def saved(key, value):
        wait_for(lambda: f"{key}={value}" in prefs.read_text().splitlines(),
                 f"Preference {key}={value} missing")
    def recall():
        sp.run([binary], check=True, timeout=5)
        window(PET)
        closed(PANEL)
        saved("pass",0)
        time.sleep(.25)
    def exit_app():
        menu()
        click(PANEL,265,590)
        assert pet.wait(timeout=4)==0

    scale = float(os.environ["QT_SCALE_FACTOR"])
    background = window("LuluTestBackground")
    pet = sp.Popen([binary])
    try:
        window(PET)
        time.sleep(.55)
        check_taskbar(PET, DECOR)
        assert not login.exists()
        assert mouse("getactivewindow")==background, "Pet took focus"
        original = bounds(PET)
        assert abs(original[2]/scale-214)<3, original
        assert move(*point(PET,.04,.05))==background, "Corner blocks the window underneath"
        assert move(*point(PET,.5,.55))==window(PET), "Pet cannot be clicked"
        mouse("mousedown",3)
        time.sleep(.1)
        mouse("mousemove_relative","--",round(-126*scale),round(-30*scale))
        time.sleep(.42)
        mouse("mouseup",3)
        time.sleep(.12)
        assert not visible(PANEL) and bounds(PET)==original, "Rotation opened the menu or moved the pet"
        assert move(*point(PET,.5,.55))==window(PET), "Rotated pet cannot be clicked"
        mouse("mousedown",1)
        time.sleep(.12)
        mouse("mousemove_relative","--",round(-230*scale),round(-92*scale))
        time.sleep(.18)
        mouse("mouseup",1)
        time.sleep(.25)
        moved = bounds(PET)
        assert abs((moved[0]-original[0])/scale+230)<3, (original,moved)
        assert abs((moved[1]-original[1])/scale+92)<3, (original,moved)
        assert "x=" in prefs.read_text() and "y=" in prefs.read_text()
        print("  transparent corners, no focus theft, hit testing and drag", flush=True)
        for title in (PET, DECOR):
            # Ask the WM to close the window. xdotool windowclose destroys it.
            tool("wmctrl", "-ic", window(title))
            closed(PET)
            closed(DECOR)
            assert pet.poll() is None, "Window close exited the app"
            recall()
            check_taskbar(PET, DECOR)
            assert bounds(PET) == moved, "Position changed on restore"
        print("  no taskbar entry, close to tray and restore the same process", flush=True)
        menu()
        check_taskbar(PANEL)
        mouse("key","Escape")
        closed(PANEL)
        menu()
        # Click an ordinary window rather than press Escape this time.
        move(110,119)
        mouse("click",1)
        closed(PANEL)
        menu()
        click(PANEL,196,218)
        for _ in range(4):
            click(PANEL,150,390,5)
        click(PANEL,260,493)
        saved("boySkin",17)
        click(PANEL,229,557)
        window(STUDIO)
        closed(PANEL)
        # The first material of the pink onesie is its main cloth.
        for x, y, text in [(850,280,"51C7A1"), (974,327,"36"), (880,573,"Mint")]:
            click(STUDIO,x,y)
            mouse("key","ctrl+a")
            mouse("type",text)
            mouse("key","Return")
        click(STUDIO,398,620)  # Inspect the back before saving.
        click(STUDIO,830,633)
        saved("boyDesign",1)
        assert "|Top:24C7A1" in prefs.read_text(), "RGB update did not reach the chosen fabric"
        click(STUDIO,1000,30)
        closed(STUDIO)
        menu()
        click(PANEL,196,218)
        click(PANEL,311,252)
        click(PANEL,124,314)
        saved("boySkin",1)
        saved("boyDesign",0)
        click(PANEL,60,460)
        saved("boySkin",6)
        click(PANEL,160,460)
        saved("boySkin",7)
        click(PANEL,232,84)
        click(PANEL,260,296)
        saved("girl",1)
        saved("girlSkin",2)
        click(PANEL,63,493)
        saved("girlSkin",6)
        mouse("key","Right","Return")
        saved("girlSkin",7)
        mouse("key","Right","Return")
        saved("girlSkin",8)
        click(PANEL,75,84)
        saved("girl",0)
        saved("boySkin",7)
        click(PANEL,232,84)
        saved("girl",1)
        saved("girlSkin",8)
        click(PANEL,267,218)
        click(PANEL,95,261)
        saved("height",60)
        wait_for(lambda: bounds(PET)[2]<original[2], "Height slider failed")
        click(PANEL,275,261)
        mouse("key","ctrl+a")
        mouse("type","180")
        mouse("key","Return")
        saved("height",180)
        wait_for(lambda: bounds(PET)[2]==original[2], "Numeric height failed")
        click(PANEL,236,293)
        saved("smileSize",130)
        click(PANEL,275,293)
        mouse("key","ctrl+a")
        mouse("type","105")
        mouse("key","Return")
        saved("smileSize",105)
        click(PANEL,278,440)
        saved("fade",1)
        click(PANEL,275,471)
        mouse("key","ctrl+a")
        mouse("type","67")
        mouse("key","Return")
        saved("transparency",67)
        click(PANEL,275,503)
        mouse("key","ctrl+a")
        mouse("type","24")
        mouse("key","Return")
        saved("fadeDelay",24)
        click(PANEL,270,398)
        wait_for(login.exists,"Autostart missing")
        tool("desktop-file-validate",login)
        assert str(binary) in login.read_text()
        click(PANEL,270,398)
        assert not login.exists()

        def top():
            return "_NET_WM_STATE_ABOVE" in tool("xprop","-id",window(PET),"_NET_WM_STATE")
        assert top(), "Not on top by default"
        click(PANEL,127,365)
        saved("top",0)
        wait_for(lambda: not top(),"Could not turn off topmost")
        check_taskbar(PET, DECOR)
        click(PANEL,127,365)
        saved("top",1)
        wait_for(top,"Could not turn on topmost")
        check_taskbar(PET, DECOR)
        print("  panel, outfits, scale, numeric input, XDG autostart and topmost",flush=True)
        click(PANEL,128,398)
        saved("pass",1)
        click(PANEL,292,26)
        closed(PANEL)
        assert move(*point(PET,.5,.55))==background, "Click-through failed"
        recall()
        assert move(*point(PET,.5,.55))==window(PET)
        menu()
        click(PANEL,173,590)
        closed(PET)
        recall()
        for y, name in [(344,"趴窗陪伴"), (470,"偷吃图标")]:
            menu()
            click(PANEL,232,y)
            check_taskbar(PET+" · "+name)
            closed(PET)
            recall()
            closed(PET+" · "+name)
        print("  click-through, hide, single-instance recall and both visit previews",flush=True)
        menu()
        click(PANEL,225,26)
        window(PLANNER)
        time.sleep(.33)
        check_taskbar(PLANNER)
        editor = bounds(PLANNER)
        assert editor[0]+editor[2] < bounds(PET)[0], "Planner overlaps the pet"
        click(PLANNER,138,182)
        mouse("type","Tea")
        mouse("key","Return")
        wait_for(lambda: "Tea" in book.read_text(),"Adding schedule")
        click(PLANNER,125,380)
        click(PLANNER,132,180)
        mouse("key","ctrl+a")
        mouse("type","Coffee")
        mouse("key","Return")
        wait_for(lambda: "Coffee" in book.read_text(),"Editing schedule")
        assert "Tea" not in book.read_text()
        click(PLANNER,125,380)
        click(PLANNER,148,289)
        wait_for(lambda: "Coffee" not in book.read_text(),"Deleting schedule")
        click(PLANNER,733,542)
        wait_for(lambda: "Coffee" in book.read_text(),"Undoing deletion")
        click(PLANNER,745,155)
        assert ET.parse(book).getroot().get("breakOn")=="0"
        click(PLANNER,397,111)
        check_taskbar(NOTICE)
        time.sleep(.67)
        assert mouse("getactivewindow")==window(PLANNER), "Preview stole keyboard focus"
        click(NOTICE,.5,.64)
        closed(NOTICE)
        mouse("key","Escape")
        closed(PLANNER)
        menu()
        click(PANEL,225,26)
        check_taskbar(PLANNER)
        tool("wmctrl", "-ic", window(PLANNER))
        closed(PLANNER)
        check_taskbar(PET, DECOR)
        position = bounds(PET)
        exit_app()
        print("  add, edit, delete, undo, daily settings, reminder preview and clean exit", flush=True)
        # Put an appointment in the lead-time window and let the production
        # scheduler handle it on startup. It must not fire twice after a restart.
        tree = ET.parse(book)
        item = tree.find("item")
        at = (dt.datetime.now()+dt.timedelta(minutes=2)).strftime("%Y-%m-%dT%H:%M")
        item.set("start",at)
        tree.write(book,encoding="utf-8")
        pet = sp.Popen([binary])
        window(NOTICE)
        assert ET.parse(book).find("item").get("notified")==at
        time.sleep(.65)
        click(NOTICE,.5,.64)
        closed(NOTICE)
        window(PET)
        time.sleep(.25)
        assert bounds(PET)==position, "Position did not survive restart"
        saved("boySkin",7)
        saved("girlSkin",8)
        exit_app()
        pet = sp.Popen([binary])
        window(PET)
        time.sleep(.5)
        assert not visible(NOTICE), "Repeated a delivered reminder"
        exit_app()
        print("  scheduled delivery, restart, restoration and duplicate prevention",flush=True)
    finally:
        stop(pet)


def child(binary, composite):
    home = Path.home()
    if (os.environ.get("XDG_CONFIG_HOME")!=str(home/"config")
            or not home.name.startswith("lulu-x11-") or os.environ.get("XAUTHORITY")!=str(home/"Xauthority")
            or os.environ.get("XDG_RUNTIME_DIR")!=str(home/"run")):
        raise RuntimeError("Refusing to send input outside the private test display")
    w, h = map(int,mouse("getdisplaygeometry").split())
    # Xfwm adds these hints to tool windows itself. Check what the app sets
    # before starting a WM, so a missing hint on UKUI/KWin cannot go unnoticed.
    probe = sp.Popen([binary, "--check"])
    try:
        check_taskbar(PET, DECOR)
        assert probe.wait(timeout=6) == 0
    finally:
        stop(probe)
    wm = sp.Popen(["xfwm4","--compositor="+composite])
    try:
        wait_for(lambda: "window id" in tool("xprop","-root","_NET_SUPPORTING_WM_CHECK"),"No window manager")
        background = sp.Popen(["xmessage","-title","LuluTestBackground","-geometry",f"{w-28}x{h-70}+7+5",
                               "-bg","#a4bbc9","Lulu input test"])
        try:
            window("LuluTestBackground")
            time.sleep(.25)
            exercise(binary,home)
        finally:
            stop(background)
    finally:
        stop(wm)


if __name__=="__main__":
    if not __debug__:
        raise RuntimeError("Assertions must be enabled")
    executable = Path(sys.argv[1]).resolve()
    if len(sys.argv)==4 and sys.argv[2]=="--isolated":
        child(executable,sys.argv[3])
    else:
        for program in ("xvfb-run","Xvfb","xauth","xdotool","xmessage","xwininfo","xprop",
                        "wmctrl","xfwm4","dbus-run-session","desktop-file-validate"):
            if not shutil.which(program):
                raise RuntimeError("Missing desktop test dependency "+program)
        for factor, mode in [(1,"off"),(1.75,"on")]:
            print(f"X11  {factor*100:g}%  compositor={mode}",flush=True)
            run_isolated(executable,factor,mode)
        print("PASS  Linux desktop")
