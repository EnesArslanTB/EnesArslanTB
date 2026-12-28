; KAMODA in one single file. A double click puts the game into the user's own programs folder (Windows asks for no administrator), leaves an icon on the desktop
; and starts the game. Opened again, wherever the file lies by then, it only starts the game.
Unicode true
!include "MUI2.nsh"
!include "FileFunc.nsh"
Name "KAMODA"
OutFile "${OUT}"
InstallDir "$LOCALAPPDATA\Programs\KAMODA"
RequestExecutionLevel user
!ifdef HIZLI
  SetCompressor zlib
!else
  SetCompressor /SOLID lzma
  SetCompressorDictSize 64
!endif
BrandingText "KAMODA ${VER}"
ShowInstDetails nevershow
VIProductVersion "${VER}.0"
VIAddVersionKey /LANG=0 "ProductName" "KAMODA"
VIAddVersionKey /LANG=0 "FileDescription" "KAMODA"
VIAddVersionKey /LANG=0 "FileVersion" "${VER}"
VIAddVersionKey /LANG=0 "ProductVersion" "${VER}"
VIAddVersionKey /LANG=0 "LegalCopyright" "KAMODA"
!define MUI_ICON "${ICON}"
!define MUI_UNICON "${ICON}"
AutoCloseWindow true
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "English"
!insertmacro MUI_LANGUAGE "Turkish"
LangString OPEN ${LANG_ENGLISH} "KAMODA is running. Close the game, then press Retry."
LangString OPEN ${LANG_TURKISH} "KAMODA açık. Oyunu kapat, sonra Yeniden Dene'ye bas."
!define REG "Software\Microsoft\Windows\CurrentVersion\Uninstall\KAMODA"

Function .onInit ; the same or a newer game is already there and complete: start it
  IfSilent go
  ReadRegDWORD $0 HKCU "${REG}" "Yapim"
  IntCmp $0 ${STAMP} there go there
  there:
  IfFileExists "$INSTDIR\KAMODA.exe" 0 go
  IfFileExists "$INSTDIR\icudtl.dat" 0 go
  IfFileExists "$INSTDIR\resources\app\oyun\index.html" 0 go
  Exec '"$INSTDIR\KAMODA.exe"'
  Quit
  go:
FunctionEnd

Function .onInstSuccess
  IfSilent done
  Exec '"$INSTDIR\KAMODA.exe"'
  done:
FunctionEnd

Section
  SetOutPath "$INSTDIR"
  again:
  IfFileExists "$INSTDIR\KAMODA.exe" 0 free
  ClearErrors
  Delete "$INSTDIR\KAMODA.exe" ; fails while the game is running
  IfErrors 0 free
  MessageBox MB_RETRYCANCEL|MB_ICONEXCLAMATION "$(OPEN)" /SD IDCANCEL IDRETRY again
  Abort
  free:
  RMDir /r "$INSTDIR\resources" ; an older version of the game; what the player has saved lies elsewhere
  File /r "${DIR}/*.*"
  CreateShortCut "$SMPROGRAMS\KAMODA.lnk" "$INSTDIR\KAMODA.exe"
  CreateShortCut "$DESKTOP\KAMODA.lnk" "$INSTDIR\KAMODA.exe"
  WriteUninstaller "$INSTDIR\Kaldir.exe"
  WriteRegStr HKCU "${REG}" "DisplayName" "KAMODA"
  WriteRegStr HKCU "${REG}" "DisplayIcon" "$INSTDIR\KAMODA.exe"
  WriteRegStr HKCU "${REG}" "DisplayVersion" "${VER}"
  WriteRegDWORD HKCU "${REG}" "Yapim" ${STAMP}
  WriteRegStr HKCU "${REG}" "Publisher" "KAMODA"
  WriteRegStr HKCU "${REG}" "UninstallString" '"$INSTDIR\Kaldir.exe"'
  WriteRegStr HKCU "${REG}" "QuietUninstallString" '"$INSTDIR\Kaldir.exe" /S'
  WriteRegDWORD HKCU "${REG}" "NoModify" 1
  WriteRegDWORD HKCU "${REG}" "NoRepair" 1
  WriteRegDWORD HKCU "${REG}" "EstimatedSize" ${KB}
SectionEnd

Section "Uninstall" ; only what the installer has written; kept games stay
  Delete "$SMPROGRAMS\KAMODA.lnk"
  Delete "$DESKTOP\KAMODA.lnk"
  IfFileExists "$INSTDIR\KAMODA.exe" 0 done
  RMDir /r "$INSTDIR\resources"
  RMDir /r "$INSTDIR\locales"
  Delete "$INSTDIR\*.dll"
  Delete "$INSTDIR\*.pak"
  Delete "$INSTDIR\*.bin"
  Delete "$INSTDIR\*.dat"
  Delete "$INSTDIR\KAMODA.exe"
  Delete "$INSTDIR\LICENSE.electron.txt"
  Delete "$INSTDIR\LICENSES.chromium.html"
  Delete "$INSTDIR\vk_swiftshader_icd.json"
  Delete "$INSTDIR\version"
  Delete "$INSTDIR\OKU.txt"
  Delete "$INSTDIR\Kaldir.exe"
  RMDir "$INSTDIR"
  done:
  DeleteRegKey HKCU "${REG}"
SectionEnd
