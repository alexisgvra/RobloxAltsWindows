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
5. Select an account and open **Clicker** to configure its own interval, mouse button, click type, repeat count, client-relative position and delivery mode. Each account has separate settings. **Double** is the default; older accounts adopt it once, and a later explicit Single selection is retained. A repeat count of **0** keeps clicking until stopped; a double-click counts as one sequence. The minimum configured interval is 100 ms. Use **Pick in 3 seconds** over the selected game's target. Editing pauses only that account.
6. Use **Start clicking** for the selected account, or configure several checked accounts and use **Start checked clickers**. Each game's attached panel also has **Start clicks** and **Settings**; expanded settings can extend beyond a small game window while staying on the monitor. Panels hide during clicking to avoid covering targets. **F8** or **STOP ALL** stops every account, including a pending held press. Clicking is off after restarting the app. Focus/Back deliberately pauses all clicks for manual play; merely selecting another account for editing does not.

## Running more accounts

1. Check the accounts you want and choose **Light mode for checked** on the Launch page. This saves the light preset for their next launch. Existing games keep their settings.
2. Read **Available** on the Launch page. RAM measures physical memory available now. Commit shows how much more memory Windows can promise at its current limit. The second line reports the estimated shortfall for another game. Close unused apps and wait for the five-second refresh before retrying. Passing the check cannot guarantee performance.
3. Leave **Low-memory mode** enabled and use **Launch checked**. The queue gives closing account browsers up to three extra seconds to release resources. If you keep a browser open, minimizing it requests WebView2 suspension until you restore it. The runtime can decline.
4. For manual play, open **Small windows**, choose **Focus** and leave **Minimize others on Focus** enabled. This can reduce background rendering depending on the game. **Back to small** brings the other games back. Clickers skip minimized targets.

**Trim idle RAM** asks Windows once to release resident pages from minimized, signed Roblox clients in the focused layout. It requires confirmation. Games can reload those pages and stutter. This does not reduce committed memory or override launch checks.

## Small windows, focus, and existing games

For direct control in the grid, select a game in the toolbar and press **Play small**. This stops all clickers, exits enlarged Focus if needed, and asks Windows to activate the selected game without clicking inside it. The other windows remain available. If Windows declines, click the game?s title bar once. Use **Focus** only when you want a larger view.

The floating clicker panel stays hidden for games in the layout and for standalone clients smaller than 420 wide or 260 high. Use **Open launcher** and the **Clicker** page for settings. If a game has trouble with short presses at the 10 FPS target, try disabling the light preset for that account on its next launch.

- Click an account's checkbox, or press Space while it is selected, to include/exclude it from checked-only actions. A single name click selects that account for editing without stealing focus or stopping other clickers. Double-click a running account, or use **Focus**, for manual play.
- **Small windows** arranges all visible Roblox Player windows in the current Windows session, including unlinked windows. **Show checked** limits the layout to checked linked accounts. These are the real native game windows: keyboard, mouse, and the game's own controls work directly. The normal interface does not open a preview viewer or opaque full-screen background. **Tiny grid** defaults to 400 x 260 outer pixels. Uncheck it for 680 x 420. The toolbar checks the resulting window sizes twice and retries once if a game expands beyond its slot. If a game still refuses the size, use **Back to small** to retry or **Show checked** for fewer windows.
- Select an account and click **Focus** to enlarge that game's actual window while the others minimize by default. Uncheck **Minimize others on Focus** to keep the other games visible. The floating **Game layout** toolbar also has an account/window picker and **Focus**. **Back to small** restores the compact arrangement. Both actions stop clickers before resizing; pick new click positions before restarting automation.
- **Restore & close**, the toolbar's title-bar X, or Esc while the toolbar is focused in compact mode restores the original sizes and positions. Esc while the toolbar is focused in Focus mode first returns to small windows. **Keep layout** closes only the toolbar and retains the current arrangement. **Open launcher** returns to the manager. Game windows added or removed update the arrangement; removed windows have their original placement restored. All placement requests are asynchronous. Closing the toolbar never closes games.
- Focus changes window size and brings forward the selected game. It does not change a running client's graphics/FPS settings. For a smoother main account, turn off that account's Light game preset before launching it. A light client's 10 FPS target remains in effect when focused unless you change its in-game settings. You can play directly in either small or focused windows.
- To associate an existing game with a saved account, select that account, choose **Link open window**, and put the cursor over the correct Roblox game within 3 seconds. The app verifies that the selected process is a signed Roblox executable. You must confirm that the in-game account is the saved account you selected; the association is manual. Linking never signs the game into a different account, closes a game, or starts clicks automatically.
- Links created by launch or explicit linking are saved as a process ID and exact process start time. On app restart they are restored only if the same process remains alive, belongs to the same Windows session, and still passes Roblox signature verification. Relaunching and clicking remain off after restart.
- The attached clicker panel uses a separate normal Windows tool window positioned over the Roblox client. It does not inject code or modify Roblox's memory. It hides while clicking, when another app is active, or when the game is minimized. Expanded settings stay on the monitor even when larger than the small game window. Closing its panel disables that account's panel; **Show this account's clicker panel** can enable it again. The **Clicker** tab always provides the selected account's full settings. Other games keep their independent settings.

