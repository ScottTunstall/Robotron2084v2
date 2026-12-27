import sys
from svglib import Svg, FONT

VERSION, DATE, COMMIT = sys.argv[1], sys.argv[2], sys.argv[3]
OUT = sys.argv[4]

W, H = 2010, 1480
s = Svg(W, H, f"Robotron 2084 - component diagram v{VERSION} ({DATE})",
        f"Component diagram of src/Robotron2084, version {VERSION}, drawn {DATE} from main at {COMMIT}.")

s.text(30, 44, "Robotron 2084 — component diagram", 26, "700", "#1d1d1d")
s.text(30, 68, "The game ships as one executable. Each box inside it is a C# namespace (and its folder): what it does, and what passes "
               "between them. Arrows point from the namespace that uses to the one that is used.", 13, fill="#555")
s.mid.append(f'<rect x="{W-370}" y="18" width="340" height="58" rx="4" fill="#fafafa" stroke="#999"/>')
s.text(W - 355, 40, f"Version {VERSION}", 15, "700", "#1d1d1d")
s.text(W - 355, 60, f"Drawn {DATE}  ·  main @ {COMMIT}", 12, fill="#555")

# executable boundary
s.back.append('<rect x="30" y="95" width="1545" height="1340" rx="10" fill="none" stroke="#333" stroke-width="2"/>')
s.back.append(f'<text x="48" y="120" font-family="{FONT}" font-size="14" font-weight="700" fill="#333">'
              '«executable»  Robotron2084.exe   (src/Robotron2084, .NET 10, MonoGame DesktopGL, Windows)</text>')

NS = "«namespace»"


def ns(x, y, w, h, name, theme, lines):
    return s.comp(x, y, w, h, name, theme, lines, stereo=NS, icon=False)


def group(x, y, w, h, name, theme, lines):
    return s.comp(x, y, w, h, name, theme, lines, stereo="«group»", dashed=True, icon=False)


root = ns(560, 135, 480, 130, "Robotron2084  (the root namespace)", "host", [
    "Program.cs (top-level code, no namespace) runs the game and shows",
    "a message box on a crash. RobotronGame : Game loads content,",
    "settings, audio and input; runs Update/Draw 60 times a second;",
    "draws a 640×400 canvas scaled to the window; handles global",
    "keys (start, full screen, dev)"])

states = ns(60, 315, 1480, 150, "Robotron2084.States", "states", [
    "GameStateManager holds one IGameState (a screen) and forwards Update and Draw to it. Each screen makes the next one and calls TransitionTo.",
    "States.Attract:  TitleScreen, Storyline, Attract (a demo game), HighScoreTable          States.Menus:  MainMenu, Settings, DefineInputs",
    "States.Gameplay:  Playing (one wave at a time), WaveClear          States.ScoreEntry:  GameOver, InitialsEntry, EntriesMaximum",
    "States.DeveloperTools:  DeveloperTools, SoundTest, SpeechTest          States.SpriteTest:  SpriteTest"])

attract = ns(60, 520, 270, 180, "Robotron2084.AttractMode", "states", [
    "The storyline and title pages",
    "AttractPageMachine runs page",
    "scripts; AttractObjectMachine",
    "and AttractMovie animate the",
    "characters"])

core = ns(60, 750, 270, 150, "Robotron2084.Core", "core", [
    "Used by every namespace",
    "ArcadeClock, ArcadeRandom,",
    "IntVector2, Direction8, ScreenSize,",
    "ArcadeFrameTimer"])
tuning = ns(60, 930, 270, 160, "Robotron2084.Tuning", "core", [
    "Used by every namespace",
    "The ROM's numbers, one class",
    "per kind: speeds, delays,",
    "collision sizes, wave palettes,",
    "HUD layout"])

# the playfield, with its child namespaces inside it, and the waves and the session beside it
level = ns(380, 520, 560, 380, "Robotron2084.Playfield", "level", [
    "Where a wave is played. PlayField is the orchestrator: entities ask it, it decides."])
g_pf = group(395, 590, 260, 150, "PlayField and its helpers", "level", [
    "PlayField: runs the wave", "PlayfieldEntities: the 19 lists", "PlayfieldPlayers, PlayerState",
    "PlayfieldCollisions, -Effects", "CollisionResponder, TankShellLimit", "GorfReturns, GruntSpeedProgression"])
spawn = ns(665, 590, 260, 150, "Playfield.Spawning", "spawn", [
    "IWaveSpawnStrategy per kind (wave start)", "MidWaveSpawner (enforcers, progs, …)",
    "IDoorwaySpawnStrategy: Reserve-", "DoorwaySpawnStrategy, DoorwayBatch"])
g_start = ns(395, 752, 260, 138, "Playfield.WaveStart", "level", [
    "WaveStartPhase, WaveStartSequence", "WaveMaterialisation, RobotTransporter:", "robots form or beam in",
    "PlayerAppear"])
