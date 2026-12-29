# Synapse for Android

**[Download Synapse-Android.apk](https://github.com/tastewd/Synapse/releases/download/v0.5.0-android/Synapse-Android.apk)** · 71.4 MB · [Release notes and SHA-256 checksum](https://github.com/tastewd/Synapse/releases/tag/v0.5.0-android)

The 0.5.0 preview targets Android 8.0 or later. One signed APK contains the ARM64, ARMv7 and x86-64 builds. It includes the runtime, study tools and both starter collections. No Windows computer, account or server is needed to study.

| First launch | Home in dark mode | Weekly progress |
| --- | --- | --- |
| ![Create a deck or choose a starter](../docs/media/android-first-run.png) | ![Math deck and daily goal](../docs/media/android-dark.png) | ![Review totals and accuracy over seven days](../docs/media/android-analytics.png) |

## Install and move a library

1. Copy **Synapse-Android.apk** to the phone and open it with the Android file manager. Review the app name and follow the Android installation prompts.
2. Open Synapse and choose **Starter decks** to try it offline. On a phone, tap the menu at the top left for the same eight sections as Windows. Larger layouts show the sidebar.
3. To transfer a library, use **Settings → Export JSON backup** on Windows. Copy that JSON file to the phone and choose **Settings → Restore backup** on Android. Confirm the number of cards before replacing the library. **Recover previous library** can undo the last restore. The same JSON format works in the other direction.

The two libraries are independent. Export before uninstalling, clearing app data or replacing a library. Backups include notes, tutor chats and exam answers in plain text. Keep them private. The phone keeps its SQLite database and recovery copy in app-private storage. Android imports backups up to 128 MiB. Document import supports TXT, MD, DOCX and text PDFs up to 25 MiB, with the same extraction limits as Windows.

## Optional AI

You can use the tutor, explanations and card generation with a compatible model server. The APK contains no API key or AI credits. Server settings and credentials never transfer in library backups. Enter the settings separately on Android. A loopback address refers to the phone itself. Remote servers require HTTPS and user confirmation. Android Keystore protects the local key used to encrypt saved credentials.

## Build and test

Use PowerShell 7 on Windows with the .NET 10 SDK, the Android workload, JDK 21, Android SDK platform 36 and Android build tools 36.0.0. Set JAVA_HOME and ANDROID_HOME for the build process. Run from the repository root.

```powershell
dotnet test tests -c Release
dotnet test android/Checks -c Release
./android/Package.ps1
```

The packaging script builds a Release APK, aligns it, signs it and verifies the signature and alignment. It writes **Synapse-Android.apk** to the repository root. The script creates the signing key on first use in `%LOCALAPPDATA%\SynapseBuild\signing`. The password file is protected for the current Windows user using DPAPI. Keep the key and access to its password private and backed up. Future updates need the same signing identity and a higher application version for distribution. The script reuses that identity on this PC.

## Implementation

- **App** hosts the bundled interface in an Android WebView with external navigation, file access and network loading disabled. Native Android code provides document selection, clipboard actions, system dialogs, Back handling and key storage.
- **Mobile** links the Windows library, grading, scheduling, starters, document parsing, chat transport and tutor context from `src`. HTML, CSS and JavaScript ship inside the assembly. The UI renders only app-defined actions and escapes user text. Network requests for optional AI go through the shared C# client.
- **Checks** runs the mobile screen actions against temporary SQLite libraries without an Android SDK. For a device check, install the root APK, study a starter deck, restart during an exam, restore the draft and check the analytics. Verify backup export and restore on a test library.