## Light game preset

Select an account under Launch and leave **Light game preset** checked for background alts. The first load after this update enables it for all existing accounts, including previous opt-outs. Later explicit opt-outs are saved. Each new light launch requests low graphics, a 10 FPS target, and a 400 x 260 native window. Turn it off for your main account to use your normal Roblox preferences. Changing this checkbox affects the next launch, not an already-running game. Relaunch existing games one at a time yourself if you want them to use the new preset; the launcher does not restart them for you.

The preset briefly changes only `FramerateCap`, `GraphicsQualityLevel`, and `SavedQualityLevel` in Roblox's own `GlobalBasicSettings_13.xml` during serialized startup. It restores owned values after startup or cancellation while retaining unrelated preferences and different edits made by the user. A small local recovery record at `%LOCALAPPDATA%\RobloxAltsWindows\light-game-settings.json` contains previous numeric graphics preferences and the requested frame cap. It is ignored by Git. It allows the next startup/launch to recover after a crash or after a client writes the temporary values back when exiting. Do not delete recovery data while light clients are running. There is no client injection, binary patch, forced working-set trim, or promise that every Roblox version will honor the requested cap.

Before another game starts, the launcher checks available physical RAM and commit headroom against the largest existing client's private allocation, including unlinked clients, and reserves 2 GiB of RAM for Windows and interaction. It also pauses if a linked game is unresponsive and gives each sequential launch more settling time. A low resident-RAM figure after paging does not bypass this check. A paused queue leaves existing games open. These guards cannot guarantee that a third or later game will fit or prevent GPU/driver faults; actual limits depend on the game, CPU, RAM, and graphics hardware.

## Choose games manually for checked accounts

**Low-memory mode** is enabled when the launcher starts. **Open checked accounts** opens one checked account's signed-in Roblox game browser at a time, using an isolated temporary WebView2 profile. Close that browser or launch its game to continue to the next checked account. Already-running accounts are skipped. Turning off low-memory mode lets multiple checked account browsers remain open together, which uses more memory. Changing modes closes existing account browsers and cancels their queue; choose Open checked accounts again to start in the new mode. This option resets to on when you restart the launcher.

**Close account browsers** closes only these game-selection browsers, cancels the remaining browser queue and any unfinished browser launch request, and releases their WebView2 resources. Saved accounts and existing Roblox games stay intact. Temporary profile cleanup waits briefly for that browser's runtime to exit and retries deletion; a crash or locked file can still leave a profile behind. Direct launch batches also close unnecessary selection browsers in low-memory mode. No game process has its memory trimmed or settings changed by this option.

