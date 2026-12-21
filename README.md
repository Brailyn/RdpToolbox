# RDP Toolbox

A small Windows utility for launching multi-monitor RDP sessions without manually
clicking through the RDP connection prompt every time.

![RDP Toolbox](screenshot.png)

## Features

- Detects connected monitors and lets you pick which ones the remote session should
  span - click a monitor in the preview to add or remove it from the selection. Only
  monitors that are physically side-by-side (adjacent) can be selected together,
  matching what RDP multi-monitor spanning actually supports.
- When exactly one monitor is selected, choose a specific resolution (from a list of
  typical resolutions up to that monitor's native size) instead of spanning the full
  screen - handy for remote clients that can't scroll easily.
- **Mixed display scaling support**: `mstsc.exe` has a known issue placing spanned
  multi-monitor sessions when monitors run at different scale percentages (for
  example a 4K panel at 200% next to 1080p panels at 100%) - the session opens
  correctly sized but on the wrong monitor. RDP Toolbox detects this combination and
  automatically launches through the per-monitor-DPI-aware Remote Desktop client
  (`msrdc.exe`) if it is present on the machine, otherwise it warns before launching
  so you can work around it (see below).

  Note that `msrdc.exe` [reached end of support on 27 March 2026](https://learn.microsoft.com/en-us/previous-versions/remote-desktop-client/)
  and is no longer distributed by Microsoft, so this path only helps on machines
  that still have it installed. Its replacement, the
  [Windows App](https://windows.cloud.microsoft/), is not a usable substitute here:
  it registers no `.rdp` file association or command line, and although its package
  does contain a copy of `msrdc.exe`, binaries under `C:\Program Files\WindowsApps`
  cannot be started by path (Windows denies both `ShellExecute` and `CreateProcess`,
  permitting only package activation).

  **If you don't have `msrdc.exe`, set the affected monitors to the same scale
  percentage** in **Settings > System > Display > Scale** for the duration of the
  session. That is the reliable workaround, and the app will warn you before
  launching so you can do it.

  For portable deployments, RDP Toolbox also looks for `msrdc.exe` next to its own
  executable (either alongside it or in an `msrdc\` subfolder) before checking the
  installed locations, so a copy can travel with the tool. No Microsoft binaries are
  redistributed with RDP Toolbox - supplying that copy, and complying with its
  licence terms, is up to whoever deploys it.
- **Client selection**: choose Automatic, the built-in `mstsc`, Microsoft's
  `msrdc`, or [FreeRDP](https://ci.freerdp.com/job/freerdp-nightly-windows/).
  Automatic prefers `msrdc` for spanned sessions across monitors of differing
  scale, and `mstsc` for connections through a local tunnel, where `msrdc`
  collapses to legacy encoding. Pinning a client overrides that.

  FreeRDP is useful where both Microsoft clients fall short: it speaks plain TCP
  with no cloud transport stack, addresses monitors directly, and offers dynamic
  scaling. Download `sdl-freerdp.exe` from the
  [nightly Windows builds](https://ci.freerdp.com/job/freerdp-nightly-windows/)
  (FreeRDP 3 replaced the older `wfreerdp.exe`, which is also still accepted) and
  place it in a `freerdp` folder next to `RdpToolbox.exe`, or install it so it is
  on `PATH`. Note that FreeRDP receives the password as a command-line argument,
  which is briefly visible to other processes on the machine.

- Optional password field: stages the credential in Windows Credential Manager for
  the target server before launching the client, then removes it again once the
  session closes, so the client can sign in without prompting for a password.
- Remembers previously used server addresses with a history picker that lets you
  reuse or delete individual entries. Local tunnel addresses (`127.0.0.1`,
  `localhost`, any port) are left out, since they change every session.
- Remembers your monitor selection and auto-click options between runs
  (`settings.ini`).
- Writes a standard `.rdp` file and launches it via `mstsc.exe` (or `msrdc.exe`, see
  above).
- **Auto-click the connection prompt**: optionally drives the `mstsc` connection
  prompt with UI Automation so you don't have to click through it manually. Choose
  **All** to accept every checkbox on the prompt, or pick individual resources
  (**WebAuthn**, **Drives**, **Clipboard**, **Printers**) to both enable that
  resource for the session and pre-accept it on the prompt.
- **.rdp file handler**: **Set as .rdp Handler** registers RDP Toolbox for `.rdp`
  files (per user, no admin rights needed). Opening a `.rdp` file then opens RDP
  Toolbox with the server and username filled in, so you can pick monitors before
  launching. See [Opening .rdp files](#opening-rdp-files).
- **Light and dark themes**: follows the Windows app theme by default, or pick
  **Light** or **Dark** from the **Theme** selector.
- A single **Open Data Folder** button opens the folder holding the settings, server
  history, and generated `.rdp` file, instead of listing each file path.

## Usage

1. Run `RdpToolbox.exe`
2. Enter the server address (or pick one from **Manage History**), username, and
   optionally a password
3. Click monitors in the preview to add or remove them from the selection, or use
   **Select All** / **Clear All**
4. If a single monitor is selected, optionally pick a specific resolution instead of
   full screen
5. Toggle **Auto Connect** and the auto-click resource options as needed
6. **Launch RDP**

Settings, server history, and the generated `.rdp` file are stored under
`%APPDATA%\RdpToolbox\`.

## Opening .rdp files

Tools that launch a session by opening a `.rdp` file - for example one pointing at
a local tunnel whose port changes every time - can hand it to RDP Toolbox instead,
which saves copying the address and username in by hand.

1. In RDP Toolbox, click **Set as .rdp Handler...**. Windows does not let programs
   make themselves the default, so Default apps opens next: set `.rdp` to
   **RDP Toolbox** there (or right-click any `.rdp` file > **Open with** >
   **Choose another app** > **RDP Toolbox** > **Always**).
2. Open a `.rdp` file. RDP Toolbox opens with the address and username filled in.
   Choose the monitors and **Launch RDP**.

The session uses your monitor, resolution, redirection and client choices; any
other settings in the opened file (authentication, gateway and so on) are kept.
RemoteApp files are passed straight to `mstsc` unchanged. Once RDP Toolbox is the
default, the button changes to **Remove .rdp Handler**.

## Building from source

The project targets .NET Framework 4.8 and builds with the MSBuild that ships
with Windows - no Visual Studio required (the .NET Framework 4.8 Developer Pack
is needed for the reference assemblies if you don't already have it):

```
& "C:\WINDOWS\Microsoft.NET\Framework64\v4.0.30319\MSBuild.exe" "src\RdpToolbox.csproj" /p:Configuration=Release
```

The built exe is written to `src\bin\Release\RdpToolbox.exe`.

## Credits

The connection-prompt auto-click approach is adapted from
[dbak91/RdpOneClick](https://github.com/dbak91/RdpOneClick), which uses the same
UI Automation technique to drive the `mstsc.exe` connection dialog.
