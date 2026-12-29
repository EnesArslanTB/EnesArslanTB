; KAMODA in one single file. A double click puts the game into the user's own programs folder (Windows asks for no administrator) and starts it.
; Opened again, wherever the file lies by then, it only starts the game. If the game does not come up, it is put there anew.
; The few words that are built into NSIS itself (an incomplete download, a disk that takes nothing) are changed by yap.mjs.
; Whatever keeps the game from opening is told in plain words: a Windows it cannot run on, a full disk, an antivirus program, a rule of Windows.
Unicode true
!include "MUI2.nsh"
!include "LogicLib.nsh"
!include "WinVer.nsh"
!include "x64.nsh"
Name "KAMODA"
Caption "KAMODA"
OutFile "${OUT}"
InstallDir "$LOCALAPPDATA\Programs\KAMODA"
RequestExecutionLevel user
ManifestDPIAware true
!ifdef HIZLI
  SetCompressor zlib
!else
  SetCompressor lzma ; not /SOLID: that would write everything into a second, temporary file of 340 MB first
  SetCompressorDictSize 64
!endif
BrandingText "KAMODA ${VER}"
ShowInstDetails nevershow
AllowSkipFiles off ; a game without one of its files is of no use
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
LangString OPEN ${LANG_ENGLISH} "KAMODA is still running. Close the game, then press Retry. If that does not help, restart the computer."
LangString OPEN ${LANG_TURKISH} "KAMODA hâlâ açık. Oyunu kapat, sonra Yeniden Dene'ye bas. Olmazsa bilgisayarı yeniden başlat."
LangString GONE ${LANG_ENGLISH} "Files of the game have disappeared. An antivirus program has probably removed them. Allow KAMODA there, then open this file again.$\r$\n$\r$\nMissing: $R4"
LangString GONE ${LANG_TURKISH} "Oyunun bazı dosyaları silindi. Bunu büyük olasılıkla antivirüs programı yaptı. Orada KAMODA'ya izin ver, sonra bu dosyayı yeniden aç.$\r$\n$\r$\nEksik dosya: $R4"
LangString OLD ${LANG_ENGLISH} "KAMODA does not run on this computer.$\r$\n$\r$\nThe game needs Windows 10 or Windows 11, 64 bit.$\r$\nThis computer has: $What"
LangString OLD ${LANG_TURKISH} "KAMODA bu bilgisayarda açılmaz.$\r$\n$\r$\nOyun için 64 bit Windows 10 ya da Windows 11 gerekir.$\r$\nBu bilgisayarda olan: $What"
LangString ROOM ${LANG_ENGLISH} "There is not enough room on the disk.$\r$\n$\r$\nKAMODA needs ${NEED} MB, only $What MB are free. Make some room, then press Retry."
LangString ROOM ${LANG_TURKISH} "Diskte yeterli yer yok.$\r$\n$\r$\nKAMODA için ${NEED} MB boş yer gerekir, şu an $What MB var. Yer aç, sonra Yeniden Dene'ye bas."
LangString NOT ${LANG_ENGLISH} "Windows did not let the game start.$\r$\n$\r$\n$Tip$\r$\n$\r$\n$Why"
LangString NOT ${LANG_TURKISH} "Windows oyunu başlatmadı.$\r$\n$\r$\n$Tip$\r$\n$\r$\n$Why"
LangString RULE ${LANG_ENGLISH} "Smart App Control in Windows blocks programs without a paid signature. It can be switched off under Windows Security, App and browser control. That lowers the protection of the computer, so ask its owner first."
LangString RULE ${LANG_TURKISH} "Windows'un Akıllı Uygulama Denetimi, paralı imzası olmayan programları engeller. Windows Güvenliği, Uygulama ve tarayıcı denetimi sayfasından kapatılabilir. Bu, bilgisayarın korumasını azaltır, önce bilgisayarın sahibine sor."
LangString VIRUS ${LANG_ENGLISH} "An antivirus program has probably stopped it. Allow KAMODA there, then press Retry."
LangString VIRUS ${LANG_TURKISH} "Bunu büyük olasılıkla antivirüs programı yaptı. Orada KAMODA'ya izin ver, sonra Yeniden Dene'ye bas."
LangString BOSS ${LANG_ENGLISH} "Whoever looks after this computer does not allow new programs. That is usual at schools and at work. Try another computer."
LangString BOSS ${LANG_TURKISH} "Bu bilgisayarın yöneticisi yeni program açılmasına izin vermiyor. Okul ve iş bilgisayarlarında böyle olur. Başka bir bilgisayarda dene."
LangString CHIP ${LANG_ENGLISH} "The processor of this computer is too old for the game."
LangString CHIP ${LANG_TURKISH} "Bu bilgisayarın işlemcisi oyun için çok eski."
LangString ASK ${LANG_ENGLISH} "Press Retry. If this window comes again, send a picture of it to whoever gave you the game."
LangString ASK ${LANG_TURKISH} "Yeniden Dene'ye bas. Bu pencere yine gelirse fotoğrafını çekip oyunu sana verene gönder."
LangString LATE ${LANG_ENGLISH} "The game is in place, but its window has not opened yet. Press Retry to start it once more."
LangString LATE ${LANG_TURKISH} "Oyun kuruldu ama penceresi henüz açılmadı. Yeniden başlatmak için Yeniden Dene'ye bas."
!define REG "Software\Microsoft\Windows\CurrentVersion\Uninstall\KAMODA"
!define GAMEWIN "Chrome_WidgetWin_1" ; the class of the game's window
Var What ; what this computer has: its Windows, its free room
Var Code ; the number Windows gives when the game does not start, or the one the game ended with
Var Why
Var Tip
Var Hand ; the running game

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

