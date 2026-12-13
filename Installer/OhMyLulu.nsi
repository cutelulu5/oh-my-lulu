; makensis is invoked by Package.ps1 after the executable and artwork have been built.
Unicode true
RequestExecutionLevel user
ManifestDPIAware true
SetCompressor /FINAL zlib
SetOverwrite on
AutoCloseWindow true
ShowInstDetails nevershow
ShowUninstDetails nevershow
!include "MUI2.nsh"
!include "LogicLib.nsh"
!include "nsDialogs.nsh"
!include "x64.nsh"

!define TITLE "Oh My Lulu 噜噜桌宠"
!define START_VALUE "LuluDeskPet"
!define SHORTCUT "${TITLE}.lnk"
!define MUI_ICON "..\build\Lulu.ico"
!define MUI_UNICON "..\build\Lulu.ico"

; The smoke test uses its own directory, startup key, shortcuts and launch probe.
!ifdef TEST_ID
    !define HOME "${TEST_ROOT}\Programs\Oh My Lulu"
    !define DESK "${TEST_ROOT}\Desktop"
    !define MENU "${TEST_ROOT}\Menu"
    !define RUN_KEY "Software\OhMyLulu-Test-${TEST_ID}\Run"
    !define UNINSTALL_KEY "Software\OhMyLulu-Test-${TEST_ID}\Uninstall"
    !define EVENT "Local\OhMyLulu-Test-${TEST_ID}"
    !define PAYLOAD "${TEST_ROOT}\Probe.exe"
    OutFile "${TEST_ROOT}\LuluTest-Setup.exe"
!else
    !define HOME "$LOCALAPPDATA\Programs\Oh My Lulu"
    !define DESK "$DESKTOP"
    !define MENU "$SMPROGRAMS"
    !define RUN_KEY "Software\Microsoft\Windows\CurrentVersion\Run"
    !define UNINSTALL_KEY "Software\Microsoft\Windows\CurrentVersion\Uninstall\OhMyLulu"
    !define EVENT "Local\LuluDesk-29B60660-7090-48C7-B96C-45DAB968560D"
    !define PAYLOAD "..\build\Lulu.exe"
    OutFile "..\dist\OhMyLulu-Setup.exe"
!endif

Name "${TITLE}"
Caption "安装 ${TITLE}"
UninstallCaption "卸载 ${TITLE}"
BrandingText "Oh My Lulu  ${APP_VERSION}"
InstallButtonText "安装并启动"
VIProductVersion "${APP_FILE_VERSION}"
VIAddVersionKey "ProductName" "${TITLE}"
VIAddVersionKey "FileDescription" "${TITLE} 安装程序"
VIAddVersionKey "ProductVersion" "${APP_VERSION}"
VIAddVersionKey "FileVersion" "${APP_FILE_VERSION}"
VIAddVersionKey "LegalCopyright" "Oh My Lulu · MIT License"

Var DesktopBox
Var StartupBox
Var WantDesktop
Var WantStartup
Var Banner

Page custom Welcome SaveChoices
!insertmacro MUI_PAGE_INSTFILES
!define MUI_UNCONFIRMPAGE_TEXT_TOP "将移除桌宠、相关快捷方式和登录启动项。你的日程和偏好设置会保留在这台电脑上。"
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "SimpChinese"
SetFont /LANG=2052 "Microsoft YaHei UI" 9

!macro UserContext
    SetShellVarContext current
    ; The AnyCPU desktop app reads the current user's native registry view.
    ${If} ${RunningX64}
        SetRegView 64
    ${EndIf}
!macroend

Function .onInit
    !insertmacro UserContext
    StrCpy $INSTDIR "${HOME}"
    StrCpy $WantDesktop ${BST_CHECKED}
    StrCpy $WantStartup ${BST_UNCHECKED}
    ReadRegStr $0 HKCU "${RUN_KEY}" "${START_VALUE}"
    ${If} $0 == '"$INSTDIR\Lulu.exe"'
        StrCpy $WantStartup ${BST_CHECKED}
    ${EndIf}
    ReadRegStr $0 HKCU "${UNINSTALL_KEY}" "InstallLocation"
    ${If} $0 == "$INSTDIR"
    ${AndIfNot} ${FileExists} "${DESK}\${SHORTCUT}"
        StrCpy $WantDesktop ${BST_UNCHECKED}
    ${EndIf}
