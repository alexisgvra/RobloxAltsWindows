# RobloxAltsWindows

A small Windows app for your own Roblox accounts, with saved sign-ins, multiple game windows, per-account autoclickers, tiling, and relaunch after a game process exits.

The interface uses a black and violet twilight theme and can shrink to 640 × 480. Launch controls and clicker setup have separate pages. The selected account's saved/running status stays above them. `VERIFICATION.md` records the local review and checks completed so far, including their limits.

## Develop in VS Code

Open this folder in VS Code. The source is `RobloxAltsWindows.cs`.

- **Ctrl+Shift+B** builds the app using the Windows .NET Framework compiler.
- Use **Terminal > Run Task > Run RobloxAltsWindows** to build and open it.
- Use **Terminal > Run Task > Test RobloxAltsWindows** for the included local checks.

No .NET SDK is needed for these tasks. On a fresh checkout, the build script restores Microsoft WebView2 from NuGet, verifies the pinned package checksum, and copies the required DLLs into the app folder. A Windows PowerShell policy that restricts local scripts may prevent running the task; review the script and use an execution method allowed by your own PC policy. Do not change machine-wide security policy for this project.

An SDK-style `RobloxAltsWindows.csproj` is included for C# tooling or developers with a suitable .NET SDK and .NET Framework 4.8 targeting pack. That alternate build path has not been verified here; the supplied PowerShell build is the tested path.

## GitHub

This folder is a local Git repository. Account data, browser profiles, generated executables, dependency DLLs, test previews, and local performance measurements are ignored. Review the staged files before publishing. Source files include the app, build script, VS Code tasks, project file, documentation, and license notices. Account data normally lives outside this repository, under your Windows local application data folder.

The existing GitHub repository is configured as `origin`. Local commits are not published until you explicitly push them. Review the tracked files and history before pushing; the GitHub repository is public.

## Open the app

The left sidebar has **Reset Roblox session**. It stops clicks and pending launch requests, closes game-selection browsers/panels, clears runtime window links and counters, exits verified idle tray helpers, and reserves a fresh launch lock. Saved accounts, cookies, checkboxes, game choices, and clicker settings stay. If verified game windows are open, Reset asks first and explains that those games will be closed and unresponsive clients may be ended. Declining keeps the games open. If a different launcher still owns the lock, Reset reports that rather than forcibly taking its handle.

**Launch all**, **Launch checked**, and **Launch selected** now use one serialized queue. Running accounts are skipped, each new client is checked for an actual window, and the final status reports started/already-running/failed counts. Each account row also shows queued, starting, failed, cancelled, or memory-paused state. A failed account does not silently prevent the following accounts from being tried. Stop relaunching cancels pending network requests and the remaining queue. A low-memory check can pause remaining accounts; free memory and retry them instead of expecting all accounts to fit.

Double-click **RobloxAltsWindows.exe**. Keep the three supplied DLL files beside it. No installer or administrator access is needed. If using the ZIP, extract the entire ZIP first. Requires 64-bit Windows, .NET Framework 4.8, Microsoft Edge WebView2 Runtime, and an ordinary Roblox Player installation. This personal build has no publisher certificate and may display an unknown-publisher warning. Do not disable antivirus or add exclusions.

1. Open the app and select the accounts you need. Launch preparation checks the actual named lock rather than blocking on the presence of any Roblox process. Verified idle tray helpers can be closed automatically; visible games are preserved during normal launch preparation. Use Reset Roblox session when you deliberately want to end the current Roblox session and start fresh. Existing games can also be viewed and linked as described below.
2. Choose **Add account**, complete Roblox sign-in in the sign-in window, then choose **Save signed-in account**. Repeat for each account you own. It saves the authenticated session; it does not need you to copy cookies or enter passwords into the launcher's own controls.
3. Select an account and enter a place ID or full `https://www.roblox.com/games/...` link under **Launch**. Choose **Launch selected**, **Launch checked**, or **Launch all**. Checkboxes on the left determine the accounts included by checked-only actions. Launching does not guarantee the same server. Private server and share links are not supported in this version.
4. For each account, set **Relaunch this account if its Roblox process exits** if wanted. Keep the app open. Relaunch is disabled until you launch that account yourself in the current app session. **Stop relaunching** disables it for all accounts without closing games.
5. Each linked/running game gets an attached autoclicker panel over the top-right of its client area while that game is active. Click **Settings** to expand it. Configure the interval, mouse button, click type, repeat count, and client-relative position. A repeat count of 0 runs until stopped; a double click counts as one sequence. The minimum interval is 100 ms. **Pick position in 3 seconds** temporarily hides the panel so you can point at the target. Editing settings pauses that account's clicks.
6. Click **Start clicks** in the attached panel. **F8** stops every account's clicker. The app warns if another program prevents registering F8. Clicking starts only when requested and is off after restarting the app. The main **Clicker** button opens a running account's attached settings; before a game is linked it shows the account's setup page.