Function fits ; $What: the Windows of this computer when the game cannot run on it, else empty
  StrCpy $What ""
  ${If} ${AtLeastWin10}
    ${If} ${RunningX64}
      ${IfNot} ${IsNativeARM64}
      ${OrIf} ${AtLeastBuild} 22000 ; there Windows 11 also runs programs that were made for other processors
        Return
      ${EndIf}
    ${EndIf}
    StrCpy $What "Windows 10"
  ${ElseIf} ${AtLeastWin8.1}
    StrCpy $What "Windows 8.1"
  ${ElseIf} ${AtLeastWin8}
    StrCpy $What "Windows 8"
  ${ElseIf} ${AtLeastWin7}
    StrCpy $What "Windows 7"
  ${ElseIf} ${AtLeastWinVista}
    StrCpy $What "Windows Vista"
  ${Else}
    StrCpy $What "Windows XP"
  ${EndIf}
  ${If} ${IsNativeARM64}
    StrCpy $What "$What, ARM"
  ${ElseIfNot} ${RunningX64}
    StrCpy $What "$What, 32 bit"
  ${EndIf}
FunctionEnd

Function room ; $What: the free room in MB when it is too little, else empty
  StrCpy $What ""
  System::Call 'kernel32::GetDiskFreeSpaceEx(t "$LOCALAPPDATA", *l .R5, *l, *l) i .R6'
  ${If} $R6 = 0 ; not to be found out
  ${OrIf} ${FileExists} "$INSTDIR\icudtl.dat" ; an older game gives its room to the new one
    Return
  ${EndIf}
  System::Int64Op $R5 / 1048576
  Pop $R5
  ${If} $R5 < ${NEED}
    StrCpy $What $R5
  ${EndIf}
FunctionEnd

Function play ; starts the game and waits up to $R7 quarters of a second for its window. $R9: 1 when it is there, 2 when the game has said itself what is wrong, 3 when it did not start ($Code) and 0 when nothing has come
  StrCpy $R9 0
  System::Call 'user32::AllowSetForegroundWindow(i -1)'
  SetOutPath "$INSTDIR"
  System::Call '*(i 68, p 0, p 0, p 0, i 0, i 0, i 0, i 0, i 0, i 0, i 0, i 0, i 0, p 0, p 0, p 0, p 0) p .R5' ; STARTUPINFO
  System::Call '*(p 0, p 0, i 0, i 0) p .R6' ; PROCESS_INFORMATION
  System::Call 'kernel32::CreateProcess(t "$INSTDIR\KAMODA.exe", t `"$INSTDIR\KAMODA.exe"`, p 0, p 0, i 0, i 0x04000000, p 0, t "$INSTDIR", p R5, p R6) i .R4 ?e'
  Pop $Code
  System::Call '*$R6(p .R3, p .R2, i, i)'
  StrCpy $Hand $R3
  System::Free $R5
  System::Free $R6
  ${If} $R4 = 0
    StrCpy $R9 3
    Return
  ${EndIf}
  System::Call 'kernel32::CloseHandle(p $R2)' ; the thread's
  ${For} $R8 1 $R7
    FindWindow $R6 "${GAMEWIN}" "KAMODA"
    ${If} $R6 <> 0
      StrCpy $R9 1
      ${For} $R8 1 60 ; it is there before it can be seen: this window stays until then, so that the screen is never empty
        System::Call 'user32::IsWindowVisible(p R6) i .R5'
        ${If} $R5 <> 0
          Sleep 1000 ; its first picture
          ${Break}
        ${EndIf}
        Sleep 250
      ${Next}
      ${Break}
    ${EndIf}
    ${If} $Hand = 0
      Sleep 250
    ${Else}
      System::Call 'kernel32::WaitForSingleObject(p $Hand, i 250) i .R5'
      ${If} $R5 = 0 ; it is over. 0: the game was running already, or it starts itself once more to draw in another way
        System::Call 'kernel32::GetExitCodeProcess(p $Hand, *i .R5)'
        System::Call 'kernel32::CloseHandle(p $Hand)'
        StrCpy $Hand 0
        ${If} $R5 = 77
          StrCpy $R9 2
          ${Break}
        ${ElseIf} $R5 <> 0
          StrCpy $Code $R5
          StrCpy $R9 3
          ${Break}
        ${EndIf}
      ${EndIf}
    ${EndIf}
  ${Next}
  ${If} $Hand <> 0
    System::Call 'kernel32::CloseHandle(p $Hand)'
    StrCpy $Hand 0
  ${EndIf}