FunctionEnd

Function Welcome
    !insertmacro MUI_HEADER_TEXT "欢迎使用 Oh My Lulu" "仅为当前用户安装。安装完成后，噜噜就会出现在桌面上。"
    nsDialogs::Create 1018
    Pop $0
    ${If} $0 == error
        Abort
    ${EndIf}
    InitPluginsDir
    File /oname=$PLUGINSDIR\banner.bmp "..\build\SetupBanner.bmp"
    ${NSD_CreateBitmap} 0 0 100% 76u ""
    Pop $0
    ; Dialog units depend on font metrics. Fit the 1100 x 304 artwork into
    ; the available rectangle without changing either character's proportions.
    System::Call '*(i, i, i, i) p.r1'
    System::Call 'user32::GetClientRect(p r0, p r1)'
    System::Call '*$1(i, i, i.r2, i.r3)'
    System::Free $1
    IntOp $4 $3 * 275
    IntOp $4 $4 / 76
    StrCpy $5 0
    StrCpy $6 0
    ${If} $4 < $2
        IntOp $5 $2 - $4
        IntOp $5 $5 / 2
        StrCpy $2 $4
    ${Else}
        IntOp $4 $2 * 76
        IntOp $4 $4 / 275
        IntOp $6 $3 - $4
        IntOp $6 $6 / 2
        StrCpy $3 $4
    ${EndIf}
    System::Call 'user32::SetWindowPos(p r0, p 0, i r5, i r6, i r2, i r3, i 0x14)'
    ${NSD_SetStretchedImage} $0 "$PLUGINSDIR\banner.bmp" $Banner
    ${NSD_CreateCheckBox} 3u 82u 96% 14u "创建桌面快捷方式"
    Pop $DesktopBox
    ${NSD_SetState} $DesktopBox $WantDesktop
    ${NSD_CreateCheckBox} 3u 100u 96% 14u "开机自启（登录 Windows 后自动启动）"
    Pop $StartupBox
    ${NSD_SetState} $StartupBox $WantStartup
    ${NSD_CreateLabel} 3u 122u 96% 16u "右键点桌宠，就能切换角色、添加日程和设置提醒。"
    Pop $0
    SetCtlColors $0 0x785338 transparent
    GetDlgItem $0 $HWNDPARENT 1
    ${NSD_SetText} $0 "安装并启动"
    nsDialogs::Show
    ${NSD_FreeImage} $Banner
FunctionEnd

Function SaveChoices
    ${NSD_GetState} $DesktopBox $WantDesktop
    ${NSD_GetState} $StartupBox $WantStartup
FunctionEnd

; Preserve unsaved work. Never kill a running pet or signal its show-window event.
!macro RequireClosed
checkRunning:
    System::Call 'kernel32::OpenEventW(i 0x00100000, i 0, w "${EVENT}") p.r0'
    ${If} $0 P<> 0
        System::Call 'kernel32::CloseHandle(p r0)'
        MessageBox MB_RETRYCANCEL|MB_ICONINFORMATION "桌宠正在运行。请右键点桌宠，选择「退出」，再点「重试」。" /SD IDCANCEL IDRETRY checkRunning
        SetErrorLevel 2
        Abort
    ${EndIf}
!macroend

!macro RemoveOwnStartup
    ReadRegStr $0 HKCU "${RUN_KEY}" "${START_VALUE}"
    ${If} $0 == '"$INSTDIR\Lulu.exe"'
        DeleteRegValue HKCU "${RUN_KEY}" "${START_VALUE}"
    ${EndIf}
!macroend

