# Windows PC VR release checklist

Use the [Windows build and packaging instructions](../README.md#build-from-source) with the PC port on `main`. Keep the filename `LEGO-Racers-VR-Windows-x64.zip` stable for the README download link.

1. Extract the ZIP to an empty folder. Check for `RacersVR.exe`, `PLAY.txt`, `bin` and `licenses`. Never include a retail installation, a profile, an ISO or an APK.
2. Start the launcher without a saved path. Browse should have keyboard focus when no installation is detected. Cancel the picker to leave the current path alone. An empty folder or invalid game archive must keep both launch actions disabled and explain what is missing.
3. Select a complete installation. Check both buttons. An invalid world scale or seat height disables VR only. **Reset VR settings** returns to 10 and 0. Close and reopen to check the saved path and settings. Temporarily rename the test copy's `bin` folder and confirm the launcher reports the missing file.
4. Back up `%APPDATA%\isledecomp\racers` before testing, or use a separate Windows test account. The game can auto-save input settings. Start **Play on Desktop**, then exit the game. Check both buttons become available again.
5. With an active OpenXR headset, start **Launch in VR** and enter **Single Race** on the desktop. Check stereo, tracking, controls, recenter, restart and exit. The game should survive closing the launcher. Record which checks actually ran, including absent hardware.
6. Create a PC-specific tag on the tested commit. Attach the Windows ZIP to the GitHub release and include its SHA-256. Confirm that the [download link](https://github.com/RyanCraighead/lego-racers-vr/releases/latest/download/LEGO-Racers-VR-Windows-x64.zip) returns the same file before sharing it.
