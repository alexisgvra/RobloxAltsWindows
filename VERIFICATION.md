# Local verification record

The app's creating agent reviewed and tested this version locally on 27 December 2026. This is a first-party review, not an independent security audit or a guarantee that the app is free of defects.

## Completed checks

- The app compiles with the supplied PowerShell build script and Windows .NET Framework compiler.
- The original clean-checkout test restored the pinned Microsoft WebView2 package, compiled, and passed. The build now also verifies the individual bundled DLL hashes. A separate altered-DLL test confirmed that the build rejects a modified library before compilation.
- Local tests pass for input/link validation, sign-in navigation restrictions, Windows DPAPI storage round-trip and corrupt-data rejection, atomic saves, and automation remaining off after loading saved data. These verify use of an established Windows API, not the security of cryptographic primitives themselves.
- Two local test windows confirmed that left/right double-click messages go to the intended target window and leave the other test window untouched. Invalid positions and missing targets are rejected. This is not evidence that Roblox accepts background input.
- Regression tests confirm that Stop cancels a launch awaiting a ticket, the F8 message handler stops both accounts' clickers, and failures of the first launch are retried only up to the five-failure limit. No live Roblox accounts are used by these tests.
- The full self-test suite uses a temporary data directory, so it does not load real saved accounts into its UI preview.
- The installed Roblox executable passed Windows signature/publisher validation.
- The actual Microsoft WebView2 runtime initialized and completed HTTPS navigation to Roblox's sign-in page using a fresh temporary profile, without account credentials.
- The black and violet twilight interface rendered successfully and was visually inspected. Its checks and buttons remain available in the scrollable settings area.
- Microsoft Defender real-time protection was enabled. A custom scan of the rebuilt app folder completed, with no malware detection events recorded during that scan. A clean antivirus result does not prove that software is harmless.

## Issues corrected during this review

- Stop and app closure now invalidate pending launch requests before they can start Roblox.
- The retry loop now handles failure of the very first launch and preserves its retry count.
- Foreground clicks check that the intended window is under the target position and remains in the foreground. Another window covering that point causes the click to be skipped. Windows input and desktop state can still change between checks.
- Unexpected automation errors stop clickers and relaunching.
- Sign-in navigation rejects URL user information and nondefault ports. The browser blocks downloads, popups, external URI-scheme launches, site permission requests, and password autosave.
- Browser cleanup is attempted even if deleting cookies raises an exception.
- Self-tests no longer load the real account store for their UI rendering check.

## Privacy assessment and limits

The authored launcher API code sends saved sessions to fixed HTTPS Roblox endpoints, without following redirects. It has no intentional password collection, remote cookie upload, analytics, remote-control server, or automatic updater. Password entry occurs in Roblox's web page inside WebView2; the launcher saves the authenticated session cookie rather than a password. Embedded Roblox pages and optional Google/Apple sign-in can load their own network resources, as documented in the README.

Saved sessions are encrypted for the current Windows user using DPAPI. Other software running as that Windows user can potentially decrypt them. This is not a master-password vault, and malware already running on the PC remains a risk. Temporary browser profiles may remain after a crash or failed cleanup. A Roblox username is public; session cookies and saved account files must be treated as private.

## Later interaction and account checks

- One saved account session was read locally and accepted by Roblox's authenticated-user API with the expected account ID. The diagnostic report records only counts and outcomes.
- Roblox issued a launch ticket for that saved account. The ticket was discarded in memory and not written to a report, command line, or game process. This verifies launch authorization, not a successful game join.
- A separate temporary WebView2 profile loaded Roblox home using that saved account. The profile's resulting cookie was checked against the authenticated-user API and its account ID matched. No username or credential was written to the report. No game was launched.
- Tests use two local test windows to verify actual DWM thumbnail registration, changes from two sources to one, and that closing the overview leaves the source windows open. Grid rectangles for 0, 1, 2, 3, 6, and 12 sources fit without overlaps.
- Editing one test window's clicker-panel settings updates only that account and pauses its clicking; another account remains unchanged. The expanded panel rendered successfully using synthetic test data.
- Both manager pages fit a 640 × 480 window in the local layout test. The selected account remains visible in a separate status header. Old saved account records default to included in checkbox-based selection.

The new overview is visual only; its Start/Stop/Edit controls are separate controls belonging to this app. Attached clicker panels also use normal Windows tool windows over a game rather than injected code. They hide when another app is active. Manual linking verifies the Roblox process image and lets the user choose the association; it does not authenticate the already-open client's account or switch that client's account. Reopening a previously linked process requires matching its exact process start time, PID, session, and Roblox signature.

