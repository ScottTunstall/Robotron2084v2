# Diagrams

Pictures of how the game in `src/Robotron2084` is put together.

| Diagram | What it shows |
|---|---|
| Component diagram | The game's parts (one per source folder), what each does, and what passes between them |
| Class diagram | The main types in those parts and how they hold, make and call each other |

## Versions

Each file name gives the date it was drawn and its version: `<kind>-diagram-<yyyy-mm-dd>-v<n>.svg`. The same version, date and commit are printed in the top right corner of each diagram.

A new version is a new file. Old versions are kept, so you can compare how the design has changed.

| Version | Date | Drawn from | Files |
|---|---|---|---|
| 1 | 2026-12-13 | `main` at `7d2bee8` | [component diagram](component-diagram-2026-12-13-v1.svg), [class diagram](class-diagram-2026-12-13-v1.svg) |
| 2 | 2026-12-19 | `main` at `373e939a` | [component diagram](component-diagram-2026-12-19-v2.svg), [class diagram](class-diagram-2026-12-19-v2.svg) |
| 3 | 2026-12-19 | `main` at `1870ce7b` | [component diagram](component-diagram-2026-12-19-v3.svg), [class diagram](class-diagram-2026-12-19-v3.svg) |

## Making a new version

The diagrams are drawn by the scripts in `tools/diagrams/`. To make version 4, edit the scripts to match the code, then run this from `tools/diagrams/`:

```
python component_diagram.py 4 <yyyy-mm-dd> <commit> ../../docs/diagrams/component-diagram-<yyyy-mm-dd>-v4.svg
python class_diagram.py 4 <yyyy-mm-dd> <commit> ../../docs/diagrams/class-diagram-<yyyy-mm-dd>-v4.svg
```

Then add a row to the table above.
