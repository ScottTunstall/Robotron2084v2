# The level editor

[Back to the README](../README.md)

The level editor changes what is in each wave: how many of each robot, how fast they are, and so on. It runs on Windows.

> **WARNING: contains spoilers.** The grids show what is in every wave of the EXTENDED game.

Install it with its own [setup program](installer.md#the-level-editors-installer), or start it from the repository root:

```
dotnet run --project tools/Robotron2084.LevelEditor
```

## Load, change, save

1. Choose **File > Load** and pick a folder of wave tables. In the repository it is `src/Robotron2084/Content/Waves`. In a copy of the game it is `Content\Waves`, in the folder the game is in. If the game was installed for one user, that is `%LocalAppData%\Programs\Robotron 2084\Content\Waves`.
2. Pick a tab:

   | Tab | The games that play it |
   |---|---|
   | CLASSIC: one player / two player alternate | Both of those, in CLASSIC |
   | EXTENDED: one player / two player alternate | Both of those, in EXTENDED |
   | EXTENDED: two player simultaneous | Two players together, in EXTENDED |

3. Change the values in the grid. There is a row for each wave. Click a tick box to switch it. For anything else, either double-click it to open [the wave's dialog](#the-waves-dialog), or click it and type the new value in the grid. `Enter` or `F2` starts changing the value that is there. `Enter` again keeps the change and moves to the wave below, and `Esc` puts the old value back. On a tick box, press `Enter` and then the space bar to switch it. On an electrode type, `Enter` shows the list: choose with the arrow keys, press `Enter` to close the list, and `Enter` again to keep the choice. Rest the mouse on a column's heading to see what it does, and how low and how high it may go.
   The CLASSIC tab has fewer columns: only what the arcade's own waves have.
   **Electrode Type** can be changed for any wave. CLASSIC has the nine shapes of the original game: Star, Snowflake, Square, Triangle, Rectangle, Diamond, TwentyEightyFour, HollowSquare and Spiral. EXTENDED has those and Block. In December, Christmas electrodes take the place of the nine shapes on CLASSIC wave 1 and EXTENDED waves 1 to 7, whatever is chosen.
   In the EXTENDED tabs, **Time Limit In Seconds** is grey and cannot be changed until **Bonus Wave** is ticked. Taking the tick away puts the time limit back to 0.
   The game does not end after the last wave in the table. It goes back and plays the last few waves again, round and round. The box above the grid says how many it repeats, and the note beside it gives an example: "Wave 41 plays wave 21 again, wave 42 plays wave 22, and so on."
4. Choose **File > Save**. Every tab with changes is saved. A tab with a `*` has changes that are not saved yet.

The game reads the waves as it starts, so start it again to see a change. If you changed the files in the repository, build the game first, which copies them next to the program.

## Undo and redo

**Edit > Undo** (`Ctrl+Z`) takes back the last change, and **Edit > Redo** (`Ctrl+Y`) makes it again. You can go back through every change since you loaded the folder, one at a time, whichever tab it was in. The editor shows you the value that changed.

- Pasting rows, choosing **OK** in a wave's dialog, and **File > Reset To Defaults** each count as one change.
- Saving does not stop you undoing. Undo only changes what is on the screen, so choose **File > Save** again to put it in the file.
- Once you make a new change, what you had undone cannot be redone.
- Loading a folder, or closing the editor, forgets the changes made before it.

## Recent folders

**File > Recent folders** lists the last five folders you loaded, with the latest first. Press the number in front of a folder to load it. From the keyboard, that is `Alt+F`, then `R`, then `1` for the first.

The list is kept in `%LocalAppData%\Robotron2084\LevelEditorSettings.json`. The file is made the first time you load a folder, and the editor works without it. Delete it to empty the list. If the file is damaged, the editor says so at the bottom of the window and leaves it alone, so correct it or delete it.

## Reset to defaults

**File > Reset To Defaults** puts waves back to the ones that came with the game. Load a folder first: it is that folder's files that are reset.

| Choice | The games whose waves are reset |
|---|---|
| All | All of them |
| Classic Mode | CLASSIC: one player / two player alternate |
| Extended Mode (Single Player) | EXTENDED: one player / two player alternate |
| Extended Mode (Two Player Simultaneous) | EXTENDED: two player simultaneous |

The editor says what will happen and asks whether you are sure. **Yes** resets the waves and saves them straight away. Every change to them is lost, saved or not. If you did not mean it, **Edit > Undo** brings them back until you close the editor or load a folder. Then choose **File > Save** to put them back in the file. **No** does nothing. The tabs you did not choose keep their changes.

The default waves are inside the program, so changing a file never changes them.

## The wave's dialog

Double-click a value to open a dialog for its wave, on the tab that has that value. Double-click the wave's number to start on the first tab. The tabs are Family members, Electrodes, Grunts, Hulks, Spheroids, Enforcers, Brains, Quarks and Tanks. An EXTENDED wave has a Wave tab before them, for the wave itself. Rest the mouse on a value to see what it does. How low and how high it may go is next to it.

You can also open it from [the blank column](#edit-copy-and-paste-rows).

**OK** puts the changes in the grid, and **Cancel** leaves the wave as it was. Nothing is saved to the file until you choose **File > Save**. A value that is wrong turns red, as it does in the grid.

Most Enforcers Per Spheroid, on the Spheroids tab, and Most Tanks Per Quark, on the Quarks tab, are separate numbers, from 4 to 6. Enter the number you want: 5 means up to 5. The game multiplies it by 2, picks a random number up to that, and drops half of it, so there is no need to double it yourself. A harder or easier difficulty setting moves it a little.

The Wave tab shows the wave's number, which cannot be changed. The values on it are Special Wave, Bonus Wave, Time Limit In Seconds, Doors Opened Each Time and Berzerk Robots Talk. A time limit can only be changed while Bonus Wave is ticked.

The two Berzerk robot counts have no place in the dialog and are changed in the grid. Double-clicking a tick box in the grid only changes the tick. Double-click beside it to open the dialog.

## Copy and paste a value

1. Click a value and press `Ctrl+C`, or right-click it and choose **Copy Value**.
2. Click where it is to go and press `Ctrl+V`, or right-click there and choose **Paste Value**. If several values are selected, all of them change.

- A value only goes over others of the same kind. A number cannot go in **Electrode Type** or a tick box, an electrode type cannot go in a number, and so on.
- It can only be pasted into the grid it was copied from. A value from Excel or another program can go into any grid, if it is of the right kind.
- A wave's number, and a time limit that is grey, cannot be pasted over.
- A number that is too high or too low is pasted, and turns red.

When it cannot be pasted, **Paste Value** is grey. Rest the mouse on it to see why. With `Ctrl+V`, a message says why.

## Edit, copy and paste rows

The first column of every grid is blank. It stands for the whole row. Right-click it for these:

| Option | Key | What it does |
|---|---|---|
| **Edit Row** | `F2` | Opens [the wave's dialog](#the-waves-dialog). Double-clicking the blank column does the same. If several rows are selected, `F2` opens the first of them |
| **Copy Row** | `Ctrl+C` | Copies the selected rows |
| **Paste Row** | `Ctrl+V` | Pastes the copied rows over the selected ones |

The keys work while a row is selected, without opening the menu. They are the ones Excel uses. While only a value is selected, `F2` changes that value in the grid. While the menu is open, the underlined letter picks an option.

To copy rows:

1. Click the blank column to select a row. Hold `Shift` and click another to select every row between them, or hold `Ctrl` to add one row at a time. The top left corner selects them all.
2. Right-click the blank column of a selected row and choose **Copy Row**, or press `Ctrl+C`.
3. Select where they are to go, and choose **Paste Row** from the same menu, or press `Ctrl+V`.

Every value but the wave's number is replaced. If only the first row is selected, the copied rows go over it and the ones below it. If more rows are selected than were copied, and the copied ones fit them exactly, they are repeated. So one copied row can be pasted over many.

Rows can only be pasted into the grid they were copied from. When they cannot be pasted, **Paste Row** is grey. Rest the mouse on it to see why.

### To and from Excel

Copied rows can be pasted into Excel or another spreadsheet, with their headings above them. To bring rows back, copy them in the spreadsheet **together with the headings**, then paste them as above.

- Every column of the grid must be there, under its own heading. The order does not matter, and nor do capitals. A heading may also be the value's name in the JSON file, such as `MaxTanksPerQuark`.
- The rows go where you paste them, whatever is in the Wave Number column.
- There must be no empty row between the waves, and no values in a column without a heading. Nothing is pasted until that is put right, so no value is lost and no wave goes in the wrong place.
- A value that is wrong is pasted, and turns red.
- A time limit is left out if the wave is not a bonus wave.
- Rows of the EXTENDED game cannot be pasted into the CLASSIC grid, or the other way round. The two EXTENDED grids have the same headings, so a spreadsheet's rows can go into either.

## When it will not save

Nothing is saved while any value in any tab is wrong or too much. The value turns red, and the list at the bottom of the window says what is wrong. It can be something typed that is not a number, a number outside its limits, a wave that is too crowded, or one that could never be won or would be over at once.

## When another program has changed the files

If something else has changed a file since you loaded it, choosing **File > Save** saves nothing at first. It says which files, and asks what to do:

- **Load again** gets the files as they are now. Every change you have not saved, in any tab, is lost.
- **Save over them** keeps your changes. What the other program changed in those files is lost.
- **Cancel** does nothing, so you can look at the files first.

It only asks about files it is about to save.

## When Windows will not let it save

A game installed for all users is in `Program Files`, where only an administrator may change files. The editor says that it could
not save, and the files are left as they were. If there are changes in several tabs, either all of them are saved or none are, and
the tabs keep their `*`. Start the editor with **Run as administrator** to change that copy of the game.

## What it does not do

- It cannot add or remove a wave.
- The Christmas trees and presents are not in the grid. The game brings them out itself in December.
