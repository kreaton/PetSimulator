# How to use PET BASIC

This simulator behaves like a 32K Commodore PET with BASIC 2.0. You type BASIC at the `READY.` prompt, and your programs are saved as ordinary text files instead of on cassette tape.

## Your first program

Click the screen and type this. Press Enter (the PET calls it RETURN) after each line.

```
10 PRINT "HELLO"
20 GOTO 10
RUN
```

The screen fills with HELLO. Press **Esc** to stop: that is the PET's STOP key. The PET answers `BREAK IN 10` or `BREAK IN 20`.

- A line that starts with a number is stored in the program. Numbers go from 0 to 63999, and the lines run in number order.
- A line without a number is done at once. Try `PRINT 2+2`.
- `LIST` shows the program, `RUN` starts it and `NEW` erases it.
- Type a line number alone to delete that line. Type a line again to replace it.
- Number your lines 10, 20, 30, so there is room to add more in between.

For more examples, choose File, Samples, and then press F5.

## Keys

| Key | What it does |
|---|---|
| Enter | RETURN: enters the line the cursor is on |
| Shift+Enter | Goes to the next line without entering this one |
| Esc | STOP: stops the program |
| Backspace | DEL: deletes the character to the left |
| Insert or Shift+Backspace | INST: makes room for a character |
| Arrow keys | Move the cursor |
| Home | Cursor to the top left |
| Shift+Home | CLR: clears the screen |
| Ctrl+R, Ctrl+Shift+R | Reversed characters on, off |
| Shift+letter | A graphics character, such as a heart for Shift+S |
| F1 | This guide |
| F2 | Shows the graphics keys, which you can click |
| F3 | Switches between capitals with graphics, and small with capital letters |
| F5 | Runs the program |
| F11 | Full screen |
| Ctrl+N, Ctrl+O, Ctrl+S | New program, open and save a text file |
| Ctrl+C, Ctrl+V | Copy the screen, paste text or a whole program |

On a Mac, use Cmd instead of Ctrl for new, open, save, copy and paste.

### Editing on the screen

The PET has a full-screen editor. To change a line, `LIST` it, move the cursor up to it with the arrow keys, type over it and press Enter. It does not matter where on the line the cursor is. A line can be up to 80 characters, which is two rows on the screen. Lines in a text file can be longer.

### Control keys inside quotes

After you type a quotation mark, the cursor keys no longer move the cursor. They become part of the text, shown as reversed characters, and work when the text is printed. This is how PET programs clear the screen and place text:

```
10 PRINT "{CLR}{DOWN}{DOWN}{RIGHT}HI"
```

On the PET, press Shift+Home where the listing says `{CLR}`, the down arrow for `{DOWN}`, and so on. The names in braces only exist in text files. To get out of quote mode, type the closing quotation mark or press Shift+Enter.

## Saving and loading text files

There is no tape recorder. Programs are plain text files that you can read, change in any text editor, print or e-mail.

### From the menu

File, Save as text (Ctrl+S) and File, Open text file (Ctrl+O) work as in any other program.

### From BASIC

| Command | What it does |
|---|---|
| `SAVE"GAME"` | Saves the program as `GAME.bas` in the tape folder |
| `LOAD"GAME"` | Loads it again |
| `LOAD"GA*"` | Loads the first program that starts with GA |
| `SAVE` or `LOAD` | Without a name: lets you choose a file |
| `VERIFY"GAME"` | Checks that the file is the same as the program in memory |
| `LOAD"$"` | Makes a list of all programs in the tape folder. Then type `LIST`, and `RUN 20` to load the one on line 20 |

- The tape folder is `PET Tapes` in your Documents folder. The File menu can show it or choose another.
- `SAVE` replaces a file with the same name without asking, but keeps the previous version as `GAME.bas.bak`.
- `LOAD` and `NEW` typed on the PET do not ask about unsaved changes, just like the real one. The commands in the File menu do ask.
- A device number, as in `LOAD"GAME",8`, is accepted and ignored.
- `LOAD` inside a program loads and starts the next program, and keeps the variables.

### What the file looks like

```
; Lines that start with ; or # are notes and are skipped
10 PRINT "{CLR}{DOWN 3}HELLO ♥"
20 FOR I=1 TO 10
30 PRINT I;
40 NEXT I
```

- Every program line starts with its number. The order does not matter, and small letters are read as capitals.
- Empty lines and note lines are allowed, but they are not kept when the program is saved again. Use `REM` for notes that should stay.
- Control keys have names: `{CLR}`, `{HOME}`, `{UP}`, `{DOWN}`, `{LEFT}`, `{RIGHT}`, `{RVS ON}`, `{RVS OFF}`, `{INST}` and `{DEL}`. A number repeats them: `{DOWN 3}`.
- Graphics characters are written as themselves when text has the same character, such as `♥ ♠ ─ │ ╲ ● π`. The rest are written as a code, such as `{$A5}`.
- `;charset=lower` on the first line means that the program uses small letters. It is added for you when you save while the PET shows small letters (F3).

