Unicode true
RequestExecutionLevel user
SetCompressor /SOLID lzma

!include "MUI2.nsh"
!include "x64.nsh"

!define UNINSTALL_KEY "Software\Microsoft\Windows\CurrentVersion\Uninstall\RadioMaker"

Name "RadioMaker"
OutFile "${SETUP_FILE}"
InstallDir "$LOCALAPPDATA\Programs\RadioMaker"
Icon "${APP_ICON}"
UninstallIcon "${APP_ICON}"

VIProductVersion "${FILE_VERSION}"
!macro VersionKeys Language
    VIAddVersionKey /LANG=${Language} "ProductName" "RadioMaker"
    VIAddVersionKey /LANG=${Language} "ProductVersion" "${PRODUCT_VERSION}"
    VIAddVersionKey /LANG=${Language} "FileVersion" "${FILE_VERSION}"
    VIAddVersionKey /LANG=${Language} "FileDescription" "RadioMaker Setup"
    VIAddVersionKey /LANG=${Language} "CompanyName" "Christian Adrian Del Monte"
    VIAddVersionKey /LANG=${Language} "LegalCopyright" "© 2026 Christian Adrian Del Monte"
!macroend

!define MUI_ABORTWARNING
!define MUI_FINISHPAGE_RUN "$INSTDIR\app\RadioMaker.exe"
!define MUI_LANGDLL_REGISTRY_ROOT HKCU
!define MUI_LANGDLL_REGISTRY_KEY "${UNINSTALL_KEY}"
!define MUI_LANGDLL_REGISTRY_VALUENAME "InstallerLanguage"
!define MUI_LANGDLL_ALWAYSSHOW

!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "English"
!insertmacro MUI_LANGUAGE "Spanish"
!insertmacro VersionKeys ${LANG_ENGLISH}
!insertmacro VersionKeys ${LANG_SPANISH}

LangString RequiresX64 ${LANG_ENGLISH} "RadioMaker requires 64-bit Windows."
LangString RequiresX64 ${LANG_SPANISH} "RadioMaker requiere Windows de 64 bits."
LangString CloseApps ${LANG_ENGLISH} "Close RadioMaker, RMVoice, RMWave, and RMCast before continuing."
LangString CloseApps ${LANG_SPANISH} "Cerrá RadioMaker, RMVoice, RMWave y RMCast antes de continuar."
LangString UpgradeFailed ${LANG_ENGLISH} "The previous RadioMaker installation could not be removed."
LangString UpgradeFailed ${LANG_SPANISH} "No se pudo quitar la instalación anterior de RadioMaker."

Function .onInit
    SetShellVarContext current
    !insertmacro MUI_LANGDLL_DISPLAY
    ${IfNot} ${RunningX64}
        MessageBox MB_ICONSTOP "$(RequiresX64)" /SD IDOK
        SetErrorLevel 1
        Quit
    ${EndIf}
    ReadRegStr $0 HKCU "${UNINSTALL_KEY}" "InstallLocation"
    ${If} $0 != ""
        StrCpy $INSTDIR $0
    ${EndIf}
FunctionEnd

!macro CheckExecutable RelativePath
    ${If} ${FileExists} "$INSTDIR\app\${RelativePath}"
        ClearErrors
        FileOpen $0 "$INSTDIR\app\${RelativePath}" a
        ${If} ${Errors}
            StrCpy $1 "1"
        ${Else}
            FileClose $0
        ${EndIf}
    ${EndIf}
!macroend

Function un.onInit
    SetShellVarContext current
    !insertmacro MUI_UNGETLANGUAGE
    StrCpy $1 "0"
    !insertmacro CheckExecutable "RadioMaker.exe"
    !insertmacro CheckExecutable "Addons\RMVoice\RMVoice.exe"
    !insertmacro CheckExecutable "Addons\RMWave\RMWave.exe"
    !insertmacro CheckExecutable "Addons\RMCast\RMCast.exe"
    ${If} $1 == "1"
        MessageBox MB_ICONSTOP "$(CloseApps)" /SD IDOK
        SetErrorLevel 1
        Quit
    ${EndIf}
FunctionEnd

Section "RadioMaker"
    IfFileExists "$INSTDIR\Uninstall.exe" 0 install_files
    ClearErrors
    ExecWait '"$INSTDIR\Uninstall.exe" /S _?=$INSTDIR' $0
    ${If} ${Errors}
    ${OrIf} $0 != 0
        MessageBox MB_ICONSTOP "$(UpgradeFailed)$\r$\n$(CloseApps)" /SD IDOK
        SetErrorLevel 1
        Quit
    ${EndIf}

install_files:
    SetOutPath "$INSTDIR\app"
    SetOverwrite on
    File /r "${PUBLISH_DIR}\*"
    File /oname=LICENSE "${PROJECT_LICENSE}"
    WriteUninstaller "$INSTDIR\Uninstall.exe"
    CreateShortcut "$SMPROGRAMS\RadioMaker.lnk" "$INSTDIR\app\RadioMaker.exe"

    WriteRegStr HKCU "${UNINSTALL_KEY}" "DisplayName" "RadioMaker"
    WriteRegStr HKCU "${UNINSTALL_KEY}" "DisplayVersion" "${PRODUCT_VERSION}"
    WriteRegStr HKCU "${UNINSTALL_KEY}" "Publisher" "Christian Adrian Del Monte"
    WriteRegStr HKCU "${UNINSTALL_KEY}" "InstallLocation" "$INSTDIR"
    WriteRegStr HKCU "${UNINSTALL_KEY}" "DisplayIcon" "$INSTDIR\app\RadioMaker.exe"
    WriteRegStr HKCU "${UNINSTALL_KEY}" "UninstallString" '$\"$INSTDIR\Uninstall.exe$\"'
    WriteRegStr HKCU "${UNINSTALL_KEY}" "QuietUninstallString" '$\"$INSTDIR\Uninstall.exe$\" /S'
    WriteRegStr HKCU "${UNINSTALL_KEY}" "InstallerLanguage" "$LANGUAGE"
    WriteRegDWORD HKCU "${UNINSTALL_KEY}" "NoModify" 1
    WriteRegDWORD HKCU "${UNINSTALL_KEY}" "NoRepair" 1
SectionEnd

Section "Uninstall"
    SetOutPath "$LOCALAPPDATA"
    !include "${UNINSTALL_LIST}"
    Delete "$INSTDIR\app\LICENSE"
    RMDir "$INSTDIR\app"
    Delete "$SMPROGRAMS\RadioMaker.lnk"
    DeleteRegKey HKCU "${UNINSTALL_KEY}"
    Delete "$INSTDIR\Uninstall.exe"
    RMDir "$INSTDIR"
SectionEnd
