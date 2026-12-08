Unicode true
!include "MUI2.nsh"
Name "Arc Raiders DB"
OutFile "ArcRaidersDB-Setup.exe"
InstallDir "$LOCALAPPDATA\Programs\Arc Raiders DB"
RequestExecutionLevel user
SetCompressor /SOLID lzma
VIProductVersion "1.3.0.0"
VIAddVersionKey "ProductName" "Arc Raiders DB"
VIAddVersionKey "FileDescription" "Installazione Arc Raiders DB"
VIAddVersionKey "FileVersion" "1.3.0"
VIAddVersionKey "CompanyName" "Gaurav"
VIAddVersionKey "LegalCopyright" "Gaurav"
!define MUI_ICON "icon.ico"
!define MUI_UNICON "icon.ico"
!define MUI_FINISHPAGE_RUN "$INSTDIR\ArcRaidersDB.exe"
!define MUI_FINISHPAGE_RUN_TEXT "Apri Arc Raiders DB"
!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "Italian"
Section "Install"
  nsExec::Exec 'taskkill /IM "ArcRaidersDB.exe" /F'
  RMDir /r "$INSTDIR\www"
  SetOutPath "$INSTDIR"
  File /r "out\*.*"
  WriteUninstaller "$INSTDIR\Disinstalla.exe"
  CreateShortcut "$DESKTOP\Arc Raiders DB.lnk" "$INSTDIR\ArcRaidersDB.exe"
  CreateShortcut "$SMPROGRAMS\Arc Raiders DB.lnk" "$INSTDIR\ArcRaidersDB.exe"
  WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\ArcRaidersDB" "DisplayName" "Arc Raiders DB"
  WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\ArcRaidersDB" "UninstallString" '"$INSTDIR\Disinstalla.exe"'
  WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\ArcRaidersDB" "DisplayIcon" "$INSTDIR\ArcRaidersDB.exe"
  WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\ArcRaidersDB" "DisplayVersion" "1.3.0"
  WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\ArcRaidersDB" "Publisher" "Gaurav"
  WriteRegDWORD HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\ArcRaidersDB" "NoModify" 1
  WriteRegDWORD HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\ArcRaidersDB" "NoRepair" 1
SectionEnd
Var i
Section "Uninstall"
  StrCpy $i 1
  loop_del:
    nsExec::Exec 'schtasks /Delete /TN "ArcRaidersDB\Avviso-$i" /F'
    IntOp $i $i + 1
    IntCmp $i 41 0 loop_del 0
  nsExec::Exec 'taskkill /IM "ArcRaidersDB.exe" /F'
  Delete "$DESKTOP\Arc Raiders DB.lnk"
  Delete "$SMPROGRAMS\Arc Raiders DB.lnk"
  RMDir /r "$INSTDIR"
  DeleteRegKey HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\ArcRaidersDB"
SectionEnd
