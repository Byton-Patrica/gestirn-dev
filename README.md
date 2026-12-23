# Gestirn dev

<p align="center"><img src="Assets/Branding/GestirnEra-70s-256.png" width="128" alt="Gestirn dev 70s icon"></p>

Gestirn dev is a modern, lightweight C/C++ IDE for Windows, built from the
Bloodshed/Orwell Dev-C++ source line. It keeps what made Dev-C++ easy (one
window, the bundled MinGW compiler, F9/F11, `.dev` projects and templates) and
adds the editing and debugging comfort of a current tool. It runs on its own: the
download includes the MinGW64 compiler, gdb debugger and AStyle formatter, so
Dev-C++ does not need to be installed.

## Download

**[Gestirn dev 0.7 for Windows (64-bit, includes compiler)](https://github.com/Byton-Patrica/gestirn-dev/releases/download/v0.7/Gestirn-dev-0.7-win64.zip)**
— unzip anywhere and run `Gestirn-dev.exe`. Nothing else to install.
Windows 10 or newer (64-bit); about 170 MB to download.

- [Lite package without the compiler](https://github.com/Byton-Patrica/gestirn-dev/releases/download/v0.7/Gestirn-dev-0.7-lite.zip)
  (uses g++ from `PATH`, MSYS2 or an existing Dev-C++).
- [All releases](https://github.com/Byton-Patrica/gestirn-dev/releases)

The green "Code → Download ZIP" button on GitHub only gives the source code.

## 0.7

- **New compiler: GCC 16.2 with gdb 17** (was GCC 4.9.2 from 2014). C++17 is the default, C++20 and
  C++23 can be chosen in Settings > Compiler. Programs are linked statically, so the `.exe` runs on
  its own. The debugger now shows the contents of `vector`, `string`, `map` and other containers.
  Some very old code may need small changes. The new compiler needs Windows 10 or newer, and the
  download grows to about 170 MB. It is the [mingw-builds](https://github.com/niXman/mingw-builds-binaries)
  `x86_64-16.2.0-release-posix-seh-ucrt` package, without the Fortran compiler and some unused files.
  After updating from 0.62 the old compiler folder (`MinGW64`) is left in place; Settings > Compiler
  can delete it.
- **Sample testing** (Ctrl+T): paste the input and the expected output of as many cases as you like and
  run them all with one key. Each case reports passed, differs, crashed or timed out; for a difference
  you see the line number, what was expected and what your program printed, with those lines marked.
  Cases are remembered for each program.
- Error translations updated for the new compiler's messages (coverage test: every error
  from 358 programs has one).
- Fixed: projects with resource files (File Editor, MDI Editor templates) failed to build when the
  project's path contained a space; the "Input Loop" template saved C++ code as a `.c` file.

## 0.62

- **The built-in compiler checks itself.** At start Gestirn dev compares its MinGW64 folder with the
  list shipped in the package (`compiler.manifest`). If files are missing or changed it offers to put
  them back: one click downloads this version's package and restores the compiler, or you can point it at
  a package file you already have (no internet needed). Settings > Compiler shows the state and has a
  "Check & repair" button. A full install is never switched to the lite package by an update, even when its
  compiler is damaged. If the program sits in a folder whose path is too long for Windows, it says so.
- **Error dictionary, 695 entries**: 21 new rules for mistakes seen in a new batch of 137 test programs
  (container of references, missing `<fstream>` / `<sstream>`, `const` methods that change members, member
  `operator` parameter counts, abstract classes, `final`, `0 < a < 5`, `a[1, 2]`, `i = i++ + ++i`, ...).
  The coverage test now compiles 358 programs and still translates 100% of their errors.

## 0.61

- **Trial run** (the second half of the Run button, Shift+F11): compiles and runs the code exactly
  as it is in the editor, saved or not, and never writes your file. Errors point at the real file and
  line, the temporary exe is cleaned up when the program ends, and `#include "x.h"` still finds the
  headers next to your file. If Auto save is on, a notice recommends turning it off first (with a
  "don't show again" switch). Runs one file at a time; for multi-file projects use Run.
- **Error dictionary, 674 entries** (355 hand-written rules with a plain explanation and a fix tip,
  plus 319 phrases): covers syntax, names and scope, types and conversions, function calls, classes,
  templates and the standard library, the preprocessor, C, the linker and the compiler warnings.
  Every rule carries a sample message and a self-test proves that the rule catches it, so a rule can't
  be shadowed by an earlier one. A message that no rule knows is still read to you literally, in Chinese,
  with a category in front; nothing is shown without a translation any more.
- **All errors are listed**: linker errors (`undefined reference`, `cannot find -l...`) used to be
  missing from the Problems list; they are shown now. The three errors one Chinese character causes are
  folded into one, and errors that are only knock-on effects are marked.
- **Smarter with the code in view**: it names the exact full-width symbol on the line ("`；` should be
  `;`") and quotes the previous line when a semicolon is missing.
- **Error translation**: Settings > Easy help has three modes: detailed (what is wrong + how to fix it),
  simple (one plain sentence) and off (the compiler's own text).
- **Fix: strange errors after many compiles.** The editor shifted the line numbers of the underlined
  errors by modifying the same objects the Problems panel and the translations use, and a format or
  reload piled them all onto line 0. The editor now keeps its own copies and drops the underlines when
  the whole text is replaced. A pending auto save no longer fires after Auto save was turned off.
- `tools/errcov` measures the dictionary against about 220 typical beginner mistakes compiled with
  your own g++ and fails when fewer than 95% of the errors have a hand-written reading.

## 0.6

- **A new look, the 70s theme**: warm cream paper, dark brown ink, the red-orange
  of the new icon and its six-colour rainbow stripe (on the top bar, status bar
  progress, welcome page and splash). Cards look printed, with hard offset
  shadows, and titles are set in a bold serif. The original ink-black and orange
  look is still there as the **dark theme** (Settings > Appearance, or Ctrl+Alt+T).
- **New icon** (GestirnEra 70s) for the program, shortcuts and splash.
- **More room for code**: the Compile and Run buttons are smaller.
- **Better error translation**: about 100 rules now cover the errors beginners
  meet most (missing semicolons and braces, undeclared names with the right
  `#include`, linker errors, type mismatches, printf formats, const, old
  headers, C++ standard problems and more). Messages are forced to English
  before matching, so it also works with localised compilers.
- **Simple error translation** switch: shows each error in plain words first,
  then how to fix it. The original compiler text stays one hover away.
- **Reward mode** switch: an English cheer in the status bar and Output panel on
  every run (ten lines in rotation), and a much more excited one (five in
  rotation) when the code finally compiles after it failed.
- **AI fix** (experimental): configure any OpenAI-compatible address, API key and
  model, and an "AI fix" button appears in the status bar when there are
  errors. It explains the problem and proposes corrected code, with the changed
  lines highlighted; apply it with one click (Ctrl+Z undoes it). The key is
  stored encrypted for your Windows account.
- **Settings reorganised** into eight categories: Editor, Files, Compiler,
  Learning aids, AI fix, Appearance, Terminal, Updates and about.

## 0.52

- **Performance analysis** (Build → Profile, Ctrl+F11): builds with `-pg`,
  runs the program, and when it exits shows gprof's results in a Profile
  panel. Functions are ranked by time spent, with call counts (recursive calls
  included) and bars that grow in. Double-click a row to jump to the function.
  Like Dev-C++'s profiler, but with no extra windows.
- **Update notifications**: when online, Gestirn dev checks this repository's
  latest GitHub release a few seconds after start. If a newer version exists,
  a card offers to download it, install it in place and restart, open the
  release page, or skip that version; if you are up to date, nothing is shown.
  Settings → Updates & about has the project address, a "Check now" button
  and a switch for the automatic check (also Help → Check for Updates).
- **More animation**: a start-up splash where the logo assembles from flying
  pixels, a drifting starfield and breathing halo on the welcome page, a
  breathing outline and light sweep on busy buttons, a light that runs along
  the status bar after builds, rail icons that pop when clicked, and a glowing,
  breathing line where the debugger is paused. All of it turns off with Rich
  animations in Settings.

## 0.51

- **Standalone**: the MinGW64 toolchain (g++/gcc 4.9.2, gdb, mingw32-make,
  windres) ships inside the package and is preferred automatically; Dev-C++ can
  be uninstalled.
- **Real terminal for AI agents**: a ConPTY terminal with full colour, cursor
  control and raw key input, so Claude Code, Codex CLI, Gemini CLI and other
  agents, REPLs and TUI programs work as in Windows Terminal. Several sessions
  as tabs; PowerShell, Command Prompt and Git Bash; detected AI agents start
  from the ▾ launcher; the bundled g++ is on the terminal `PATH`. Open it in the
  bottom panel or move it to the sidebar (button on the terminal, Terminal menu,
  or Settings). Ctrl+C/Ctrl+V copy and paste with a selection, right-click
  copies or pastes, Shift+PgUp/PgDn scrolls history.
- **Light and dark themes** (or follow Windows), switched live with Ctrl+Alt+T.
- **More animation**: click ripples, a gliding caret, pixel bursts after a
  successful build, a shake on errors, cards that rise in one by one and views
  that slide in. Turn rich animations off in Settings for a calmer, lighter UI.
- **More of Dev-C++**: Project menu and Project Options (type, compiler and
  linker flags, include/library folders, output folders, custom Makefile),
  Insert menu (date, file header, include guard, main, class), syntax check
  (Ctrl+F9), program arguments, bookmarks (Ctrl+Shift+1…9 / Ctrl+1…9, F2 next),
  go to definition (Ctrl+Click, Ctrl+Shift+G), print, export to HTML, and files
  kept in their original GBK encoding (click the encoding in the status bar to
  switch).

## 0.5

### Editor
- A purpose-built code editor: smooth scrolling, syntax colouring, line
  numbers, indent guides, current-line and bracket-match highlights, Chinese
  input (IME) and correct alignment of Chinese characters.
- Suggestions while you type: keywords, standard-library names, snippets
  (`main`, `for`, `cout`, `if`…), headers after `#include <`, and words from
  every open file. Enter or Tab accepts; nothing steals focus.
- Auto-closing brackets and quotes, smart Enter between braces, `}` outdents,
  `Ctrl+/` comment, `Ctrl+D` duplicate, `Alt+↑/↓` move lines, `Ctrl+Shift+K`
  delete line, word-wise undo/redo, find/replace bar with live match count.
- Errors and warnings are underlined in place; hover for the message plus a
  plain-language hint (for example a missing semicolon, or a Chinese `；` typed
  by accident).

### Build, run and debug (Dev-C++ keys)
| Key | Action |
| --- | --- |
| F9 | Compile |
| F10 | Run |
| F11 | Compile & run |
| F12 | Rebuild all |
| F5 | Debug / continue |
| F7 / F8 / Shift+F8 | Step over / into / out |
| F6 | Stop |
| Ctrl+T | Sample testing |
| Ctrl+F5 | Toggle breakpoint (or click left of a line number) |

- The bundled compiler is used by default; Dev-C++'s MinGW64 is found too, as are g++ on
  `PATH` and MSYS2. The C++ standard defaults to C++17 (C++14 with old compilers).
- Programs run in their own console through `GestirnRun.exe`, which shows the
  return value and running time and waits for a key, like Dev-C++'s pauser.
  Common crash codes (access violation, stack overflow, divide by zero) are
  explained.
- On Chinese Windows, Chinese text in UTF-8 sources prints correctly in the
  console (`-fexec-charset=GBK` is added when needed).
- Debugging uses gdb: breakpoints, the current line in the editor, local
  variables, watch expressions and the call stack.
- Dev-C++ `.dev` projects open, build (in parallel, only what changed) and save
  back in a format Dev-C++ still reads. New projects come from the Dev-C++
  templates. Single files build without a project, as before.
- `Ctrl+Shift+A` formats code with AStyle.

### Seamless by default
- Auto save after you pause typing and when the window loses focus.
- Open files, cursor positions, breakpoints and unsaved untitled buffers come
  back on the next start; a crash backs up your work first.
- Untitled code compiles straight away (it is saved to
  `Documents\Gestirn dev\scratch`); files changed by other programs reload.

### Workspace
- Explorer with a live file tree (new, rename, delete to Recycle Bin, add to
  project), find in files, an outline of functions and classes, and a
  persistent terminal.
- `Ctrl+P` quick open, `Ctrl+Shift+P` command palette (English names also work
  in the Chinese UI), `Ctrl+G` go to line, `Ctrl+Shift+O` go to symbol.
- Chinese and English interface (follows Windows; switch in Settings).
- Sharp at any display scaling, dark theme in the colours of the logo, rounded
  cards and pixel icons, with small animations: gliding tab and rail
  indicators, sliding toasts and panels, a pixel progress strip while building.

### Settings and portability
Settings live in `%APPDATA%\Gestirn dev`. Create a `data` folder next to
`Gestirn-dev.exe` to keep everything beside the program instead (portable
mode), or set `GESTIRN_HOME`.

## Building from source

Run `build.cmd` (or `build.ps1`). It uses the Roslyn C# compiler from Visual
Studio Build Tools and writes a ready-to-run folder to `dist\Gestirn-dev`
containing `Gestirn-dev.exe`, `GestirnRun.exe`, AStyle, the templates and a
MinGW-w64 toolchain copied from `-CompilerSource` (default: `..\toolchain-gcc16\MinGW16`, an
unpacked mingw-builds GCC package).
`build.ps1 -Package` also writes the release zips.
`GestirnDev/GestirnDev.csproj` builds the same sources with the .NET SDK.

Source layout:

| Folder | Contents |
| --- | --- |
| `GestirnDev/Ui` | Theme, DPI scaling, animation engine, pixel icons, controls |
| `GestirnDev/Editor` | Code editor control, C/C++ tokenizer, completion |
| `GestirnDev/Core` | Settings, toolchain and builds, `.dev` projects, gdb debugger |
| `GestirnDev/Shell` | Main window, panels, palette, dialogs |
| `GestirnDev/Terminal` | ConPTY pseudo console and VT/xterm terminal emulator |
| `GestirnRun` | Console runner |
| `tools/errcov` | Measures the error dictionary against typical beginner mistakes |
| `Source` | Original Delphi Dev-C++ IDE (needs Delphi 6/7) |

## Earlier versions

- **0.6** — the 70s theme and icon, smarter errors, reward mode, AI fix.
- **0.52** — performance analysis, update notifications, more animation.
- **0.51** — standalone with bundled MinGW, ConPTY terminal for AI agents, light/dark themes.
- **0.5** — new editor, debugger, projects, autosave and sessions.
- **0.12** — compile and run from the editor, error navigation, tabs.
- **0.11** — code completion with Ctrl+Space and an embedded terminal.

## Branding

The Gestirn dev 70s icon is used for the
application, its shortcuts and this README. The assets are in
`Assets/Branding/`.

## Source and license

Gestirn dev preserves the upstream GPL licensing and attribution of
Bloodshed/Orwell Dev-C++. AStyle and GDB keep their own licenses.
