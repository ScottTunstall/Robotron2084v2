import sys
from svglib import Svg

VERSION, DATE, COMMIT = sys.argv[1], sys.argv[2], sys.argv[3]
OUT = sys.argv[4]

W, H = 2420, 2235
s = Svg(W, H, f"Robotron 2084 - class diagram v{VERSION} ({DATE})",
        f"Class diagram of src/Robotron2084, version {VERSION}, drawn {DATE} from main at {COMMIT}.")

# ---------------- title block ----------------
s.text(30, 44, "Robotron 2084 — class diagram", 26, "700", "#1d1d1d")
s.text(30, 68, "The main types in src/Robotron2084 and how they hold, make and call each other. Each frame is a C# namespace. "
               "Members shown are a selection: the ones that explain the design.", 13, fill="#555")
s.mid.append(f'<rect x="{W-370}" y="18" width="340" height="58" rx="4" fill="#fafafa" stroke="#999"/>')
s.text(W - 355, 40, f"Version {VERSION}", 15, "700", "#1d1d1d")
s.text(W - 355, 60, f"Drawn {DATE}  ·  main @ {COMMIT}", 12, fill="#555")

# =============== Column 1: root namespace ===============
s.frame(30, 95, 770, 295, "Robotron2084", "host", "the root namespace")

game = s.cls(50, 140, "RobotronGame", "host", "extends Microsoft.Xna.Framework.Game", fields=[
    "- _gameStateManager: GameStateManager",
    "- _gameStateParams: GameStateParams",
    "- _textureSet: TextureSet",
    "- _paletteAnimator: PaletteAnimator",
    "- _gameSettingsStore: GameSettingsStore",
    "- _controlSettingsStore: ControlSettingsStore",
    "- _highScoreStore: HighScoreStore",
    "- _playerInputSource: IPlayerInputSource"], methods=[
    "# LoadContent()", "# Update(GameTime)", "# Draw(GameTime)"], w=340)
s.note(440, 140, 340, [
    "Program.cs is top-level code (no namespace):",
    "it makes and runs RobotronGame. On a file it",
    "cannot read, or a crash, it shows a message",
    "box (NativeMessageBox, user32) and writes",
    "CrashLog."], size=11)

# =============== Column 1: States ===============
s.frame(30, 410, 770, 690, "Robotron2084.States", "states", "the screens")

gsp = s.cls(50, 455, "GameStateParams", "states", "«record»", qual="Robotron2084.States.Models", fields=[
    "+ TextureSet: TextureSet",
    "+ HighScoreStore: HighScoreStore",
    "+ ControlSettings: ControlSettings",
    "+ PlayerInputSource: IPlayerInputSource",
    "+ GameSettings: GameSettings",
    "+ Random: Random"], w=340)

playing = s.cls(50, 640, "PlayingState", "states", "«IGameState»", qual="Robotron2084.States.Gameplay", fields=[
    "- _gameSession: GameSession",
    "- _playField: PlayField",
    "- _gameEventHub: GameEventHub",
    "- _waveParamsGenerator: WaveParamsGenerator",
    "- _pauseToggle: PauseToggle"], methods=[
    "+ CreateNewGame(...): PlayingState",
    "- BuildField(): PlayField"], w=340)

s.note(50, 850, 340, [
    "Other screens (all IGameState), by namespace:",
    "States.Attract:  TitleScreen, Storyline,",
    "   HighScoreTable",
    "States.Menus:  MainMenu, Settings, DefineInputs",
    "States.Gameplay:  WaveClear",
    "States.ScoreEntry:  GameOver, InitialsEntry,",
    "   EntriesMaximum (ScoreEntryCeremony picks)",
    "States.DeveloperTools:  DeveloperTools,",
    "   SoundTest, SpeechTest",
    "States.SpriteTest:  SpriteTest"], size=11, bold_first=True)

