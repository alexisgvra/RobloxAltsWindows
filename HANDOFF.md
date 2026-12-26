# Handoff for VS Code Codex

The user wants to publish this existing Windows app to GitHub from VS Code. Work from this folder, which contains a local Git repository on `main`. No GitHub remote has been configured by the creating agent.

## What is here

- `RobloxAltsWindows.cs`: formatted C# source for the Windows Forms app.
- `build.ps1`: tested build path using the Windows .NET Framework compiler; restores a pinned, checksum-verified WebView2 NuGet package when libraries are missing.
- `.vscode/tasks.json`: build, run, and self-test tasks.
- `RobloxAltsWindows.csproj`: optional SDK-style net48 project; this alternate build path is unverified because a .NET SDK was not installed in the development environment.
- README and third-party license notices, including attribution to RoALT by inspectsoftware for adapted launch-protocol and mutex behavior.

## Current behavior and limits

Saved sessions are protected with Windows DPAPI for the current Windows user. The app has multiple-account launching, per-account left/right single/double autoclicking, click positions and repeat counts, tiling, a global F8 stop shortcut, and relaunch after a game process exits. Background window messages may be ignored by Roblox; optional foreground clicks move the pointer and switch windows. It cannot detect a disconnect screen while the process stays open. It cannot guarantee AFK rewards or compliance with an individual game's rules.

The app must be opened before Roblox. It does not take over or terminate existing Roblox processes. It verifies the Roblox executable's Windows signature before launching. It has no telemetry or remote-control service. The developer should review and improve the code as needed; this is an experimental build, not a completed independent security audit.

## Validation already completed

A clean build containing only the source and build script restored its own WebView2 libraries successfully, compiled, and passed the self-test suite. The formatted source also rebuilt and passed. Tests cover place/link validation, sign-in navigation allowlists, DPAPI round-trip and corrupt-data rejection, atomic storage, automation reset on load, launch-URI encoding, target-window click messages, installed Roblox publisher verification, and form construction.

Additional review added cancellation of pending launches when stopped or closed, bounded retries when the first launch fails, foreground target checks against covering windows, temporary-data isolation for the full self-test suite, stricter login URL validation, sign-in permission/protocol restrictions, and dependency DLL hash verification before building. The UI now uses a black and violet twilight theme. `--browser-test` successfully initialized the real WebView2 runtime and completed HTTPS navigation to Roblox's login page without account credentials. See `VERIFICATION.md` for current evidence.

Authenticated sign-in, launching multiple live Roblox accounts, acceptance of input by a Roblox game, and long-running AFK/rejoin behavior have not been verified end to end. The user chose Steal an Anime Pack, place ID `133151378618377`, for live tests. These need interactive testing with the user's accounts. Do not describe the app as fully verified or guaranteed safe.

## GitHub preparation

`.gitignore` excludes account data, temporary browser profiles, binaries, downloaded dependencies, test screenshots/results, and local PC measurements. Review the tracked files before publishing and preserve license notices. The source repository intentionally does not include the generated app EXE or WebView2 DLLs; release packages may include them with the Microsoft notices. The user will give publication instructions to the VS Code Codex session.
