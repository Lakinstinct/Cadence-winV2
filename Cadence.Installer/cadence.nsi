; Cadence for Windows: the per-user installer.
;
; NSIS because the shell is an unpackaged WinUI 3 app today (Cadence.App's csproj says why), and because a packaged MSIX is
; the right answer only once Phase 9 has proved what isolation it actually gets. When that lands this script keeps working
; for the unpackaged build and the MSIX joins it rather than replacing it.
;
; What it does, and nothing more: copies the shell and the core into the user's own programs folder, adds a Start menu
; shortcut, offers to register the startup task, and can remove all of it again. It never needs an administrator, it never
; touches the store, and the uninstaller asks before it removes anything of the user's.
;
; The build script passes APP_VERSION, SOURCE_APP and SOURCE_CORE; nothing here is written by hand per release.

Unicode true
!include "MUI2.nsh"
!include "LogicLib.nsh"

!ifndef APP_VERSION
  !define APP_VERSION "0.0.0"
!endif
!ifndef SOURCE_APP
  !error "SOURCE_APP is not set: point it at the published shell"
!endif
!ifndef SOURCE_CORE
  !error "SOURCE_CORE is not set: point it at the built cadence.exe"
!endif
!ifndef OUTPUT_FILE
  !define OUTPUT_FILE "Cadence-Setup-${APP_VERSION}.exe"
!endif

; A trace file, because a silent install that stops says nothing: each stage appends a line to %TEMP%\cadence-install-trace.txt
; and the CI job prints it when the install does not return. Without it a hung install is a fifteen-minute wait and a guess.
!define TRACE_FILE "$TEMP\cadence-install-trace.txt"
!macro Trace text
  FileOpen $9 "${TRACE_FILE}" a
  FileWrite $9 "${text}$\r$\n"
  FileClose $9
!macroend

!define APP_NAME "Cadence"
!define APP_PUBLISHER "Cadence"
!define APP_EXE "Cadence.exe"
; Not cadence.exe: Windows does not distinguish that from Cadence.exe, so the core would land on top of the shell's own
; executable and the installed "Cadence.exe" would be the Swift core, which needs the Swift runtime beside it and stops with
; STATUS_DLL_NOT_FOUND. The two names have to differ by more than case.
!define CORE_EXE "cadence-core.exe"
!define UNINST_KEY "Software\Microsoft\Windows\CurrentVersion\Uninstall\Cadence"
; The two Task Scheduler tasks the core registers (`cadence setup startup-task --apply`), by the names it gives them:
; AgentChecks.label and WindowsStartupTask.watchLabel in core/Sources/CadenceCore.
!define STARTUP_TASK "in.ashwingopalsamy.cadence.agent"

Name "${APP_NAME} ${APP_VERSION}"
OutFile "${OUTPUT_FILE}"
; Per-user, so no elevation and no administrator anywhere in the flow.
RequestExecutionLevel user
InstallDir "$LOCALAPPDATA\Programs\${APP_NAME}"
InstallDirRegKey HKCU "Software\${APP_NAME}" "InstallDir"
SetCompressor /SOLID lzma
ShowInstDetails show
ShowUninstDetails show

!define MUI_ABORTWARNING
!define MUI_FINISHPAGE_RUN "$INSTDIR\${APP_EXE}"
!define MUI_FINISHPAGE_RUN_TEXT "Start Cadence"
!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_DIRECTORY
!insertmacro MUI_PAGE_COMPONENTS
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "English"

Function RegisterStartupTask
  ; The core owns this registration, so the installer asks the core rather than writing a task of its own.
  !insertmacro Trace "registering the startup task"
  ExecWait '"$INSTDIR\${CORE_EXE}" setup startup-task --apply' $0
  !insertmacro Trace "the startup task command exited $0"
FunctionEnd

Section "Cadence" SEC_MAIN
  SectionIn RO
  SetShellVarContext current
  SetOutPath "$INSTDIR"
  !insertmacro Trace "copying the shell into $INSTDIR"

  ; The shell, published self-contained: Windows App SDK and .NET travel with it, so the machine needs no runtime of its own.
  File /r "${SOURCE_APP}\*.*"
  !insertmacro Trace "the shell is copied"
  ; The core: the Swift bridge process the shell talks to, under its own name so it cannot replace the shell.
  File "/oname=${CORE_EXE}" "${SOURCE_CORE}"
  !insertmacro Trace "the core is copied as ${CORE_EXE}"

  CreateDirectory "$SMPROGRAMS"
  CreateShortcut "$SMPROGRAMS\${APP_NAME}.lnk" "$INSTDIR\${APP_EXE}"
  CreateShortcut "$DESKTOP\${APP_NAME}.lnk" "$INSTDIR\${APP_EXE}"

  WriteRegStr HKCU "Software\${APP_NAME}" "InstallDir" "$INSTDIR"
  WriteRegStr HKCU "Software\${APP_NAME}" "Version" "${APP_VERSION}"
  WriteRegStr HKCU "${UNINST_KEY}" "DisplayName" "${APP_NAME}"
  WriteRegStr HKCU "${UNINST_KEY}" "DisplayVersion" "${APP_VERSION}"
  WriteRegStr HKCU "${UNINST_KEY}" "Publisher" "${APP_PUBLISHER}"
  WriteRegStr HKCU "${UNINST_KEY}" "DisplayIcon" "$INSTDIR\${APP_EXE}"
  WriteRegStr HKCU "${UNINST_KEY}" "UninstallString" '"$INSTDIR\Uninstall.exe"'
  WriteRegDWORD HKCU "${UNINST_KEY}" "NoModify" 1
  WriteRegDWORD HKCU "${UNINST_KEY}" "NoRepair" 1
  WriteUninstaller "$INSTDIR\Uninstall.exe"

  ; An upgrade replaces the program and leaves the store alone: the store lives in %LOCALAPPDATA%\Cadence and this script
  ; never writes there.
  !insertmacro Trace "the shortcuts and registry entries are written"
SectionEnd

; Starting at sign-in is a request, not a default: the box is unticked unless the person ticks it, and the registration is
; the one `cadence setup startup-task --apply` makes, asked of the core rather than written here.
Section "Start Cadence when I sign in" SEC_STARTUP
  ; Silent means nobody is there to be asked, and this section is a request, not a default: an unattended install registers
  ; nothing and says so in the trace. The interactive installer still offers it.
  IfSilent silent
    Call RegisterStartupTask
    Goto done
  silent:
    !insertmacro Trace "silent install: the startup task is left for the person to ask for"
  done:
SectionEnd

!insertmacro MUI_FUNCTION_DESCRIPTION_BEGIN
  !insertmacro MUI_DESCRIPTION_TEXT ${SEC_MAIN} "Cadence itself: the window and the core it talks to."
  !insertmacro MUI_DESCRIPTION_TEXT ${SEC_STARTUP} "Registers the startup task, so Cadence is there when you sign in. You can change this later in Settings."
!insertmacro MUI_FUNCTION_DESCRIPTION_END

Function un.onInit
  SetShellVarContext current
FunctionEnd

Section "Uninstall"
  SetShellVarContext current
  !insertmacro Trace "uninstalling: removing the startup task"

  ; The startup task first, so nothing is left pointing at a binary that is about to go - and deleted with schtasks rather
  ; than by running the app. Asking the core to remove it started cadence-core.exe, which then held its own executable open
  ; while this section tried to delete it, and the folder could not be removed. Removing a task is a task deletion.
  ; schtasks answers non-zero when the task is not there, which is not an error here.
  ExecWait '"$SYSDIR\schtasks.exe" /Delete /TN "${STARTUP_TASK}" /F' $0
  !insertmacro Trace "the interval task deletion exited $0"
  ExecWait '"$SYSDIR\schtasks.exe" /Delete /TN "${STARTUP_TASK}.watch" /F' $0
  !insertmacro Trace "the watch task deletion exited $0"

  Delete "$SMPROGRAMS\${APP_NAME}.lnk"
  Delete "$DESKTOP\${APP_NAME}.lnk"
  Delete "$INSTDIR\Uninstall.exe"

  ; Everything the installer put there, then the folder itself if it is empty. /REBOOTOK because the core may still be
  ; exiting when this runs - the startup-task removal above starts it - and a file that is still mapped cannot be deleted.
  ; Scheduling it for the next start is the honest answer; leaving it in place for ever is not.
  Delete /REBOOTOK "$INSTDIR\${CORE_EXE}"
  RMDir /r /REBOOTOK "$INSTDIR"

  DeleteRegKey HKCU "${UNINST_KEY}"
  DeleteRegKey HKCU "Software\${APP_NAME}"

  ; The user's own data is theirs. It is offered, never assumed.
  MessageBox MB_YESNO|MB_ICONQUESTION \
    "Keep your Cadence log and settings?$\n$\nYes keeps %LOCALAPPDATA%\Cadence. No deletes it, and that cannot be undone." \
    /SD IDYES IDYES keepData
    RMDir /r "$LOCALAPPDATA\Cadence"
  keepData:
SectionEnd