gsm = s.cls(440, 455, "GameStateManager", "states", fields=[
    "+ CurrentGameState: IGameState"], methods=[
    "+ TransitionTo(next: IGameState)",
    "+ Update(GameTime)",
    "+ Draw(SpriteBatch, SpriteFont)"], w=340)
igs = s.cls(440, 595, "IGameState", "states", "«interface»", methods=[
    "+ Update(GameTime, GameStateManager)",
    "+ Draw(SpriteBatch, SpriteFont)"], w=340, italic=True)
icgs = s.cls(440, 705, "IClosableGameState", "states", "«interface»", methods=["+ Close()"], w=180, italic=True)
ias = s.cls(650, 705, "IAttractState", "states", "«interface»", w=130, italic=True, note="marker only")
attract = s.cls(440, 805, "AttractState", "states", qual="Robotron2084.States.Attract", fields=[
    "- _demoPlayerInputSource: DemoPlayerInputSource",
    "- _playField: PlayField"], note="the demo game: a PlayField with NullGameEvents", w=340)

s.rel([game.right(0.7), (415, game.y + game.h * 0.7), (415, gsm.y + 20), (gsm.x, gsm.y + 20)], "compose", "owns 1", at=(420, 330), anchor="start")
s.rel([game.bottom(0.5), gsp.top(0.5)], "compose", "builds", lo=(28, 4))
s.rel([gsm.bottom(0.5), igs.top(0.5)], "assoc", "current 1", lo=(30, 4))
s.rel([icgs.top(0.5), (icgs.top(0.5)[0], igs.b)], "inherit")
s.rel([(635, attract.y), (635, igs.b)], "realize")
s.rel([attract.top(0.88), (attract.top(0.88)[0], ias.b)], "realize")
s.rel([playing.top(0.3), (playing.top(0.3)[0], gsp.b)], "assoc", "uses", lo=(20, 4))

# =============== Column 1: Events ===============
s.frame(30, 1130, 770, 300, "Robotron2084.Events", "events", "one hub per game")

hub = s.cls(50, 1175, "GameEventHub", "events", fields=[
    "- _listeners: IGameEventListener[]"], methods=[
    "+ Subscribe(IGameEventListener)",
    "+ Unsubscribe(IGameEventListener)",
    "+ Raise(GameEvent)"], w=340)
ilis = s.cls(470, 1175, "IGameEventListener", "events", "«interface»", methods=["+ Handle(GameEvent)"], w=190, italic=True)
igev = s.cls(470, 1290, "IGameEvents", "events", "«interface»", methods=["+ Raise(GameEvent)"], w=150, italic=True)
nullev = s.cls(640, 1290, "NullGameEvents", "events", note="attract: drops all", w=140)
s.note(470, 1370, 310, ["GameEvent: PlayerKilled, EnemyKilled, WaveStarted, …"], size=10.5)

s.rel([(hub.r, ilis.y + 30), (ilis.x, ilis.y + 30)], "assoc", "0..*", lo=(0, -5))
s.rel([hub.bottom(0.9), (hub.x + hub.w * 0.9, igev.y + 30), (igev.x, igev.y + 30)], "realize")
s.rel([nullev.left(0.5), igev.right(0.5)], "realize")

# =============== Column 2: Playfield, Waves and Session ===============
s.frame(830, 95, 790, 925, "Robotron2084.Playfield", "level", "PlayField orchestrates one wave")
s.frame(830, 1030, 400, 410, "Robotron2084.Waves", "spawn", "what each wave contains")
s.frame(1235, 1030, 385, 410, "Robotron2084.Playfield (more)", "level")
s.frame(830, 1448, 790, 272, "Robotron2084.Session", "session", "the game in progress")