## Numbers, text and variables

| Kind | Example | Holds |
|---|---|---|
| Number | `A`, `X1`, `SUM` | About nine digits, up to 1.7E+38 |
| Whole number | `A%` | -32768 to 32767 |
| Text (string) | `A$` | Up to 255 characters |

```
10 A=5: B%=7: N$="PET"
20 PRINT A*B%, N$
```

- **Only the first two characters of a name count.** `COUNT` and `COST` are the same variable, `CO`.
- A name cannot contain a BASIC word. `SCORE` fails because of the `OR` in it, and `TOTAL` because of the `TO`.
- A variable you have not used yet is 0, or empty text.
- Put several commands on one line with a colon between them.

### Three special variables

| Name | Meaning |
|---|---|
| `TI` | A clock that counts 60 times a second |
| `TI$` | The time as `HHMMSS`. Set it with `TI$="143000"` |
| `ST` | File status: 64 when the last item in a file has been read |

### Lists and tables

`DIM A(20)` makes a list with places 0 to 20. `DIM B$(7,3)` makes a table. Lists up to place 10 work without `DIM`.

```
10 DIM N$(3)
20 FOR I=1 TO 3: INPUT N$(I): NEXT
30 FOR I=3 TO 1 STEP -1: PRINT N$(I): NEXT
```

## Calculating and comparing

From first to last in a calculation:

| Operator | Meaning |
|---|---|
| `( )` | Brackets |
| `^` | Power: `2^3` is 8 |
| `-` | Minus in front of a number |
| `*` `/` | Multiply, divide |
| `+` `-` | Add, subtract. `+` also joins text |
| `=` `<>` `<` `>` `<=` `>=` | Compare. True is -1 and false is 0 |
| `NOT` | Not |
| `AND` | Both |
| `OR` | One or both |

`AND`, `OR` and `NOT` also work on the bits of whole numbers: `PRINT 5 AND 3` gives 1.

## Printing

| Example | Result |
|---|---|
| `PRINT "A";"B"` | `;` prints the next item right after |
| `PRINT "A","B"` | `,` goes to the next column of ten |
| `PRINT "A";` | `;` at the end: the next `PRINT` continues here |
| `PRINT TAB(10);"X"` | Starts at column 10 |
| `PRINT SPC(5);"X"` | Moves five places |
| `? "A"` | `?` is short for `PRINT` |

A number is printed with a space (or minus sign) before it and a space after it.

## Asking and reading

```
10 INPUT "YOUR NAME";N$
20 PRINT "HELLO ";N$
```

- `INPUT` prints a question mark and waits. Several variables are separated by commas: `INPUT A,B`.
- `?REDO FROM START` means that text was typed where a number was needed.
- Pressing Enter without typing anything **stops the program**, as on a real PET. Type `CONT` to be asked again.
- `GET K$` reads one key without waiting. The text is empty if no key was pressed, so wait like this:

```
10 PRINT "PRESS A KEY"
20 GET K$: IF K$="" THEN 20
30 PRINT "YOU PRESSED ";K$
```

`READ` takes values from `DATA` lines, and `RESTORE` starts again from the first one:

```
10 FOR I=1 TO 3: READ N$,A
20 PRINT N$;A: NEXT
30 DATA ANN,12,BOB,9,"SMITH, C",41
```

## Loops, choices and subroutines

```
10 FOR I=10 TO 0 STEP -2
20 PRINT I;
30 NEXT I
```

A `FOR` loop always runs at least once. `NEXT J,I` ends two loops.

```
10 INPUT "HOW OLD";A
20 IF A<18 THEN PRINT "YOUNG": GOTO 40
30 PRINT "GROWN UP"
40 END
```

- Everything after `THEN` on the line is skipped if the condition is false. There is no `ELSE`.
- `IF A=1 THEN 100` jumps to line 100.
- `GOSUB 500` goes to a subroutine, and `RETURN` comes back.
- `ON N GOTO 100,200,300` picks a line by number. `ON N GOSUB` works the same way.

```
10 GOSUB 100: GOSUB 100
20 END
100 PRINT "AGAIN"
110 RETURN
```

## All statements