The authenticated sign-in workflow has not been monitored with a network capture. This review did not audit Microsoft WebView2, the Windows runtime, Roblox, every external web resource, or all dependencies. It does not establish that accounts cannot be compromised.

The later `--play-button-test` integration check passed with synthetic local HTML, no account credentials, and trusted browser-generated input: the requested game reached the host and the page's fallback handler did not run. Host tests reject non-Roblox page sources and mismatched game IDs. This verifies representative Play-button markup, not all future live-site versions.

## Still pending

A live no-game reset smoke check also passed against the actual local environment. It exercised the Reset-session method, reserved the real launch lock, and compared saved identities, cookies, game choices, checkbox states, and clicker options before/after. All compared fields were unchanged. No game window was open or closed by the smoke check. Reports contain only counts/booleans and status text, not credentials.

The launch/reset revision passed tests using real uniquely named local Windows synchronization objects: an occupied event/foreign mutex is not taken over, and release permits a fresh reservation. Eligibility tests exclude visible, unverified, different-session, play-mode, young, heavy, and non-tray processes from idle cleanup. Reset's model test retained credentials/preferences while clearing runtime flags/links. Mocked sequential batches continued past an account failure, rejected overlap, cancelled remaining work, and explicitly paused under a low-memory reading. These mocks do not prove successful live game joins.

Later stability tests passed for restoring a window's normal position/size and refusing to focus an inactive target during automatic clicks. A separate UI thread was deliberately blocked in a test window's handler; the manager's asynchronous positioning request returned in under the 500 ms test bound. Real Roblox clients were not blocked or resized by this regression test. Hidden diagnostic forms now request non-activating display. These tests validate UI responsiveness and layout behavior, not the game's frame rate or long-session performance.

- Launching two live accounts into the selected game, Steal an Anime Pack (`133151378618377`).
- Manual linking and the attached panel's placement on a live Roblox game window.
- Checking background/foreground click acceptance and repeat timing inside that game.
- Watching resource use and stability with multiple accounts over a longer session.
- Confirming process-exit relaunch with a real Roblox client and performing a longer AFK test.
- Independent review by another developer or security reviewer.

These remaining checks need interactive access to the user's alternate accounts. Never provide passwords, authentication codes, or session cookies in chat. No guarantee is made about Roblox policy, game rules, AFK rewards, or account moderation.

## Responsive UI revision

The header, rounded cards, and buttons now redraw fully on resize. The sidebar uses explicit rows and columns so Add/Remove and the privacy note do not overlap. Launch actions and window tools occupy separate wrapping rows; duplicate layout buttons were removed, and tabs wrap in narrow windows. A wide-window resize sequence and 640 x 480 screenshots were inspected using synthetic account data. The isolated regression suite passed. This revision does not validate live game performance.

## Memory-mode completion

On 27 December 2026, a separate build passed the full `--self-test` suite, `--memory-browser-test`, and `--play-button-test`. The tests used isolated temporary storage and synthetic account/browser content. No saved-account diagnostic was run and no real game was launched, closed, reset, or resized by these checks.

- Queue tests verify that low-memory mode defaults on, opens one checked idle account at a time, advances only after browser disposal, skips unchecked/running accounts, and rejects duplicate requests. Parallel mode opens multiple browsers; changing mode closes those browsers and cancels the prior queue.
- The actual Close account browsers button was exercised. It cancelled the remaining browser queue and disposed its windows. The synthetic stored-account file remained byte-for-byte unchanged, and an existing process handle stayed alive. Disposing the manager also cancelled its browser queue without ending that process.
- A pending browser launch was cancelled before its ticket completed. No process was started and relaunch retries stayed off. Production browser launches link browser-lifetime cancellation to the launch HTTP request.
- Actual WebView2 initialized with synthetic content and no saved session. Low and normal memory target settings were read back successfully. Closing the browser disposed WebView2 and removed its temporary profile. A second browser closed during initialization completed safely without configuring/navigating a late browser and cleaned up its profile.
- Cleanup waits briefly for WebView2's BrowserProcessExited event before removing that browser's generated profile, then retries deletion. This corrected a profile-release race found during the new diagnostic. Cleanup remains best effort if the launcher crashes or files stay locked.
- Automation timer checks confirm 1000 ms idle polling, 50 ms with a clicker enabled, and immediate return to idle polling through the F8 handler. The overlay timer starts at 1000 ms and uses 250 ms only while a panel is visible.
- The wide UI and 640 x 480 launch-page previews were visually inspected. Controls wrap and the settings remain scrollable. Existing window-layout, overlay, storage, cancellation, and Play-button regressions also passed.