g_walls = ns(665, 752, 260, 138, "Playfield.Walls, .LastLifeLost", "level", [
    "PlayfieldWall, LaserWallFlares", "WallDoorways, WallDoors", "LastLifeLostSequence: the end of an",
    "EXTENDED game"])
waves = ns(965, 520, 255, 170, "Robotron2084.Waves", "spawn", [
    "What each wave contains", "WaveParamsGenerator → WaveParams", "WaveTables: one table for each",
    "game style and mode", "DifficultyTuning, BozoMode"])
session = ns(965, 710, 255, 190, "Robotron2084.Session", "session", [
    "The game in progress", "GameSession, PlayerSlot, LivesCounter", "ScoreBoard, ScoreValues", "GameMode, GameStyle",
    "RobotSpeech: RobotTaunts,", "PlayerKilledSpeech (listener)"])

hud = ns(1270, 520, 270, 180, "Robotron2084.Hud", "host", [
    "ArcadeHud: scores, spare lives", "ScoreFormatter: how a score is", "shown"])
platform = ns(1270, 750, 270, 150, "Robotron2084.Platform", "host", [
    "DisplayInfo: asks SDL for the", "size of the desktop"])

ents = ns(380, 950, 420, 140, "Robotron2084.Entities", "entities", [
    "Player, PlayerLaser, the robots (Grunt, Hulk, Brain, …),",
    "shots, FamilyMember, effects. Each is an IEntity:",
    "Update(gameTime, PlayField) and Draw(spriteBatch).",
    "Collections: one EntityList<T> per kind",
    "Collisions: IContactTestStrategy, CollisionResult records"])
events = ns(840, 950, 380, 140, "Robotron2084.Events", "events", [
    "GameEventHub : IGameEvents (one per game)",
    "GameEvent: PlayerKilled, EnemyKilled,",
    "FamilyMemberRescued, WaveStarted, …",
    "NullGameEvents for the attract demo"])

# service row
inp = ns(60, 1170, 240, 190, "Robotron2084.Input", "input", [
    "IPlayerInputSource.Poll()", "BoundPlayerInputSource: keys", "and pads via ControlSettings",
    "PlayerControls, ControlCapture", "DeveloperKeys"])
audio = ns(330, 1170, 370, 190, "Robotron2084.Audio", "audio", [
    "Sound (static) → SoundEngine → IAudioSink", "SoundBoardAudioSink runs the board in",
    "Audio.Synthesis, a native copy of the arcade", "sound board, and streams PCM at 44.1 kHz",
    "Speech (static) → SpeechChannel → ISpeechVoice", "SoundEffectSpeechVoice: Berzerk and Gorf lines"])
gfx = ns(730, 1170, 260, 190, "Robotron2084.Graphics", "graphics", [
    "TextureSet: every sprite frame", "via ITextureSource", "BlitterDraw: sprites and glyphs",
    "ArcadeText, TunnelEffect, logos", "SpriteCollision: pixel masks", "used by Entities.Collisions"])
pal = ns(1020, 1170, 230, 190, "Robotron2084.Palette", "graphics", [
    "GamePalette", "PaletteAnimator", "WallColourCycle", "palettes for the high score", "and presentation pages"])
pers = ns(1280, 1170, 260, 190, "Robotron2084.Persistence", "persist", [
    "GameSettingsStore", "ControlSettingsStore", "HighScoreStore", "AtomicFile, AppDataPaths",
    "CrashLog"])

# externals
s.back.append(f'<text x="1625" y="120" font-family="{FONT}" font-size="14" font-weight="700" fill="#555">Outside the executable</text>')
u32 = s.comp(1625, 135, 350, 75, "user32.dll", "external", ["MessageBoxW: the one native dialog"], stereo="«system»", icon=False)
tools = s.comp(1625, 315, 350, 165, "Offline tools (not shipped)", "external", [
    "tools/Robotron2084.SpriteExtractor: sprite PNGs from ROM", "tools/Robotron2084.SoundPlayer: 6800 emulator",
    "   and the sound-fidelity tests", "tools/*.py: render and font checks",
    "They make the sprite PNGs in Content/;", "the game itself reads no ROM"], stereo="«tools»", icon=False)
mono = s.comp(1625, 930, 350, 190, "MonoGame DesktopGL 3.8", "external", [
    "Game loop, GraphicsDevice, SpriteBatch,", "RenderTarget2D, Effect", "Keyboard, GamePad",
    "SoundEffect, DynamicSoundEffectInstance", "ContentManager reads Content/*.xnb:",
    "sprites, font, colour-cycle effect, speech"], stereo="«framework»", icon=False)
appdata = s.comp(1625, 1230, 350, 130, "%LOCALAPPDATA% files", "external", [
    "game settings", "control bindings", "high score table", "crash log"], stereo="«file system»", icon=False)

# ---------- dependencies (dashed, open arrow) ----------
d = lambda pts, label=None, **k: s.rel(pts, "dep", label, **k)
cx = lambda b, f=0.5: b.x + b.w * f