pf = s.cls(850, 140, "PlayField", "level",
           "«IEntityUpdateAndDraw, IWallDoorEvents, IDoorwayEvents, IRobotFreeze»", fields=[
    "+ PlayfieldEntities: PlayfieldEntities",
    "+ PlayfieldWall: PlayfieldWall",
    "+ WaveParams: WaveParams",
    "+ Players: PlayerList",
    "- _playerStates: List<PlayerState>",
    "- _collisionResponder: CollisionResponder",
    "- _waveStartSequence: WaveStartSequence",
    "- _waveMaterialisation: WaveMaterialisation",
    "- _midWaveSpawner: MidWaveSpawner",
    "- _wallDoors: WallDoors",
    "- _doorwaySpawnStrategy: IDoorwaySpawnStrategy"], methods=[
    "+ Update(GameTime)",
    "+ Draw(SpriteBatch)",
    "+ IsWaveCleared(): bool",
    "+ KillPlayer(Player)",
    "+ SpawnGrunt / SpawnEnforcer / SpawnProg /",
    "  SpawnSpark / SpawnTank / SpawnTankShell(...)",
    "+ CanDropEnforcer / CanFireShell(): bool"], w=420)

pfe = s.cls(1310, 140, "PlayfieldEntities", "level", fields=[
    "+ Grunts: GruntList",
    "+ Hulks: HulkList",
    "+ Brains: BrainList",
    "+ FamilyList: FamilyList",
    "+ … 19 entity lists in all"], methods=[
    "+ UpdateAll(GameTime)",
    "+ DrawBehindShots(SpriteBatch)",
    "+ DrawInFrontOfShots(SpriteBatch)",
    "+ PruneDead()",
    "+ AreEnemiesWhoMustDieGone(): bool"], w=290)

ieud = s.cls(1310, 420, "IEntityUpdateAndDraw", "level", "«interface»", methods=[
    "+ UpdateEntity(IEntity, GameTime)",
    "+ DrawEntity(IEntity, SpriteBatch)"], w=290, italic=True)

pstate = s.cls(850, 545, "PlayerState", "level", fields=[
    "+ Player: Player",
    "+ LaserSlots: LaserSlots",
    "+ ScoreBoard: ScoreBoard",
    "+ LivesCounter: LivesCounter",
    "+ RescuesThisLife: int"], w=250)

wss = s.cls(1130, 545, "WaveStartSequence", "level", qual="Robotron2084.Playfield.WaveStart", methods=[
    "+ Update()", "+ IsLive(): bool", "+ HasJustGoneLive(): bool"], w=200)
wmat = s.cls(1130, 670, "WaveMaterialisation", "level", qual="Robotron2084.Playfield.WaveStart", methods=[
    "+ Queue(robot: IEntity)", "+ Advance(PlayfieldEntities, Rectangle)"], w=280)

resp = s.cls(850, 705, "CollisionResponder", "level",
             methods=["+ Respond(CollisionResult)"], w=250)
cres = s.cls(850, 815, "CollisionResult", "level", "«abstract record»", qual="Robotron2084.Entities.Collisions.Models",
             w=250, italic=True)
cres_sub = s.note(850, 905, 250, [
    "12 result records, same namespace:",
    "LaserHitResult",
    "PlayerRescuedFamilyMemberResult",
    "HulkKilledFamilyMemberResult",
    "BrainCaughtFamilyMemberResult …"], size=11)

ict = s.cls(1130, 790, "IContactTest", "level", "«interface»", qual="Robotron2084.Entities.Collisions",
            methods=["+ Touches(IEntity, IEntity): bool"], w=280, italic=True)
pct = s.cls(1130, 900, "PixelContactTest", "level", qual="Robotron2084.Entities.Collisions", w=140)
bct = s.cls(1340, 900, "BoxContactTest", "level", qual="Robotron2084.Entities.Collisions", w=130)

walls = s.cls(1420, 545, "WallDoors", "level", qual="…Playfield.Walls", methods=["+ Open(side)", "+ Close(side)", "+ Update()"], w=160)
wdoor = s.cls(1420, 690, "WallDoor", "level", qual="…Playfield.Walls", methods=["+ Open()", "+ Close()", "+ Tick()"], note="IWallDoorEvents → PlayField", w=160)

