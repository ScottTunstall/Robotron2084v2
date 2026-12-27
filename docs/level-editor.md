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

3. Change the values in the grid. There is a row for each wave. Click a tick box to switch it. For anything else, either double-click it to open [the wave's dialog](#the-waves-dialog), or click it and type the new value in the grid. `F2` changes the value that is there. `Enter` keeps a change and `Esc` puts the old value back. Rest the mouse on a column's heading to see how low and how high it may go.
   The CLASSIC tab has fewer columns: only what the arcade's own waves have.
   **Electrode Type** can be changed for any wave. CLASSIC has the nine shapes of the original game: Star, Snowflake, Square, Triangle, Rectangle, Diamond, TwentyEightyFour, HollowSquare and Spiral. EXTENDED has those and Block. In December, Christmas electrodes take the place of the nine shapes on CLASSIC wave 1 and EXTENDED waves 1 to 7, whatever is chosen.
   In the EXTENDED tabs, **Time Limit In Seconds** is grey and cannot be changed until **Is Bonus Wave** is ticked. Taking the tick away puts the time limit back to 0.
4. Choose **File > Save**. Every tab with changes is saved. A tab with a `*` has changes that are not saved yet.

The game reads the waves as it starts, so start it again to see a change. If you changed the files in the repository, build the game first, which copies them next to the program.

## The wave's dialog

Double-click a value to open a dialog for its wave, on the tab that has that value. Double-click the wave's number to start on the first tab. The tabs are Family members, Electrodes, Grunts, Hulks, Spheroids, Enforcers, Brains, Quarks and Tanks. Rest the mouse on a value to see what it does. How low and how high it may go is next to it.

**OK** puts the changes in the grid, and **Cancel** leaves the wave as it was. Nothing is saved to the file until you choose **File > Save**. A value that is wrong turns red, as it does in the grid.

Max Drops X2 is on both the Spheroids and the Quarks tab, because they share it. In the EXTENDED tabs, these have no place in the dialog and are changed in the grid: Is Special Wave, Is Bonus Wave, Time Limit In Seconds, Openings, Berzerk Speak and the two Berzerk robot counts.

## Copy a row

1. Right-click the wave's number, in the first column, and choose **Copy row**.
2. Right-click the number of the wave to change, and choose **Paste row**. Every value but the wave's number is replaced. You can paste the same row again over other waves.

A row can only be pasted into the grid it was copied from, so **Paste row** is grey in the other tabs. A row can also be pasted into a spreadsheet, but not from one back into the editor.

## When it will not save

Nothing is saved while any value in any tab is wrong or too much. The value turns red, and the list at the bottom of the window says what is wrong. It can be something typed that is not a number, a number outside its limits, a wave that is too crowded, or one that could never be won or would be over at once.

## When Windows will not let it save

A game installed for all users is in `Program Files`, where only an administrator may change files. The editor says that it could
not save, and the files are left as they were. Start the editor with **Run as administrator** to change that copy of the game.

## What it does not do

- It cannot add or remove a wave.
- The Christmas trees and presents are not in the grid. The game brings them out itself in December.