| Statement | What it does |
|---|---|
| `CLOSE 1` | Closes file 1 |
| `CLR` | Erases all variables |
| `CMD 4` | Sends `PRINT` and `LIST` to file 4 |
| `CONT` | Continues after Esc, `STOP` or `END` |
| `DATA 1,2,X` | Values for `READ` |
| `DEF FNA(X)=X*X` | Makes your own function, used as `FNA(3)` |
| `DIM A(20)` | Makes a list or table |
| `END` | Ends the program |
| `FOR I=1 TO 9 STEP 2` | Starts a loop |
| `GET K$` | Reads one key without waiting |
| `GET#1,C$` | Reads one character from a file |
| `GOSUB 500` | Goes to a subroutine |
| `GOTO 100` | Goes to a line. `GO TO` works too |
| `IF A=1 THEN …` | Does the rest of the line only if true |
| `INPUT "TEXT";A` | Asks for a value |
| `INPUT#1,A$` | Reads a value from a file |
| `LET A=1` | Sets a variable. `LET` can be left out |
| `LIST 10-50` | Shows lines. Also `LIST`, `LIST 10`, `LIST -50`, `LIST 10-` |
| `LOAD "GAME"` | Loads a program |
| `NEW` | Erases the program |
| `NEXT I` | Ends a loop |
| `ON N GOTO 10,20` | Goes to the first, second, … line |
| `OPEN 1,1,1,"NAME"` | Opens a file, see Data files |
| `POKE 32768,1` | Puts a number in memory |
| `PRINT A` | Prints |
| `PRINT#1,A$` | Writes to a file |
| `READ A$` | Takes the next value from `DATA` |
| `REM NOTE` | A note; the rest of the line is ignored |
| `RESTORE` | Starts again with the first `DATA` |
| `RETURN` | Ends a subroutine |
| `RUN` | Starts the program. `RUN 100` starts at line 100 |
| `SAVE "GAME"` | Saves the program |
| `STOP` | Stops with `BREAK`; continue with `CONT` |
| `SYS 64790` | Restarts the PET. Other addresses are machine code and do not work |
| `VERIFY "GAME"` | Compares a saved program with the one in memory |
| `WAIT 158,255` | Waits until a memory location has one of these bits set. This one waits for a key |

Most words can be shortened: type the first letter and then the second with Shift, such as `P` Shift+`O` for `POKE`. The full word appears when you `LIST`.

## All functions

| Function | Result |
|---|---|
| `ABS(X)` | X without its sign |
| `ASC(A$)` | Character code of the first character |
| `ATN(X)` | Arctangent, in radians |
| `CHR$(65)` | The character with this code, here `A` |
| `COS(X)`, `SIN(X)`, `TAN(X)` | Cosine, sine and tangent. X is in radians |
| `EXP(X)` | e to the power X |
| `FRE(0)` | Free memory in bytes |
| `INT(X)` | Rounds down: `INT(-1.5)` is -2 |
| `LEFT$(A$,3)`, `RIGHT$(A$,3)` | The first or last three characters |
| `LEN(A$)` | Number of characters |
| `LOG(X)` | Natural logarithm |
| `MID$(A$,2,3)` | Three characters from the second one. Without the 3: all the rest |
| `PEEK(X)` | The number in memory location X |
| `POS(0)` | The cursor's column, from 0 |
| `RND(1)` | A random number from 0 up to 1 |
| `SGN(X)` | -1, 0 or 1 for negative, zero or positive |
| `SQR(X)` | Square root |
| `STR$(X)` | A number as text |
| `VAL(A$)` | Text as a number |
| `π` | 3.14159265. Click it on the graphics keys (F2) |

### Random numbers

A PET gives the same "random" numbers every time it is switched on. Start your program with `X=RND(-TI)` to get different ones. For a whole number from 1 to 6, use `INT(RND(1)*6)+1`.

## Graphics

The screen is 40 columns by 25 rows. There are two ways to draw.

**Print it.** Type graphics characters with Shift and a letter, or click them on the graphics keys (F2). This one-line favourite draws a maze:

```
10 PRINT CHR$(205.5+RND(1));: GOTO 10
```

**Poke it.** The screen is memory, from 32768 (top left) to 33767 (bottom right). Each row takes 40 places:

```
10 PRINT "{CLR}"
20 X=20: Y=12
30 POKE 32768+Y*40+X,81
```

`POKE` uses screen codes, which are not the same as `CHR$` codes: 1 to 26 are A to Z, 32 is a space, 48 to 57 are the digits, 81 is a ball, 83 is a heart and 160 is a solid block. Add 128 to reverse a character. `PEEK` tells what is on a place, which is how a game notices a collision.

### Useful character codes for CHR$

| Code | Effect | Code | Effect |
|---|---|---|---|
| 13 | Return | 147 | Clear the screen |
| 17 | Cursor down | 145 | Cursor up |
| 29 | Cursor right | 157 | Cursor left |
| 18 | Reverse on | 146 | Reverse off |
| 19 | Home | 34 | Quotation mark |
| 20 | Delete | 148 | Insert |
| 14 | Small letters | 142 | Capitals and graphics |

### Useful memory locations