s.rel([pf.right(0.08), (pfe.x, pf.y + pf.h * 0.08)], "compose", "owns 1", lo=(0, -5))
s.rel([pfe.bottom(0.5), ieud.top(0.5)], "assoc", "calls back per entity", lo=(70, 5))
s.rel([pf.right(0.9), (ieud.x - 20, pf.y + pf.h * 0.9), (ieud.x - 20, ieud.y + ieud.h * 0.6), ieud.left(0.6)], "realize")
s.rel([pf.bottom(0.15), (pf.bottom(0.15)[0], pstate.y)], "compose", "1..2", lo=(16, 4))
s.rel([pf.bottom(0.58), (pf.bottom(0.58)[0], 520), (wss.x + 60, 520), (wss.x + 60, wss.y)], "compose")
s.rel([(pf.x + pf.w * 0.58, 520), (1115, 520), (1115, wmat.y + 25), (wmat.x, wmat.y + 25)], "compose")
s.rel([pf.bottom(0.9), (pf.bottom(0.9)[0], 520), (walls.x + 80, 520), walls.top(0.5)], "compose")
s.rel([walls.bottom(0.5), wdoor.top(0.5)], "compose", "4", lo=(10, 4))
s.rel([(860, pf.b), (860, 530), (838, 530), (838, resp.y + 25), resp.left(0.35)], "compose")
s.rel([resp.bottom(0.5), cres.top(0.5)], "dep", "responds to", lo=(42, 4))
s.rel([cres_sub.top(0.5), cres.bottom(0.5)], "inherit")
s.rel([pct.top(0.5), (pct.top(0.5)[0], ict.b)], "realize")
s.rel([bct.top(0.25), (bct.top(0.25)[0], ict.b)], "realize")

# waves, and the parts of the playfield that put a wave on it
gen = s.cls(850, 1075, "WaveParamsGenerator", "spawn", methods=[
    "+ Generate(wave, GameStyle, GameMode): WaveParams"], w=370)
wtab = s.cls(850, 1160, "WaveTables", "spawn", "«static»", methods=[
    "+ Get(GameStyle, GameMode): WaveTable"], w=270, note="Classic, Extended, two-player tables")
wparams = s.cls(850, 1290, "WaveParams", "spawn", "«record»", qual="Robotron2084.Waves.Models", fields=[
    "+ WaveNumber, GruntCount, HulkCount, …",
    "+ GruntSpeedFloor, EnforcerFireDelay, …",
    "+ Openings, GruntReserveCount, …"], w=300)

ekinds = s.cls(1240, 1075, "EnemyKinds", "spawn", "«static»", fields=["+ All: IReadOnlyList<EnemyKindRow>"], w=360,
               note="one registry row per enemy kind")
ekrow = s.cls(1240, 1185, "EnemyKindRow", "spawn", "«record»", qual="Robotron2084.Playfield.Models", fields=[
    "+ Kind: EnemyKind", "+ Score: int", "+ LaserHit: Action<PlayField, IEntity, …>",
    "+ Spawn: IWaveSpawner?"], w=360)

iws = s.cls(1245, 1345, "IWaveSpawner", "spawn", "«interface»", qual="…Playfield.Spawning", methods=["+ Spawn(WaveSpawnParams)"],
            w=180, italic=True)
spawners = s.note(1445, 1340, 165, ["Also in Spawning:", "Grunt-, Hulk-, Brain-,", "Electrode-, Spheroid-,",
                                    "Quark-, Tank-, Family-,", "BerzerkRobot-WaveSpawner"], size=10.5)