## Account selection, existing windows, and the overview

- Click an account's checkbox, or press Space while it is selected, to include/exclude it from checked-only actions. Clicking the name of a linked/running account brings that game's window forward.
- **Show checked** arranges the real, interactive game windows for checked linked accounts. **Show all** arranges all visible Roblox Player windows in the current Windows session, including unlinked windows. No full-screen black viewer is placed over them. All clickers are paused before arranging windows so you can control them directly.
- A small floating **Game layout** toolbar stays available. **Restore & close**, its title-bar X, or Esc while the toolbar is focused restores the original window sizes and positions. **Keep layout** closes the toolbar and leaves the arrangement in place. **Open launcher** returns to the manager. Windows added or removed update the arrangement; manually moving a window is otherwise respected. Window placement requests are asynchronous so a slow game does not block the manager's UI. Closing the toolbar does not close games.

The layout keeps each game's prior size or shrinks it to fit its cell; it does not automatically enlarge the game and increase its render area. You can resize the actual windows yourself afterward.
- **Preview only** under Launch opens the optional DWM viewer in a normal resizable window with a standard close button. Its tiles are read-only previews: click a tile to switch to the real game. A minimized game can have a stale or black preview. Use Show all for direct play. Unlinked windows are labeled as unlinked; the app does not guess account identity.
- To associate an existing game with a saved account, select that account, choose **Link open window**, and put the cursor over the correct Roblox game within 3 seconds. The app verifies that the selected process is a signed Roblox executable. You must confirm that the in-game account is the saved account you selected; the association is manual. Linking never signs the game into a different account, closes a game, or starts clicks automatically.
- Links created by launch or explicit linking are saved as a process ID and exact process start time. On app restart they are restored only if the same process remains alive, belongs to the same Windows session, and still passes Roblox signature verification. Relaunching and clicking remain off after restart.
- The attached clicker panel uses a separate normal Windows tool window positioned over the Roblox client. It does not inject code or modify Roblox's memory/files. It hides when another app is active or the game is minimized, and collapses if the game window is too small. Closing its panel disables that account's panel; the main **Clicker** button or **Show this account's clicker panel** setting can enable it again. Other games keep their independent settings.

## Choose games manually for checked accounts

**Low-memory mode** is enabled when the launcher starts. **Open checked accounts** opens one checked account's signed-in Roblox game browser at a time, using an isolated temporary WebView2 profile. Close that browser or launch its game to continue to the next checked account. Already-running accounts are skipped. Turning off low-memory mode lets multiple checked account browsers remain open together, which uses more memory. Changing modes closes existing account browsers and cancels their queue; choose Open checked accounts again to start in the new mode. This option resets to on when you restart the launcher.

**Close account browsers** closes only these game-selection browsers, cancels the remaining browser queue and any unfinished browser launch request, and releases their WebView2 resources. Saved accounts and existing Roblox games stay intact. Temporary profile cleanup waits briefly for that browser's runtime to exit and retries deletion; a crash or locked file can still leave a profile behind. Direct launch batches also close unnecessary selection browsers in low-memory mode. No game process has its memory trimmed or settings changed by this option.

Browse to a game's details page, then choose **Play this game as this account**, or use the site's Play action when its launch link can be recognized. Before launching, the app checks that the browser session still belongs to the expected saved account and that there is memory headroom for another game. This is a game-selection browser, not a claim that Roblox's native home supports separate simultaneous instances for every account. The actual game is launched as a Roblox Player window with the same verified launcher path used elsewhere.