| Location | Meaning |
|---|---|
| 32768 to 33767 | The screen |
| 59468 | `POKE` 12 for capitals and graphics, 14 for small letters |
| 151 | `PEEK`: the key that is held down, 255 for none |
| 152 | `PEEK`: 1 while Shift is held down |
| 158 | Number of keys waiting. `POKE 158,0` forgets them |
| 141, 142, 143 | The clock `TI` |
| 198, 216 | The cursor's column and row |

The other addresses below 36864 can be used to store numbers, but have no effect.

## Data files

A program can keep its own data in text files. They get the ending `.seq` and are in the tape folder.

```
10 OPEN 1,1,1,"SCORES"
20 PRINT#1,"ANN"
30 PRINT#1,42
40 CLOSE 1
```

```
10 OPEN 1,1,0,"SCORES"
20 INPUT#1,N$,S
30 PRINT N$;S
40 IF ST=0 THEN 20
50 CLOSE 1
```

`OPEN file,device,mode,"name"`:

| Device | Mode and name |
|---|---|
| 1 (tape) | Mode 0 reads, mode 1 writes a new file |
| 8 (disk) | The name tells: `OPEN 1,8,2,"SCORES,S,W"` writes, `R` reads and `A` adds to the end |
| 3 | The screen |
| 4 | The printer: text is added to `PRINTER.txt` in the tape folder |

To print a listing: `OPEN 4,4: CMD 4: LIST`, and then `PRINT#4: CLOSE 4`.

## Error messages

A message such as `?SYNTAX ERROR IN 20` names the line. Type `LIST 20` to see it.

| Message | Usual reason |
|---|---|
| `SYNTAX` | A typing mistake, a missing bracket, or a variable name with a BASIC word in it |
| `TYPE MISMATCH` | Text where a number belongs, or the other way round |
| `ILLEGAL QUANTITY` | A number outside the allowed range |
| `UNDEF'D STATEMENT` | `GOTO` or `GOSUB` to a line that does not exist |
| `UNDEF'D FUNCTION` | `FN` before its `DEF FN` has run |
| `NEXT WITHOUT FOR` | `NEXT` does not match a loop |
| `RETURN WITHOUT GOSUB` | The program ran into a subroutine; put `END` before it |
| `OUT OF DATA` | `READ` finds no more `DATA` |
| `BAD SUBSCRIPT` | A place outside the list; use `DIM` |
| `REDIM'D ARRAY` | `DIM` twice for the same list |
| `DIVISION BY ZERO` | Division by 0 |
| `OVERFLOW` | A number above 1.7E+38 |
| `STRING TOO LONG` | Text longer than 255 characters, or a program line that is too long |
| `OUT OF MEMORY` | Too large lists, or more than 10 loops or 26 subroutines inside each other |
| `ILLEGAL DIRECT` | `INPUT`, `GET` and `DEF` only work in a program |
| `CAN'T CONTINUE` | `CONT` after an error or a change to the program |
| `FILE NOT FOUND` | There is no such file in the tape folder |
| `FILE OPEN`, `FILE NOT OPEN` | `OPEN` twice, or no `OPEN` at all |
| `NOT INPUT FILE`, `NOT OUTPUT FILE` | Reading a file opened for writing, or the reverse |
| `BAD DATA` | A file has text where a number was expected |
| `VERIFY` | The file is not the same as the program |
| `NO MACHINE CODE` | `SYS` or `USR`, which the simulator does not have |

## Speed

At PET speed, chosen in the Machine menu, programs take about as long as on a real PET: an empty loop to 1000 takes a little over a second. Choose this for old games. Full speed runs as fast as your computer can.

## Sample programs

Choose File, Samples, then press F5. Type `LIST` to see how a program is made.

| Sample | What it does |
|---|---|
| hello | Asks for your name |
| guess | A number guessing game |
| snake | A game; steer with W A S D or the arrow keys |
| maze | Draws an endless maze |
| sine | Plots a curve |
| clock | A big digital clock |
| phonebook | Keeps names and numbers in a data file |
| geometry | Circle, rectangle, triangle, polygon, sphere, cylinder and cone |
| interest | Compound interest, year by year |
| annuity | Savings, loans and pensions with equal payments |
| loan | Repayment plan with interest and balance for each payment |

The financial samples assume that you pay at the end of each period. Amounts are exact to the cent up to about 10 million, because the PET keeps nine digits. Real banks may round and count days differently.

## Differences from a real PET

This is a simulator of BASIC, written from scratch. It does not copy the Commodore ROM or imitate the processor.

- Machine code (`SYS`, `USR`) does not run, so programs that contain it do not work.
- There is no sound.
- The program and variables are not found in memory with `PEEK`, and ROM addresses give 0.
- The timing at PET speed is approximate.
- `RND` gives other numbers than a real PET.
- The disk commands and the extra words of BASIC 4.0, such as `DLOAD`, are not included.