s.rel([gen.bottom(0.3), (gen.bottom(0.3)[0], wtab.y)], "dep", "reads", lo=(20, 4))
mx = wparams.r + 25
s.rel([(mx, gen.b), (mx, wparams.y + 20), (wparams.r, wparams.y + 20)], "dep", "makes", at=(mx + 6, 1255), anchor="start")
s.rel([ekinds.bottom(0.5), ekrow.top(0.5)], "compose", "*", lo=(10, 4))
s.rel([ekrow.bottom(0.15), (ekrow.bottom(0.15)[0], iws.y)], "assoc", "0..1", lo=(18, 4))
s.rel([spawners.left(0.5), iws.right(0.75)], "realize")

# the game session
session = s.cls(850, 1480, "GameSession", "session", fields=[
    "+ PlayerSlots: IReadOnlyList<PlayerSlot>",
    "+ GameMode: GameMode",
    "+ GameSettings: GameSettings",
    "+ ControlSettings: ControlSettings",
    "+ CurrentIndex: int",
    "+ RobotTaunts: RobotTaunts"], methods=[
    "+ CreateNewGame(GameMode, ...): GameSession",
    "+ GetCurrent(): PlayerSlot",
    "+ SwitchToPlayerWithLives(): bool",
    "+ GetFinalScoresHighestFirst(): FinalScore[]"], w=340)
slot = s.cls(1240, 1480, "PlayerSlot", "session", "«record»", qual="Robotron2084.Session.Models", fields=[
    "+ Number, Wave: int",
    "+ PlayerInputSource: IPlayerInputSource",
    "+ LivesCounter: LivesCounter",
    "+ ScoreBoard: ScoreBoard"], w=340)
pks = s.cls(1240, 1630, "PlayerKilledSpeech", "events", "«IGameEventListener»", qual="Robotron2084.Session.RobotSpeech", note="says a line when a player dies", w=340)
s.rel([session.right(0.12), (slot.x, session.y + session.h * 0.12)], "compose", "1..2", lo=(0, -5))

# =============== links from the screens into Playfield, Waves, Session and Events ===============
s.rel([playing.right(0.38), (430, playing.y + playing.h * 0.38), (430, 1085), (815, 1085), (815, pf.y + 40), (pf.x, pf.y + 40)],
      "assoc", "1 per wave", at=(620, 1080))
s.rel([attract.right(0.5), (815, attract.y + attract.h * 0.5)], "line")
s.rel([playing.right(0.6), (420, playing.y + playing.h * 0.6), (420, 1115), (gen.x, 1115)], "assoc", "next wave", at=(620, 1110))
s.rel([playing.right(0.85), (405, playing.y + playing.h * 0.85), (405, hub.y + 20), (hub.r, hub.y + 20)], "compose", "owns", at=(398, 1100), anchor="end")
s.rel([playing.left(0.3), (38, playing.y + playing.h * 0.3), (38, 1455), (session.x + 30, 1455), (session.x + 30, session.y)],
      "assoc", "plays", at=(44, 1450), anchor="start")

# =============== Column 3: services ===============
s.frame(1650, 95, 750, 520, "Robotron2084.Audio", "audio", "static facades over swappable sinks")
snd = s.cls(1670, 140, "Sound", "audio", "«static»", methods=[
    "+ Initialise(IAudioSink)", "+ Play(SoundSequence)", "+ StopRobotronSounds()"], w=230)
eng = s.cls(1670, 275, "SoundEngine", "audio", methods=[
    "+ Play(SoundSequence, pan)", "+ SendDirect(soundNumber, pan)"], w=230)
isink = s.cls(1670, 385, "IAudioSink", "audio", "«interface»", methods=[
    "+ SendSoundNumber(n, pan)", "+ Tick()", "+ StopAllSounds()"], w=230, italic=True)
sbas = s.cls(1670, 520, "SoundBoardAudioSink", "audio", note="ticks the board, streams PCM", w=230)
isb = s.cls(1940, 385, "ISoundBoard", "audio", "«interface»", methods=[
    "+ SendSoundNumber(n)", "+ Run(maxCycles): int"], w=200, italic=True)
