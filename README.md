# RobloxAltsWindows

A small Windows app for your own Roblox accounts, with saved sign-ins, multiple game windows, per-account autoclickers, tiling, and relaunch after a game process exits.

The interface uses a black and violet twilight theme. `VERIFICATION.md` records the local review and checks completed so far, including their limits.

## Develop in VS Code

Open this folder in VS Code. The source is `RobloxAltsWindows.cs`.

- **Ctrl+Shift+B** builds the app using the Windows .NET Framework compiler.
- Use **Terminal > Run Task > Run RobloxAltsWindows** to build and open it.
- Use **Terminal > Run Task > Test RobloxAltsWindows** for the included local checks.

No .NET SDK is needed for these tasks. On a fresh checkout, the build script restores Microsoft WebView2 from NuGet, verifies the pinned package checksum, and copies the required DLLs into the app folder. A Windows PowerShell policy that restricts local scripts may prevent running the task; review the script and use an execution method allowed by your own PC policy. Do not change machine-wide security policy for this project.

An SDK-style `RobloxAltsWindows.csproj` is included for C# tooling or developers with a suitable .NET SDK and .NET Framework 4.8 targeting pack. That alternate build path has not been verified here; the supplied PowerShell build is the tested path.

## GitHub

This folder is a local Git repository. Account data, browser profiles, generated executables, dependency DLLs, test previews, and local performance measurements are ignored. Review the staged files before publishing. Source files include the app, build script, VS Code tasks, project file, documentation, and license notices. Account data normally lives outside this repository, under your Windows local application data folder.

To publish, open VS Code's Source Control view and choose **Publish Branch**, sign into GitHub if prompted, and choose the repository name and visibility. Alternatively, add your own GitHub repository as `origin` and push `main`. No remote repository is created by the local setup.

## Open the app

Double-click **RobloxAltsWindows.exe**. Keep the three supplied DLL files beside it. No installer or administrator access is needed. If using the ZIP, extract the entire ZIP first. Requires 64-bit Windows, .NET Framework 4.8, Microsoft Edge WebView2 Runtime, and an ordinary Roblox Player installation. This personal build has no publisher certificate and may display an unknown-publisher warning. Do not disable antivirus or add exclusions.

1. Close Roblox normally, including its tray app. Open this app before opening any Roblox game windows. The app leaves existing Roblox processes alone and asks you to close them yourself.
2. Choose **Add account**, complete Roblox sign-in in the sign-in window, then choose **Save signed-in account**. Repeat for each account you own. It saves the authenticated session; it does not need you to copy cookies or enter passwords into the launcher's own controls.
3. Select an account and enter a place ID or full `https://www.roblox.com/games/...` link. Choose **Launch selected**, or **Launch all** to send every saved account to that game. This does not guarantee the same server. Private server and share links are not supported in this version.
4. For each account, set **Relaunch this account if its Roblox process exits** if wanted. Keep the app open. Relaunch is disabled until you launch that account yourself in the current app session. **Stop relaunching** disables it for all accounts without closing games.
5. Configure the selected account's click interval, mouse button, click type, and repeat count. A count of 0 repeats until stopped. A double click counts as one sequence. The minimum interval is 100 ms. Choose **Pick in 3 seconds** and put your pointer over the target in that account's Roblox window. Coordinates are relative to the game window's content, not the desktop.
6. Choose **Start clicking** for each account you want clicking. **F8** stops every autoclicker. The app warns if another program prevents registering F8; the **STOP ALL** button always remains available. Clicking starts only when requested and is off after restarting the app.

## Click modes

The default sends ordinary Windows mouse messages to the selected account's window. It leaves the physical pointer alone. Roblox or individual games may ignore those messages. A sent-click count measures messages sent, not actions accepted by the game. Minimized windows are skipped. Foreground clicks also check which top-level window is under the target point and skip a click if another window covers it.

**Foreground clicks** uses ordinary system mouse events. It switches focus to the corresponding game window and moves the mouse. It can interfere with your own mouse use: stop it with F8 before doing other work. A click is sent only if that exact game window is in the foreground. This mode cannot deliver truly simultaneous foreground input to different windows. Windows can refuse focus changes, in which case the click is skipped. Start with a long interval and verify the position before leaving it running.

