; KAMODA in one single file. A double click puts the game into the user's own programs folder (Windows asks for no administrator) and starts it.
; Opened again, wherever the file lies by then, it only starts the game. If the game does not come up, it is put there anew.
Unicode true
!include "MUI2.nsh"
!include "LogicLib.nsh"
Name "KAMODA"
Caption "KAMODA"
OutFile "${OUT}"
InstallDir "$LOCALAPPDATA\Programs\KAMODA"
RequestExecutionLevel user
ManifestDPIAware true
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
!define MUI_PAGE_HEADER_TEXT "$(HEAD)"
!define MUI_PAGE_HEADER_SUBTEXT "$(UNDER)"
AutoCloseWindow true
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "English"
!insertmacro MUI_LANGUAGE "Turkish"
LangString HEAD ${LANG_ENGLISH} "KAMODA is getting ready"
LangString HEAD ${LANG_TURKISH} "KAMODA hazırlanıyor"
LangString UNDER ${LANG_ENGLISH} "Only the first time, less than a minute. The game opens by itself."
LangString UNDER ${LANG_TURKISH} "Yalnızca ilk açılışta olur, bir dakikadan kısa sürer. Oyun kendiliğinden açılacak."
LangString SHUT ${LANG_ENGLISH} "Closing the older game"
LangString SHUT ${LANG_TURKISH} "Eski oyun kapatılıyor"
LangString PUT ${LANG_ENGLISH} "Putting the game's files in place"
LangString PUT ${LANG_TURKISH} "Oyunun dosyaları yerleştiriliyor"
LangString GOES ${LANG_ENGLISH} "The game is opening, please wait"
LangString GOES ${LANG_TURKISH} "Oyun açılıyor, biraz bekle"
LangString OPEN ${LANG_ENGLISH} "KAMODA is still running. Close the game, then press Retry."
LangString OPEN ${LANG_TURKISH} "KAMODA hâlâ açık. Oyunu kapat, sonra Yeniden Dene'ye bas."
LangString GONE ${LANG_ENGLISH} "Files of the game have disappeared. An antivirus program has probably removed them. Allow KAMODA there, then open this file again.$\r$\n$\r$\nMissing: $R4"
LangString GONE ${LANG_TURKISH} "Oyunun bazı dosyaları silindi. Bunu büyük olasılıkla antivirüs programı yaptı. Orada KAMODA'ya izin ver, sonra bu dosyayı yeniden aç.$\r$\n$\r$\nEksik dosya: $R4"
LangString LATE ${LANG_ENGLISH} "The game is in place, but its window has not opened yet. Press Retry to start it once more."
LangString LATE ${LANG_TURKISH} "Oyun kuruldu ama penceresi henüz açılmadı. Yeniden başlatmak için Yeniden Dene'ye bas."
!define REG "Software\Microsoft\Windows\CurrentVersion\Uninstall\KAMODA"
!define GAMEWIN "Chrome_WidgetWin_1" ; the class of the game's window

Function whole ; $R4: the first file that is missing, empty when the game is complete
  StrCpy $R4 ""
  !macro there F
    ${If} $R4 == ""
    ${AndIfNot} ${FileExists} "$INSTDIR\${F}"
      StrCpy $R4 "${F}"
    ${EndIf}
  !macroend
  !insertmacro there "KAMODA.exe"
  !insertmacro there "icudtl.dat"
  !insertmacro there "resources.pak"
  !insertmacro there "v8_context_snapshot.bin"
  !insertmacro there "ffmpeg.dll"
  !insertmacro there "d3dcompiler_47.dll"
  !insertmacro there "resources\app\main.js"
  !insertmacro there "resources\app\oyun\index.html"
  !insertmacro there "resources\app\oyun\js\main.js"
FunctionEnd