sboard = s.cls(1940, 510, "SoundBoard", "audio", qual="Robotron2084.Audio.Synthesis", note="native sound synthesis", w=200)
sp = s.cls(2170, 140, "Speech", "audio", "«static»", methods=[
    "+ Initialise(ISpeechVoice)", "+ SayBerzerk(...)", "+ SayGorf(GorfLine)"], w=210)
spch = s.cls(2170, 275, "SpeechChannel", "audio", methods=["+ Say(line, ...)", "+ Tick()"], w=210)
ivoice = s.cls(2170, 385, "ISpeechVoice", "audio", "«interface»", methods=[
    "+ Speak(line, pitch, volume)", "+ IsSpeaking(): bool"], w=210, italic=True)
sesv = s.cls(2170, 520, "SoundEffectSpeechVoice", "audio", w=210)

s.rel([snd.bottom(0.5), eng.top(0.5)], "compose")
s.rel([eng.bottom(0.5), isink.top(0.5)], "assoc")
s.rel([sbas.top(0.5), isink.bottom(0.5)], "realize")
s.rel([sbas.right(0.5), (sboard.x, sbas.y + sbas.h * 0.5)], "assoc")
s.rel([sboard.top(0.5), isb.bottom(0.5)], "realize")
s.rel([sp.bottom(0.5), spch.top(0.5)], "compose")
s.rel([spch.bottom(0.5), ivoice.top(0.5)], "assoc")
s.rel([sesv.top(0.5), ivoice.bottom(0.5)], "realize")
s.text(2035, 210, "speech ducks the board:", 10.5, fill="#777", anchor="middle", italic=True)
s.text(2035, 224, "Speech.IsBusy → SoundBoardAudioSink", 10.5, fill="#777", anchor="middle", italic=True)

s.frame(1650, 645, 750, 210, "Robotron2084.Input", "input")
ipis = s.cls(1670, 690, "IPlayerInputSource", "input", "«interface»", methods=["+ Poll(): PlayerInputState"], w=240, italic=True)
dpis = s.cls(1670, 790, "DemoPlayerInputSource", "input", qual="Robotron2084.States.Attract", note="attract demo autopilot", w=220)
bpis = s.cls(1940, 790, "BoundPlayerInputSource", "input", note="keys / pad from ControlSettings", w=230)
ctrl = s.cls(2200, 790, "ControlSettings", "input", note="bindings per player", w=180)
s.rel([(dpis.x + 60, dpis.y), (dpis.x + 60, ipis.b)], "realize")
s.rel([(bpis.x + 40, bpis.y), (bpis.x + 40, 772), (ipis.x + 200, 772), (ipis.x + 200, ipis.b)], "realize")
s.rel([bpis.right(0.5), ctrl.left(0.5)], "assoc", "reads", lo=(0, -5))

s.frame(1650, 885, 750, 255, "Robotron2084.Graphics", "graphics")
spc = s.cls(1670, 935, "SpriteCollision", "graphics", "«IPixelCollision»", w=160)
tset = s.cls(1850, 930, "TextureSet", "graphics", fields=[
    "+ BlitterDraw: BlitterDraw", "+ ArcadeText: ArcadeText", "+ <Kind>AnimationFrameTextures: Texture2D[]"], w=290)
blit = s.cls(2175, 930, "BlitterDraw", "graphics", fields=["+ GamePalette: GamePalette?"], methods=[
    "+ DrawSprite(...)", "+ DrawGlyphCycling(...)"], w=205)
itex = s.cls(1850, 1050, "ITextureSource", "graphics", "«interface»", methods=["+ Load(asset): Texture2D"], w=200, italic=True)
ctex = s.cls(1670, 1050, "ContentTextureSource", "graphics", note="MonoGame content", w=150)
s.rel([tset.right(0.25), (blit.x, tset.y + tset.h * 0.25)], "compose")
s.rel([(1900, tset.b), (1900, itex.y)], "assoc")
s.rel([ctex.right(0.6), (itex.x, ctex.y + ctex.h * 0.6)], "realize")
s.rel([(pct.x + 100, pct.b), (pct.x + 100, 980), (spc.x, 980)], "assoc", "pixel masks", at=(1420, 975))

