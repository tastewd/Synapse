Unicode true
Name "Synapse"
Icon "src\Synapse.ico"
OutFile "Synapse-Setup.exe"
InstallDir "$LOCALAPPDATA\Programs\Synapse"
RequestExecutionLevel user
SetCompressor zlib
Page instfiles
UninstPage uninstConfirm
UninstPage instfiles
Section
  SetOutPath "$INSTDIR"
  File /r "publish\*"
  WriteUninstaller "$INSTDIR\Uninstall.exe"
  CreateShortcut "$SMPROGRAMS\Synapse.lnk" "$INSTDIR\Synapse.exe"
  WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\SynapseStudy" "DisplayName" "Synapse"
  WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\SynapseStudy" "UninstallString" '"$INSTDIR\Uninstall.exe"'
SectionEnd
Section "Uninstall"
  Delete "$SMPROGRAMS\Synapse.lnk"
  DeleteRegKey HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\SynapseStudy"
  !include "uninstall-files.nsh"
  Delete "$INSTDIR\Uninstall.exe"
  RMDir "$INSTDIR"
SectionEnd
