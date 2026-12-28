# Architecture

PET Simulator interprets Commodore BASIC 2.0 directly. There is no 6502 and no ROM. The simulated machine (`PetSimulator/Core`) knows nothing about the window; the two meet in screen memory and the key queue.

## Threads

- **BASIC thread**: `BasicMachine.Run`. Reads lines from the screen editor, stores or executes them, and writes to screen memory.
- **Window thread**: Avalonia. `ScreenView` compares screen memory with what it last drew, 60 times a second, and redraws if it changed.

The window sends keys, STOP and reset through `Keyboard`. Anything that changes the program, such as opening a file, is sent as a request (`Keyboard.Request`), which the BASIC thread runs when it is at the READY prompt. The program is an array that is replaced as a whole, so the window can save it at any time.

## Core

| Class | What it does |
|---|---|
| `BasicMachine` | READY prompt, program storage, main loop, clock, speed, `PEEK` and `POKE` |
| `BasicMachine.Expressions` | Numbers, operators, functions, variables and arrays |
| `BasicMachine.Statements` | All statements except the file ones |
| `BasicMachine.Files` | `LOAD`, `SAVE`, `VERIFY`, and data files |
| `Tok` | Keywords to tokens and back. Token values are those of the PET |
| `Petscii` | PETSCII, screen codes and readable Unicode text, with names such as `{CLR}` |
| `ProgramText` | The text file format |
| `TapeFolder` | File names in the folder that replaces the tape. A name can't point outside it |
| `Screen` | 40 x 25 characters at 32768, linked lines, quote mode and insert mode |
| `Keyboard` | Key queue, STOP, reset and requests |
| `PetFont` | The character shapes |

Strings hold PETSCII: one `char` from 1 to 255 for each character. Conversion to Unicode happens only at files, the clipboard and typed keys.

Numbers are `double`, rounded after each operation to the PET's 32 bit mantissa and range, so results print like on the PET.

At PET speed each operation is charged about the time it took at 1 MHz (`Tick`), and the thread sleeps when it is ahead.

## Window

| Class | What it does |
|---|---|
| `MainWindow` | Menus, shortcuts, file dialogs, settings |
| `ScreenView` | Draws the screen in whole pixels and turns key presses into PETSCII |
| `GraphicsPad` | The clickable graphics keys |
| `HelpWindow` | Shows `HOWTO.md` with a small Markdown reader |
| `AboutWindow`, `BuildInfo`, `Updater` | Version, links and updates with Velopack |
| `Settings` | What is remembered between runs |

## Tests

`BasicTests` runs programs and reads the screen. `WindowTests` drives the real window without a display, and runs every example in the guide. Set `PET_SHOTS` to a folder to get pictures of the window. `test.sh` runs the slow and quick tests side by side.
