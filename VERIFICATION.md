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

The authenticated sign-in workflow has not been monitored with a network capture. This review did not audit Microsoft WebView2, the Windows runtime, Roblox, every external web resource, or all dependencies. It does not establish that accounts cannot be compromised.

## Still pending

- Successful sign-in and session persistence with a real alternate account.
- Launching two live accounts into the selected game, Steal an Anime Pack (`133151378618377`).
- Checking background/foreground click acceptance and repeat timing inside that game.
- Watching resource use and stability with multiple accounts over a longer session.
- Confirming process-exit relaunch with a real Roblox client and performing a longer AFK test.
- Independent review by another developer or security reviewer.

These remaining checks need interactive access to the user's alternate accounts. Never provide passwords, authentication codes, or session cookies in chat. No guarantee is made about Roblox policy, game rules, AFK rewards, or account moderation.