FunctionEnd

Function explain ; $Code -> $Tip: what it means and what helps, $Why: Windows' own words and the number
  !ifdef DENEME ; only for tests: the number somebody else's computer would give
    StrCpy $Code ${DENEME}
  !endif
  StrCpy $Tip "$(ASK)"
  StrCpy $Why ""
  ${If} $Code >= 4550 ; the numbers of the rules of Windows
  ${AndIf} $Code < 4600
  ${OrIf} $Code = 0xC0000428 ; the same, met on the way in
  ${OrIf} $Code = 0xC0E90002
    StrCpy $Tip "$(RULE)"
  ${ElseIf} $Code = 5
  ${OrIf} $Code = 225
  ${OrIf} $Code = 226
  ${OrIf} $Code = 2
  ${OrIf} $Code = 3
  ${OrIf} $Code = 0xC0000135 ; a part of the game is not there any more
    StrCpy $Tip "$(VIRUS)"
  ${ElseIf} $Code = 786
  ${OrIf} $Code = 1260
    StrCpy $Tip "$(BOSS)"
  ${ElseIf} $Code = 0xC000001D
    StrCpy $Tip "$(CHIP)"
  ${EndIf}
  ${If} $Code > 0
    System::Call '*(t "KAMODA.exe", t "KAMODA.exe", t "KAMODA.exe", t "KAMODA.exe") p .R6' ; what stands for %1 in some of them
    System::Call 'kernel32::FormatMessage(i 0x3000, p 0, i $Code, i 0, t .R3, i 400, p R6) i .R5'
    System::Free $R6
    StrCpy $Why $R3
    ${If} $R5 = 0
      StrCpy $Why ""
    ${Else} ; without the end of the line
      ${Do}
        StrCpy $R5 $Why 1 -1
        ${If} $R5 != "$\r"
        ${AndIf} $R5 != "$\n"
        ${AndIf} $R5 != " "
          ${Break}
        ${EndIf}
        StrCpy $Why $Why -1
      ${Loop}
      StrCpy $Why "$Why "
    ${EndIf}
    StrCpy $Why "$Why(KAMODA ${VER}, $Code)"
  ${Else}
    IntFmt $R5 "0x%08X" $Code
    StrCpy $Why "(KAMODA ${VER}, $R5)"
  ${EndIf}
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
  ${If} $0 = 183 ; this file is already at work: its window comes to the front
    FindWindow $1 "#32770" "KAMODA"
    ${If} $1 <> 0
      System::Call 'user32::ShowWindow(p $1, i 9)'
      System::Call 'user32::SetForegroundWindow(p $1)'
    ${EndIf}
    Quit
  ${EndIf}
  Call fits
  ${If} $What != ""
    MessageBox MB_OK|MB_ICONEXCLAMATION "$(OLD)" /SD IDOK
    SetErrorLevel 3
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
    ${OrIf} $R9 = 2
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
    Quit
  ${Loop}
  ${Do}
    Call room
    ${If} $What == ""
      ${Break}
    ${EndIf}
    MessageBox MB_RETRYCANCEL|MB_ICONEXCLAMATION "$(ROOM)" /SD IDCANCEL IDRETRY +2
    Quit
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
        Quit
      ${EndIf}
      StrCpy $R7 240
      Call play
      ${If} $R9 = 1
      ${OrIf} $R9 = 2
        ${Break}
      ${EndIf}
      Call whole ; or only now, while the game was starting
      ${If} $R4 != ""
        MessageBox MB_OK|MB_ICONEXCLAMATION "$(GONE)"
        Quit
      ${EndIf}
      ${If} $R9 = 3
        Call explain
        MessageBox MB_RETRYCANCEL|MB_ICONEXCLAMATION "$(NOT)" IDRETRY again
        ${Break}
      ${EndIf}
      MessageBox MB_RETRYCANCEL|MB_ICONEXCLAMATION "$(LATE)" IDRETRY again
      ${Break}
      again:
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