**Use current cursor position** only clicks when the pointer is inside that account's game window; fixed coordinates are usually more useful with multiple accounts. Retake fixed positions after resizing, tiling, or changing game menus. Keep the desktop unlocked and game windows restored. There is no separate anti-idle bypass, recording/playback, or guarantee that a game will treat clicks as activity. Game rules may prohibit automation.

## Relaunch limits

This version watches the process started for each account. It does **not** detect a disconnect or AFK screen while the process remains open, and it does not attach to existing game windows. Close a disconnected game window yourself to allow the enabled relaunch to run. Launch requests are not proof that Roblox successfully joined the game. Repeated early exits or failed launches stop automatic retries after five failures. Ticket/network failures use increasing retry delays. Roblox verification challenges need you to sign in again; the app does not solve or bypass them.

There is no fixed account limit. Available memory, CPU, graphics, and the particular game determine usable capacity. Multiple-client behavior is unofficial and can break after Roblox updates. Keep this app open while using it; closing it releases its multi-window lock and stops all automation.

## Saved sessions and privacy

Accounts and settings are stored at `%LOCALAPPDATA%\RobloxAltsWindows\accounts.dat`, protected with Windows DPAPI for your Windows user. Software running as your Windows user may still decrypt this file. DPAPI is not a separate master-password vault. Never share this file or login-profile folders.

The app has no analytics, remote-control server, ads, cookie export, or automatic updater. Its own account requests go only to fixed HTTPS Roblox endpoints, without following redirects. Its embedded browser loads Roblox and resources used by Roblox, with Google/Apple top-level sign-in allowed. The app verifies the installed Roblox executable's Windows signature and publisher before starting it. Launch tickets appear temporarily in Roblox's process command line as part of its launch protocol; the app does not write them to a log.

Temporary `login-*` browser profiles are cleaned up when the sign-in window closes, with brief retries if WebView2 still has files open. A crash or forcibly closed app can leave them behind. After closing the app you can delete those temporary folders. Removing an account deletes its local saved entry; it does not revoke that sign-in on Roblox. Use Roblox Settings > Security > Where you're logged in to revoke sessions.

If saved data cannot be read, the app preserves it and stops. Close the app, move `accounts.dat` somewhere private, and reopen the app to start empty. Previously saved sessions will need to be added again. Do not send the saved data to someone for troubleshooting.

## Verification and build

`RobloxAltsWindows.cs` is the complete application source. Run `build.ps1` from PowerShell to compile it with the Windows .NET Framework compiler. The script restores WebView2 if required DLLs are missing; builds using existing DLLs do not download anything. The WebView2 package version used is **1.0.4443.33**, obtained from Microsoft's NuGet package.

Run `RobloxAltsWindows.exe --self-test` to check input validation, navigation restrictions, DPAPI round-trip/corrupt-data rejection, atomic saves, automation reset, click targeting on two local test windows, pending-launch cancellation, the retry limit after an initial launch failure, the F8 message handler, installed Roblox signature, and form creation. Results are written to `self-test-results.txt`; `preview.png` is a rendered UI preview. The whole suite uses a separate temporary account-data folder and does not load real saved accounts. Self-tests do not sign into Roblox or launch game accounts. The rendering check briefly creates an off-screen form.

Run `RobloxAltsWindows.exe --browser-test` to initialize WebView2 with a temporary profile and load Roblox's HTTPS sign-in page without credentials. It writes `browser-test-results.txt`. This proves browser startup and navigation only, not successful authentication or what happens after signing in. Sign-in browser settings disable password autosave, downloads, popups, external protocol launches, and site permission requests. Browser profiles are cleaned up on a best-effort basis after the window closes.

This is an experimental personal app. The listed checks passed during development, but authenticated Roblox sign-in, multiple live launches, AFK behavior, and background input have not been tested end to end. Building it here does not certify it as malware-free or guarantee Roblox will permit its use. No full independent security audit was performed.

## Credits

RobloxAltsWindows is an independent app, not affiliated with Roblox or RoALT. Roblox launch URI structure and the named multi-instance mutex approach were adapted from **RoALT by inspectsoftware**, https://github.com/inspectsoftware/RoALT. RoALT attribution and the MIT license are included in `RoALT-LICENSE.txt`. This app uses its own name and interface. Microsoft WebView2 components are distributed under the included `WebView2-LICENSE.txt` and `WebView2-NOTICE.txt`.