s.frame(1650, 1165, 750, 130, "Robotron2084.Palette", "graphics")
pan = s.cls(1950, 1215, "PaletteAnimator", "graphics", methods=["+ Update()"], w=160)
pal = s.cls(2200, 1215, "GamePalette", "graphics", w=150)
s.rel([(2270, blit.b), (2270, pal.y)], "assoc")
s.rel([pan.right(0.5), (pal.x, pan.y + pan.h * 0.5)], "assoc", "animates", lo=(0, -6))

s.frame(1650, 1320, 750, 205, "Robotron2084.Persistence", "persist", "AppData files, written atomically")
gss = s.cls(1670, 1365, "GameSettingsStore", "persist", methods=["+ Load(): GameSettings", "+ Save(GameSettings)"], w=225)
css = s.cls(1910, 1365, "ControlSettingsStore", "persist", methods=["+ Load(): ControlSettings", "+ Save(...)"], w=230)
hss = s.cls(2155, 1365, "HighScoreStore", "persist", methods=["+ Load(): HighScoreTable", "+ Save(...)"], w=225)
s.note(1670, 1460, 710, ["All three go through AtomicFile and AppDataPaths; Program.cs shows PersistenceException in a message box."], size=11)

# =============== Bottom: entities ===============
s.frame(30, 1745, 2370, 465, "Robotron2084.Entities", "entities", "everything that moves on the playfield")
E = 265  # vertical offset of this frame's contents

ient = s.cls(760, 1525 + E, "IEntity", "entities", "«interface»", fields=[
    "+ LifeState: EntityLifeState", "+ Position: IntVector2"], methods=[
    "+ Update(GameTime, PlayField)", "+ Draw(SpriteBatch)", "+ GetBounds(): Rectangle"], w=280, italic=True)
eparams = s.cls(50, 1525 + E, "EntityParams", "entities", "«record»", qual="Robotron2084.Entities.Models", fields=[
    "+ TextureSet: TextureSet", "+ GameEvents: IGameEvents", "+ Random: Random", "+ ContactTest: IContactTest"], w=280)

iafs = s.cls(50, 1735 + E, "IAnimationFrameSource", "entities", "«interface»", methods=["+ GetCurrentAnimationFrameTexture()"], w=280, italic=True)
iexp = s.cls(360, 1735 + E, "IExplodable", "entities", "«interface»", methods=["+ GetExplosionAnimationFrameTexture()", "+ GetExplosionBounds()"], w=290, italic=True)
irem = s.cls(680, 1735 + E, "IRemovable", "entities", "«interface»", methods=["+ Kill()"], w=130, italic=True)
ibv = s.cls(840, 1735 + E, "IBrainVictim", "entities", "«interface»", methods=["+ BeginReprogramming()", "+ CreateProg(EntityParams): Prog"], w=250, italic=True)
iwsr = s.cls(1120, 1735 + E, "IWaveStartRobot", "entities", "«interface»", methods=["+ BeginPlay(PlayField)"], w=200, italic=True)

s.rel([iexp.top(0.65), (iexp.top(0.65)[0], ient.b + 50), (ient.x + 30, ient.b + 50), (ient.x + 30, ient.b)], "inherit")
s.rel([iexp.left(0.5), iafs.right(0.5)], "inherit")
s.rel([ibv.top(0.5), (ibv.top(0.5)[0], ient.b + 50), (ient.x + ient.w * 0.7, ient.b + 50), (ient.x + ient.w * 0.7, ient.b)], "inherit")