Section "安装"
    !insertmacro RequireClosed
    SetOutPath "$INSTDIR"
    File /oname=Lulu.exe "${PAYLOAD}"
    File /oname=LICENSE.txt "..\LICENSE"
    ClearErrors
    WriteUninstaller "$INSTDIR\Uninstall.exe"
    WriteRegStr HKCU "${UNINSTALL_KEY}" "DisplayName" "${TITLE}"
    WriteRegStr HKCU "${UNINSTALL_KEY}" "Publisher" "cutelulu5"
    WriteRegStr HKCU "${UNINSTALL_KEY}" "DisplayVersion" "${APP_VERSION}"
    WriteRegStr HKCU "${UNINSTALL_KEY}" "DisplayIcon" '"$INSTDIR\Lulu.exe",0'
    WriteRegStr HKCU "${UNINSTALL_KEY}" "InstallLocation" "$INSTDIR"
    WriteRegStr HKCU "${UNINSTALL_KEY}" "UninstallString" '"$INSTDIR\Uninstall.exe"'
    WriteRegStr HKCU "${UNINSTALL_KEY}" "URLInfoAbout" "https://github.com/cutelulu5/oh-my-lulu"
    WriteRegDWORD HKCU "${UNINSTALL_KEY}" "NoModify" 1
    WriteRegDWORD HKCU "${UNINSTALL_KEY}" "NoRepair" 1
    ${If} ${Errors}
        MessageBox MB_ICONSTOP "未能登记卸载信息。请检查当前账户的写入权限，再重新安装。" /SD IDOK
        Abort
    ${EndIf}
    CreateShortcut "${MENU}\${SHORTCUT}" "$INSTDIR\Lulu.exe"
    ${If} $WantDesktop == ${BST_CHECKED}
        CreateShortcut "${DESK}\${SHORTCUT}" "$INSTDIR\Lulu.exe"
    ${Else}
        Delete "${DESK}\${SHORTCUT}"
    ${EndIf}
    ${If} $WantStartup == ${BST_CHECKED}
        ClearErrors
        WriteRegStr HKCU "${RUN_KEY}" "${START_VALUE}" '"$INSTDIR\Lulu.exe"'
        ${If} ${Errors}
            MessageBox MB_ICONEXCLAMATION "未能开启开机自启。稍后可以右键点桌宠，再勾选「登录时启动」。" /SD IDOK
        ${EndIf}
    ${Else}
        !insertmacro RemoveOwnStartup
    ${EndIf}
SectionEnd

Function .onInstSuccess
    IfSilent done
    ; An absent Run value is normal on first install. Report only errors
    ; from this launch, not a flag left behind by an optional registry read.
    ClearErrors
    Exec '"$INSTDIR\Lulu.exe"'
    IfErrors 0 done
    MessageBox MB_ICONEXCLAMATION "安装已完成。请从开始菜单打开 Oh My Lulu。" /SD IDOK
done:
FunctionEnd

Function un.onInit
    !insertmacro UserContext
    ${If} $INSTDIR != "${HOME}"
        MessageBox MB_ICONSTOP "请从 Windows 的「已安装的应用」中卸载 Oh My Lulu。" /SD IDOK
        Abort
    ${EndIf}
FunctionEnd

Section "Uninstall"
    !insertmacro RequireClosed
    ClearErrors
    Delete "$INSTDIR\Lulu.exe"
    ${If} ${Errors}
        MessageBox MB_ICONSTOP "无法移除桌宠。请退出桌宠后再试。" /SD IDOK
        Abort
    ${EndIf}
    !insertmacro RemoveOwnStartup
    Delete "${MENU}\${SHORTCUT}"
    Delete "${DESK}\${SHORTCUT}"
    DeleteRegKey HKCU "${UNINSTALL_KEY}"
    Delete "$INSTDIR\LICENSE.txt"
    Delete "$INSTDIR\Uninstall.exe"
    ; Never remove user data or recursively delete a directory.
    RMDir "$INSTDIR"
SectionEnd