Once the game's window is detected, its selection browser closes to release WebView2 resources. If a window does not become ready within the brief startup wait, the browser stays open with a status message instead of claiming success.

Inactive/minimized selection browsers receive WebView2's best-effort lower-memory target; activating one restores the normal target. This is a runtime hint, not a fixed memory limit ([Microsoft documentation](https://learn.microsoft.com/en-us/dotnet/api/microsoft.web.webview2.core.corewebview2.memoryusagetargetlevel)). Idle automation polls once per second, increasing to 50 ms while any autoclicker is enabled. Overlay tracking polls every 250 ms while a panel is visible and once per second otherwise. F8 stops clicks immediately and returns automation to its idle interval. These changes reduce browser concurrency and idle work; they do not guarantee lower Roblox game memory use or better game frame rates.

## Click modes

The game browser now handles recognized website Play-button clicks in the launcher, validating that the requested place matches the Roblox game page. This passes only a game ID through its browser-message channel. Use the purple native Play button if the site's markup changes. Status and errors appear above the page, and the last game choice is remembered even if launching is blocked.

If Roblox shows **Thanks for downloading Roblox** despite being installed, dismiss that page popup and use the purple native Play button. If launch preparation cannot reserve the lock, use Reset Roblox session and retry. A reset asks before ending visible games; normal launches only clean up verified idle tray helpers. The app does not take over another process's singleton handles. This blocker does not require reinstalling Roblox.

The default sends ordinary Windows mouse messages to the selected account's window. It leaves the physical pointer alone. Roblox or individual games may ignore those messages. A sent-click count measures messages sent, not actions accepted by the game. Minimized windows are skipped. Foreground clicks also check which top-level window is under the target point and skip a click if another window covers it.

**Active game only** uses ordinary system mouse events and moves the mouse within the game you already have focused. It never switches focus to an inactive game. It can interfere with manual mouse use in that active game: stop it with F8 before playing manually. This mode cannot deliver simultaneous foreground input to different windows. Start with a long interval and verify the position before leaving it running.

**Use current cursor position** only clicks when the pointer is inside that account's game window; fixed coordinates are usually more useful with multiple accounts. Retake fixed positions after resizing, tiling, or changing game menus. Keep the desktop unlocked and game windows restored. There is no separate anti-idle bypass, recording/playback, or guarantee that a game will treat clicks as activity. Game rules may prohibit automation.

## Relaunch limits

This version watches the process launched or explicitly linked for each account. It does **not** detect a disconnect or AFK screen while the process remains open. Close a disconnected game window yourself to allow an enabled relaunch to run. A manually linked window does not enable automatic relaunch by itself. Launch requests are not proof that Roblox successfully joined the game. Repeated early exits or failed launches stop automatic retries after five failures. Ticket/network failures use increasing retry delays. Roblox verification challenges need you to sign in again; the app does not solve or bypass them.

There is no fixed account limit. Available memory, CPU, graphics, and the particular game determine usable capacity. Multiple-client behavior is unofficial and can break after Roblox updates. Keep this app open while using it; closing it releases its multi-window lock and stops all automation.

## Saved sessions and privacy

Accounts and settings are stored at `%LOCALAPPDATA%\RobloxAltsWindows\accounts.dat`, protected with Windows DPAPI for your Windows user. Software running as your Windows user may still decrypt this file. DPAPI is not a separate master-password vault. Never share this file or login-profile folders.

The app has no analytics, remote-control server, ads, cookie export, or automatic updater. Its own account requests go only to fixed HTTPS Roblox endpoints, without following redirects. Its embedded browser loads Roblox and resources used by Roblox, with Google/Apple top-level sign-in allowed. The app verifies the installed Roblox executable's Windows signature and publisher before starting it. Launch tickets appear temporarily in Roblox's process command line as part of its launch protocol; the app does not write them to a log.

Temporary `login-*` and `browser-*` profiles are cleaned up when the corresponding sign-in or game-selection window closes, with brief retries if WebView2 still has files open. A crash or forcibly closed app can leave them behind. After closing the app you can delete those temporary folders. Removing an account closes its game-selection browser and panel and deletes its local saved entry; it does not close its actual game or revoke the sign-in on Roblox. Use Roblox Settings > Security > Where you're logged in to revoke sessions.