concrete = s.note(1350, 1525 + E, 600, [
    "Concrete entities and the interfaces they add to IEntity",
    "Grunt, Brain, Tank, BerzerkRobot:  IExplodable, IRemovable, IWaveStartRobot",
    "Enforcer, Gorf, Prog:  IExplodable, IRemovable",
    "Hulk:  IAnimationFrameSource, IWaveStartRobot  (cannot be killed)",
    "Electrode, Spheroid, Quark:  IAnimationFrameSource, IRemovable",
    "Player:  IAnimationFrameSource, IBrainVictim",
    "FamilyMember:  IAnimationFrameSource, IRemovable, IBrainVictim",
    "PlayerLaser, Spark, TankShell:  IAnimationFrameSource, IRemovable",
    "CruiseMissile:  IRemovable",
    "StripEffect (explosions), ScoreBurst, SkullMarker, RescueBonusMarker:",
    "   plain IEntity, drawn effects with no collisions",
    "",
    "Each kind has a list: GruntList, HulkList, … : EntityList<T>",
    "Entities never call each other: they ask PlayField to spawn,",
    "and raise GameEvents. PlayField decides what happens next."], size=11.5, bold_first=True)

ielist = s.cls(1990, 1525 + E, "IEntityList<out T>", "entities", "«interface»", qual="Robotron2084.Entities.Collections", methods=[
    "+ CountAlive(): int", "+ AreAllDead(): bool", "+ PruneDead()", "+ FindNearestAlive(from)",
    "+ GetAliveTouching(IEntity, IContactTest)"], w=380, italic=True)
elist = s.cls(1990, 1720 + E, "EntityList<T>", "entities", "«abstract»", qual="Robotron2084.Entities.Collections",
              methods=["+ Add(T)", "+ GetAlive(): IReadOnlyList<T>"], w=380, italic=True)
lists = s.cls(1990, 1855 + E, "GruntList, HulkList, BrainList, …", "entities", qual="Robotron2084.Entities.Collections",
              note="one per entity kind, held by PlayfieldEntities", w=380)
s.rel([elist.top(0.5), ielist.bottom(0.5)], "realize")
s.rel([lists.top(0.5), elist.bottom(0.5)], "inherit")
s.rel([concrete.left(0.08), (ient.r, concrete.y + concrete.h * 0.08)], "realize", "every entity", lo=(0, -5))

# cross-namespace links (kept few, routed in the gaps)
s.rel([pfe.right(0.45), (1632, pfe.y + pfe.h * 0.45), (1632, 1732), (2180, 1732), ielist.top(0.5)], "compose", "19 lists", at=(1900, 1727))
s.rel([eparams.top(0.5), (eparams.top(0.5)[0], 1470), (450, 1470), (450, igev.y + igev.h * 0.6), (igev.x, igev.y + igev.h * 0.6)],
      "assoc", "raises GameEvents through", at=(200, 1490), anchor="start")

# =============== key ===============
lx, ly = 1650, 1555
s.mid.append(f'<rect x="{lx}" y="{ly}" width="750" height="160" rx="4" fill="#fff" stroke="#bbb"/>')
s.text(lx + 12, ly + 20, "Key", 12, "700")
items = [("inherit", "extends / inherits"), ("realize", "implements"), ("compose", "owns (makes and keeps)"),
         ("assoc", "holds a reference / uses"), ("dep", "calls back, reads or makes")]
for i, (k, t) in enumerate(items):
    col, row = i % 2, i // 2
    x0, y0 = lx + 15 + col * 330, ly + 42 + row * 22
    s.rel([(x0, y0), (x0 + 60, y0)], k)
    s.text(x0 + 72, y0 + 4, t, 11.5)
s.text(lx + 15, ly + 120, "Each frame is a C# namespace. A grey line above a class name gives the namespace it is in,", 11.5)
s.text(lx + 15, ly + 136, "for example Robotron2084.Waves.Models. With no grey line, the class is in the frame's namespace.", 11.5)
s.text(lx + 15, ly + 152, "«IGameState» under a name means the class implements that interface.", 11.5)

open(OUT, "w", encoding="utf-8").write(s.render())
print("wrote", OUT)