These checks establish browser lifecycle and polling behavior, not a measured reduction in Roblox game memory or game-specific performance. No live multi-account game or long-session performance test was performed for this revision.

After the launcher was closed, the executable beside the source was rebuilt with `build.ps1`. All three diagnostics passed again against that final build. The real saved-account file's existence and SHA-256 hash were unchanged across rebuilding and testing. No Roblox game process was running when this final verification started, and no game was launched or closed by the checks. Generated executables and diagnostic outputs remain ignored by Git.

## Light native clients and focus controls

A separate test build passed the full self-test suite, memory-browser lifecycle diagnostic, and synthetic Play-button diagnostic with the new game-performance source file included. The self-test suite now also checks:

- A scoped light preset writes the three intended low-graphics/10-FPS target values, preserves unrelated preferences, and restores the previous values. Normal-quality leases do not apply a light preset. Missing properties, UTF-16 XML, differing manual edits, late client writes, durable recovery, serialized leases and cancellation are covered. DTDs and duplicate properties are rejected without overwriting the input. All preference fixtures live under the suite's temporary directory.
- Two transparent synthetic native windows enter the compact layout, receive directly targeted input, and retain independent handles. Focus enlarges only the selected window; Back restores its exact compact bounds. Removing a focused source and closing the toolbar restore original window placement without closing either source. Focus/Back pause clickers. The toolbar is a small tool window rather than a full-screen covering surface. Existing blocked-thread/asynchronous-positioning regression checks still pass.
- Memory admission refuses launches without the physical-RAM reserve or commit headroom, and uses private allocation rather than a trimmed working set. Unknown memory availability fails closed. These are deterministic policy checks, not a demonstrated live multi-client capacity increase.

The real account-store and Roblox-settings file hashes were unchanged during the first isolated run. Read-only process samples showed the launcher near 70 MB working set and two game clients around 1.8 GB each at that instant; they were responding then. This does not reproduce the reported third-client hang or diagnose its cause. No saved-account/game launch was used to measure the light preset's actual FPS, RAM, GPU use, or long-run stability. No specific MB target or account count is established by these checks.

## Per-account click delivery follow-up

Regression tests configure two accounts with different positions, intervals, buttons, click types and repeat counts. Both continue beyond the first sequence; reaching one account's repeat limit leaves the other account running. Start checked clickers and selection without stopping peers are covered. Native background messages reach two actual local test windows with the expected left/right down/up events. Physical mouse input uses test adapters: tests verify focus/settle before input, real press duration requests, double-click sequencing, active-only skipping, focus refusal, F8 cancellation/release, and rejecting stale completions after restart. The Windows x64 SendInput structure size is checked. No physical mouse input is sent to Roblox by these tests.

New accounts default to Double. A synthetic encrypted legacy record verifies one-time conversion to Double while identity/session and other click options stay unchanged; an explicit later Single choice survives saving and reloading. Runtime counters and active flags reset on loading. No real saved-account file is opened by these migration tests.

These checks do not establish that Roblox accepts background messages, that a specific game receives synthetic input, or that clicks prevent its AFK timeout. Explicit Take turns uses the shared system mouse and cannot provide simultaneous foreground input to different windows or coexist transparently with manual play. Focus/Back stops automation before manual interaction. The user's TikTok screenshots do not provide an end-to-end benchmark for this build.

After the user closed the launcher, the app-folder executable was rebuilt with all three source files. The final build passed `--self-test`, `--memory-browser-test`, and `--play-button-test`. Across that final verification, the real saved-account and shared Roblox-preferences hashes were unchanged, and all three pre-existing Roblox process IDs/start times remained alive. The generated EXE, dependency DLLs, previews and result files are excluded from Git.

The lightest preset checks cover existing and new account defaults, saved opt-outs, older 15 FPS recovery data, tiny window sizing, and exclusions for manual trimming. No live Roblox process was trimmed or restarted. Actual FPS, RAM savings and click acceptance remain unmeasured.

Tiny grid regression checks use three local windows with an 816 x 638 minimum. All three fit without overlap, including after a simulated size reset. A separate manual check briefly resized one running Roblox window to 400 x 260 and restored its exact original bounds. It remained responsive. No game input was sent. Three live clients together were not tested.

Play small tests exercise the toolbar with a focus adapter, verify no synthetic activation click, confirm grid bounds and restoration from Focus, and deliver a targeted mouse message near a local test window?s bottom-right corner. This does not establish live Roblox input acceptance.