If saved data cannot be read, the app preserves it and stops. Close the app, move `accounts.dat` somewhere private, and reopen the app to start empty. Previously saved sessions will need to be added again. Do not send the saved data to someone for troubleshooting.

## Verification and build

`RobloxAltsWindows.cs` is the complete application source. Run `build.ps1` from PowerShell to compile it with the Windows .NET Framework compiler. The script restores WebView2 if required DLLs are missing; builds using existing DLLs do not download anything. The WebView2 package version used is **1.0.4443.33**, obtained from Microsoft's NuGet package.

Run `RobloxAltsWindows.exe --self-test` to check input validation, navigation restrictions, DPAPI round-trip/corrupt-data rejection, atomic saves, automation reset, click targeting on two local test windows, pending-launch cancellation, the retry limit after an initial launch failure, the F8 message handler, installed Roblox signature, and form creation. Results are written to `self-test-results.txt`; `preview.png` is a rendered UI preview. The whole suite uses a separate temporary account-data folder and does not load real saved accounts. Self-tests do not sign into Roblox or launch game accounts. The rendering check briefly creates an off-screen form.

Run `RobloxAltsWindows.exe --browser-test` to initialize WebView2 with a temporary profile and load Roblox's HTTPS sign-in page without credentials. It writes `browser-test-results.txt`. This proves browser startup and navigation only, not successful authentication or what happens after signing in. Sign-in browser settings disable password autosave, downloads, popups, external protocol launches, and site permission requests. Browser profiles are cleaned up on a best-effort basis after the window closes.

Run `RobloxAltsWindows.exe --memory-browser-test` to check the actual account-browser lifecycle with synthetic content and a separate temporary data directory. It checks low/normal memory targets, WebView2 disposal, profile cleanup, and closing during initialization, without saved accounts or game launches. Its `memory-browser-test-results.txt` report is ignored by Git. The self-test suite additionally checks sequential/parallel browser queues, the Close account browsers button, cancellation and mode changes, preservation of stored synthetic accounts and existing process handles, and idle/active polling.

The expanded self-test suite also checks grid layouts for 0–12 windows, real DWM thumbnail registration and dynamic source counts using two local test windows, overview closure leaving those windows open, independent clicker-panel settings, and both pages fitting at 640 × 480. Its previews use synthetic test account names, not saved accounts.

Optional diagnostics explicitly access saved accounts: `--account-test` verifies stored session identity with Roblox; `--ticket-test` also requests and discards a launch ticket without launching a game; `--account-browser-test` opens the first saved account in a temporary off-screen browser, checks navigation to Roblox home, and verifies the resulting cookie's account identity. Their local result files contain counts/outcomes, not usernames or credentials, and are ignored by Git.

This is an experimental personal app. A saved session was accepted by Roblox, its launch-ticket request succeeded, and its authenticated Roblox home page loaded in a separate WebView2 profile. Multiple live game launches, game-specific AFK/input behavior, and a long session have not been tested end to end. Building it here does not certify it as malware-free or guarantee Roblox will permit its use. No full independent security audit was performed.

## Browser Play-button diagnostic

Session inspection uses Windows WMI only to check Roblox process owner, session, image path, and startup flags. Command lines are not stored or written to the diagnostic reports. Idle cleanup requires a signed Roblox Player owned by the current Windows user, in the same Windows session, with the explicit tray flag, no play launch data, no visible window, sufficient age, and a small working set. Process ID/start time and visibility are checked again before ending a candidate. These checks are intended to protect running games; they are not an independent audit of Roblox's process behavior.

The optional `--play-button-test` diagnostic uses synthetic local HTML, no account credentials, and browser-generated trusted input to check that a Play click reaches the matching host place and the page's fallback handler stays untouched. It writes a local ignored report. It does not test every future version of Roblox's live website markup.

## Credits

RobloxAltsWindows is an independent app, not affiliated with Roblox or RoALT. Roblox launch URI structure and the named multi-instance mutex approach were adapted from **RoALT by inspectsoftware**, https://github.com/inspectsoftware/RoALT. RoALT attribution and the MIT license are included in `RoALT-LICENSE.txt`. This app uses its own name and interface. Microsoft WebView2 components are distributed under the included `WebView2-LICENSE.txt` and `WebView2-NOTICE.txt`.