Function play ; starts the game and waits up to $R7 quarters of a second for its window. $R9: 1 when it is there
  StrCpy $R9 0
  System::Call 'user32::AllowSetForegroundWindow(i -1)'
  SetOutPath "$INSTDIR"
  ClearErrors
  Exec '"$INSTDIR\KAMODA.exe"'
  ${If} ${Errors}
    Return
  ${EndIf}
  ${For} $R8 1 $R7
    FindWindow $R6 "${GAMEWIN}" "KAMODA"
    ${If} $R6 <> 0
      StrCpy $R9 1
      Return
    ${EndIf}
    Sleep 250
  ${Next}
FunctionEnd

Function shut ; a game that is still open is asked to close (it saves by itself), so that its files can be replaced. $R9: 1 when nothing holds them any more
  ${For} $R8 1 48
    StrCpy $R9 1
    ${IfNot} ${FileExists} "$INSTDIR\KAMODA.exe"
      Return
    ${EndIf}
    ClearErrors
    Delete "$INSTDIR\KAMODA.exe" ; fails while the game is running
    ${IfNot} ${Errors}
      Return
    ${EndIf}
    StrCpy $R9 0
    ${If} $R8 = 1
      DetailPrint "$(SHUT)"
    ${EndIf}
    ${If} $R8 = 1
    ${OrIf} $R8 = 12
      FindWindow $R6 "${GAMEWIN}" "KAMODA"
      ${If} $R6 <> 0
        System::Call 'user32::PostMessage(p $R6, i 16, p 0, p 0)' ; as if its window had been closed
      ${EndIf}
    ${EndIf}
    ${If} $R8 = 28 ; seven seconds: a copy without a window is left over
      System::Call 'kernel32::GetCurrentProcessId() i .R5'
      nsExec::Exec 'taskkill /F /FI "IMAGENAME eq KAMODA.exe" /FI "PID ne $R5"'
      Pop $R5
    ${EndIf}
    Sleep 250
  ${Next}
FunctionEnd

Function .onInit ; the same or a newer game is already there and complete: start it
  System::Call 'kernel32::CreateMutex(p 0, i 0, t "KAMODA-hazirlik") p .r1 ?e'
  Pop $0
  ${If} $0 = 183 ; this file is already at work
    Quit
  ${EndIf}
  ${If} ${Silent}
    Return
  ${EndIf}
  ReadRegDWORD $0 HKCU "${REG}" "Yapim"
  Call whole
  ${If} $0 >= ${STAMP}
  ${AndIf} $R4 == ""
    StrCpy $R7 120
    Call play
    ${If} $R9 = 1
      Quit
    ${EndIf}
  ${EndIf}
FunctionEnd

Section
  SetDetailsPrint textonly
  ${Do}
    Call shut
    ${If} $R9 = 1
      ${Break}
    ${EndIf}
    MessageBox MB_RETRYCANCEL|MB_ICONEXCLAMATION "$(OPEN)" /SD IDCANCEL IDRETRY +2
    Abort
  ${Loop}
  DetailPrint "$(PUT)"
  SetDetailsPrint none
  SetOutPath "$INSTDIR"
  RMDir /r "$INSTDIR\resources" ; an older version of the game; what the player has saved lies elsewhere
  File /r "${DIR}/*.*"
  CreateShortCut "$SMPROGRAMS\KAMODA.lnk" "$INSTDIR\KAMODA.exe"
  ${If} $EXEDIR == $DESKTOP ; this file lies there already, one icon is enough
    Delete "$DESKTOP\KAMODA.lnk"
  ${Else}
    CreateShortCut "$DESKTOP\KAMODA.lnk" "$INSTDIR\KAMODA.exe"
  ${EndIf}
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
  SetDetailsPrint textonly
  ${IfNot} ${Silent}
    ${Do}
      DetailPrint "$(GOES)"
      Sleep 300
      Call whole ; something may have taken files away in the meantime
      ${If} $R4 != ""
        MessageBox MB_OK|MB_ICONEXCLAMATION "$(GONE)"
        Abort
      ${EndIf}
      StrCpy $R7 240
      Call play
      ${If} $R9 = 1
        ${Break}
      ${EndIf}
      MessageBox MB_RETRYCANCEL|MB_ICONEXCLAMATION "$(LATE)" IDRETRY +2
      ${Break}
    ${Loop}
  ${EndIf}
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