Browse to a game's details page, then choose **Play this game as this account**, or use the site's Play action when its launch link can be recognized. Before launching, the app checks that the browser session still belongs to the expected saved account and that there is memory headroom for another game. This is a game-selection browser, not a claim that Roblox's native home supports separate simultaneous instances for every account. The actual game is launched as a Roblox Player window with the same verified launcher path used elsewhere.

Once the game's window is detected, its selection browser closes to release WebView2 resources. If a window does not become ready within the brief startup wait, the browser stays open with a status message instead of claiming success.

Inactive/minimized selection browsers receive WebView2's best-effort lower-memory target; activating one restores the normal target. This is a runtime hint, not a fixed memory limit ([Microsoft documentation](https://learn.microsoft.com/en-us/dotnet/api/microsoft.web.webview2.core.corewebview2.memoryusagetargetlevel)). Idle automation polls once per second, increasing to 50 ms while any autoclicker is enabled. Overlay tracking polls every 250 ms while a panel is visible and once per second otherwise. F8 stops clicks immediately and returns automation to its idle interval. These changes reduce browser concurrency and idle work; they do not guarantee lower Roblox game memory use or better game frame rates.

## Click modes

The game browser now handles recognized website Play-button clicks in the launcher, validating that the requested place matches the Roblox game page. This passes only a game ID through its browser-message channel. Use the purple native Play button if the site's markup changes. Status and errors appear above the page, and the last game choice is remembered even if launching is blocked.

If Roblox shows **Thanks for downloading Roblox** despite being installed, dismiss that page popup and use the purple native Play button. If launch preparation cannot reserve the lock, use Reset Roblox session and retry. A reset asks before ending visible games; normal launches only clean up verified idle tray helpers. The app does not take over another process's singleton handles. This blocker does not require reinstalling Roblox.

Each account chooses one delivery mode. **Background messages** sends ordinary targeted window messages without moving the physical mouse; Roblox may ignore them. **Active game only** uses Windows mouse input only while that exact game is already foreground. **Take turns** explicitly focuses each due account, waits 300 ms after a successful switch, then sends its click sequence. Focus alone never increments the sent count. Windows can deny focus, and a denied/covered/minimized/missing target is skipped with a reason instead of counting a click.

Physical presses are held for 130 ms, with a 120 ms gap between the two clicks of a double-click, rather than pressing and releasing in the same instant. Each account keeps its own next-due time, repeat count, position and button. A completed sequence is followed by that account's configured interval. Focus changes and other due accounts can make actual intervals longer; physical input uses one shared mouse and runs serially. **Take turns moves the pointer and switches focus**, so stop it with F8 before manual play. It requires successful registration of F8 before it can start. Focus/Back also stops it. Current button holds, blocked targets and changed focus/positions are checked; cancellation and manager closure release pending presses.

Use repeat **0** for continuous clicking. The status shows sequences sent, skipped attempts and the latest delivery outcome separately. Sending an input sequence does not prove a Roblox game accepted it or counted it as activity. A double-click is two actual presses after the focus step, not a guarantee that the first press will be consumed by focus. Verify a safe target in the game before leaving any automation running.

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

`RobloxAltsWindows.cs` contains the app, window controls and regression suite; `GamePerformance.cs` contains scoped game preferences and resource admission; `AccountClicker.cs` contains timed input delivery. Run `build.ps1` from PowerShell to compile these sources with the Windows .NET Framework compiler. The script restores WebView2 if required DLLs are missing; builds using existing DLLs do not download anything. The WebView2 package version used is **1.0.4443.33**, obtained from Microsoft's NuGet package.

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

RobloxAltsWindows is an independent app, not affiliated with Roblox or RoALT. Roblox launch URI structure and the named multi-instance mutex approach were adapted from **RoALT by inspectsoftware**, https://github.com/inspectsoftware/RoALT. The light preset's use of Roblox's own launch-time graphics settings was also informed by RoALT. RoALT attribution and the MIT license are included in `RoALT-LICENSE.txt`. This app uses its own name and interface. Microsoft WebView2 components are distributed under the included `WebView2-LICENSE.txt` and `WebView2-NOTICE.txt`.