d([(800, root.b), (800, states.y)], "GameStateManager.Update / Draw", lo=(8, 5), anchor="start")
d([(root.r, 172), (u32.x, 172)], "error box", lo=(0, -6))
d([(root.r, 240), (1595, 240), (1595, 960), (mono.x, 960)], "extends Game", at=(1300, 234))

# the root namespace starts the services
services = (inp, audio, gfx, pal, pers)
s.rel([(root.x, 200), (45, 200), (45, 1140), (cx(pers), 1140)], "line", color="#3c6db0")
for b in services:
    s.rel([(cx(b), 1140), (cx(b), 1170)], "dep", color="#3c6db0")
s.text(52, 1133, "Started by RobotronGame", 11, fill="#3c6db0", italic=True)

d([(cx(attract), states.b), (cx(attract), attract.y)], "title and storyline pages", lo=(8, 5), anchor="start")
d([(700, states.b), (700, level.y)], "Playing and Attract make a PlayField per wave", lo=(8, 5), anchor="start")
d([(cx(hud), states.b), (cx(hud), hud.y)], "draws scores", lo=(8, 5), anchor="start")
d([(states.r, 430), (1560, 430), (1560, 1265), (pers.r, 1265)], "settings, high scores", at=(1555, 1100), anchor="end")
d([(1090, states.b), (1090, waves.y)], "asks for the next wave", lo=(8, 5), anchor="start")
d([(level.r, 605), (waves.x, 605)])
d([(level.r, 805), (session.x, 805)])
d([(560, level.b), (560, ents.y)], "owns lists, UpdateAll, Draw", lo=(-8, 5), anchor="end")
d([(700, ents.y), (700, level.b)], "Update(…, PlayField): spawn requests", lo=(8, 5), anchor="start")
d([(ents.r, 1020), (events.x, 1020)])
s.text(820, 1012, "Raise", 10.5, anchor="middle", italic=True)
d([(1030, events.y), (1030, session.b)], "Handle(GameEvent)", lo=(8, 5), anchor="start")
d([(420, ents.b), (420, 1108), (inp.x + 210, 1108), (inp.x + 210, inp.y)], "Player polls", at=(335, 1103))
d([(620, ents.b), (620, audio.y)])
s.text(626, 1130, "Sound.Play, Speech.Say", 11, italic=True)
d([(760, ents.b), (760, 1108), (gfx.x + 200, 1108), (gfx.x + 200, gfx.y)], "TextureSet, BlitterDraw", at=(845, 1103))
d([(gfx.r, 1265), (pal.x, 1265)])
d([(hud.x, 625), (1250, 625), (1250, 1095), (pal.x + 190, 1095), (pal.x + 190, pal.y)], "fonts, palette", at=(1258, 1060), anchor="start")

# services -> framework / files
s.rel([(cx(inp), inp.b), (cx(inp), 1410), (1595, 1410), (1595, 1090), (mono.x, 1090)], "dep", color="#777")
for b in (audio, gfx):
    s.rel([(cx(b), b.b), (cx(b), 1410)], "line", color="#777")
s.text(900, 1404, "input, sound and drawing go through MonoGame", 11, fill="#666", italic=True, anchor="middle")
d([(pers.r, 1300), (appdata.x, 1300)], "AtomicFile", lo=(0, -6))

# key
kx, ky = 1625, 540
s.mid.append(f'<rect x="{kx}" y="{ky}" width="350" height="305" rx="4" fill="#fff" stroke="#bbb"/>')
s.text(kx + 12, ky + 22, "Key", 12, "700")
s.rel([(kx + 15, ky + 45), (kx + 75, ky + 45)], "dep")
s.text(kx + 85, ky + 49, "uses (calls, reads, makes)", 11.5)
s.comp(kx + 15, ky + 65, 120, 44, "Name", "core", [], stereo=NS, icon=False)
s.text(kx + 148, ky + 80, "a C# namespace and its folder;", 11.5)
s.text(kx + 148, ky + 95, "its .Models and .Extensions", 11.5)
s.text(kx + 148, ky + 110, "sub-namespaces are included", 11.5)
s.comp(kx + 15, ky + 130, 120, 44, "Name", "core", [], stereo="«group»", dashed=True, icon=False)
s.text(kx + 148, ky + 145, "classes from one namespace,", 11.5)
s.text(kx + 148, ky + 160, "grouped by job here only;", 11.5)
s.text(kx + 148, ky + 175, "not a namespace", 11.5)
s.comp(kx + 15, ky + 195, 120, 44, "Name", "external", [], stereo="«framework»", icon=False)
s.text(kx + 148, ky + 210, "outside the executable:", 11.5)
s.text(kx + 148, ky + 225, "a library, system DLL, files", 11.5)
s.text(kx + 148, ky + 240, "or tools", 11.5)
s.text(kx + 12, ky + 272, "Arrow labels say what one namespace asks", 11, fill="#666", italic=True)
s.text(kx + 12, ky + 287, "of the other. Colours match the class diagram.", 11, fill="#666", italic=True)

open(OUT, "w", encoding="utf-8").write(s.render())
print("wrote", OUT)
