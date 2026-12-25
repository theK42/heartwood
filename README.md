# Heartwood

Shared framework code for Kelson's Unity prototypes, split into a core package and
optional modules. Each package lives in its own subfolder of this repo.

| Package | Folder | Contents |
| --- | --- | --- |
| `com.thek42.heartwood` | `Core/` | Async-first `Core` utilities, the `View`/`Screen` UI system, the `ICrashReporter` hook. |
| `com.thek42.heartwood.graphics` | `Graphics/` | Shaders for 3D models in the world and in UI, in place of URP Lit, with camera lighting, masks and a variant budget. Needs URP. See [Graphics/README.md](Graphics/README.md). |
| `com.thek42.heartwood.playfab` | `PlayFab/` | PlayFab-backed `ServerAPI` and the editor account switcher. Needs the PlayFab Unity SDK (asmdef `PlayFab`). |
| `com.thek42.heartwood.firebase` | `Firebase/` | `FirebaseCrashReporter` (Crashlytics). Needs the Firebase Unity SDK (`Firebase.App.dll`, `Firebase.Crashlytics.dll`). |

Core has no dependency on URP, PlayFab or Firebase; install only the modules a project uses.
The modules require the core package.

## Starting a new project

Add just the core package (below), then open **Heartwood → New Project Setup**. The wizard
lets you opt in to PlayFab and/or Firebase and generates a starter `Game` class. For each
SDK it detects whether the SDK is in the project and, if not, links to the official download
and offers an **Import .unitypackage…** button (the PlayFab legacy SDK and the Firebase Unity
SDK are both `.unitypackage`-only). Once an SDK is present, **Apply**:

- adds the graphics module, if the project uses URP (untick it to go without),
- adds the matching Heartwood module to `manifest.json` (its location is derived from your
  core entry, so it works for both git and `file:` references),
- writes your PlayFab Title ID into `PlayFabSharedSettings`,
- writes `Assets/Source/<Name>/<Name>.asmdef` and `Game.cs` (registering the crash reporter
  and logging in to PlayFab as selected). Existing files are never overwritten.

- imports TextMesh Pro's Essential Resources if the project lacks them (Heartwood also does
  this when the Editor loads an older project),
- installs the git pre-commit hook (see **Install Git Hooks** below), if the project is a
  git repository.

Firebase's `google-services.json` / `GoogleService-Info.plist` can be copied in from the
wizard too. The PlayFab SDK to use is the legacy one (`PlayFabClientAPI`), not the newer
GDK-based `microsoft.playfab.sdk` package.

### The error popup

Unhandled exceptions show `GenericModal`. It works with no setup, using a default prefab
from the package. A prefab addressed `GenericModal.prefab` replaces it; **Heartwood → Create
Modal Override** (or `unity command heartwood create_modal_override`) makes one, as a variant
of the default in `Assets/Prefabs`. Heartwood also adds an `EventSystem` when no loaded scene
has one.

### Cheat menu

A cheat menu for development: a grid of buttons, with submenus, search and pickers, over everything
including error popups. It is compiled only when **`HEARTWOOD_CHEATS`** is defined (Player Settings >
Scripting Define Symbols, per platform), independent of `DEBUG`. Without it the `Heartwood.Cheats`
assemblies are not built, so none of the code or UI ships.

Register cheats from an assembly of your own with `defineConstraints: ["HEARTWOOD_CHEATS"]`, so the
cheats themselves are left out of builds too. The builder runs each time the menu opens or refreshes,
so context-dependent cheats are plain `if`s and labels computed inline stay current:

```csharp
[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSplashScreen)]
private static void Register() => CheatSystem.Add(menu =>
{
    menu.Category("Player", player =>
    {
        player.Cheat("Heal", () => Player.Heal());
        player.Cheat("Kill", Red, () => Player.Kill(), keepOpen: true);
        player.Toggle("God mode", () => Player.God, on => Player.God = on);   // "God mode: On", green/red
        player.Choose("Level", levels, level => Game.Load(level));            // opens a list
        if (Battle.Active) player.Cheat("Win battle", Battle.Win);            // only in battles
        player.Custom("Give item...", OpenGivePicker, args => Give(args[0], int.Parse(args[1])), "item count");
    });
});
CheatSystem.AddInfo(() => $"Player {Account.Id}, {Server.Name}");           // text area at the bottom
```

A cheat closes the menu once it has acted; `keepOpen: true` leaves it open (toggles do by default), and
backing out of a list never closes it. A `Custom` cheat opens a screen of its own on
`ScreenManager.Overlay` and calls `CheatSystem.Acted()` when it does something; its `run` delegate is
the same job without UI, for the CLI.

Opening it: a button in game code (`CheatAccess.Available` / `CheatAccess.Open()`, which compile with or
without the flag), the **Cheats** button in the Editor's main toolbar (Play mode; shown automatically
the first time, otherwise right-click the toolbar), and turning a device face down for 0.5 s.

CLI/MCP, with the Editor or a desktop development player (anything `com.unity.pipeline` serves; it has no
server on Android or iOS):

```
unity command heartwood.cheats list
unity command heartwood.cheats run --path "Player/God mode" --value on     # omit value to flip
unity command heartwood.cheats open --path Player      # or --search heal
unity command heartwood.cheats state
unity command heartwood.cheats close
```

Everything works without the menu open. The default UI is built in code; **Heartwood > Create Cheat Menu
Override** (or `heartwood create_cheat_menu_override`) saves it as prefabs in `Assets/Prefabs`, addressed
`CheatMenu.prefab` and `CheatPicker.prefab`, to restyle.

UI layers: `ScreenManager.Instance` is the game's stack; `ScreenManager.Overlay` is a second stack on a
canvas above it, used for cheats and error popups. Within each, order is by recency. Screens close
themselves with `Close()`, wherever they are in their stack.

### Headless setup

The same setup (`ProjectSetup` in `Core/Editor`) runs without the window. With the Unity CLI,
in a project that has `com.unity.pipeline` (which `unity projects create` adds):

```
unity run <project> --command heartwood.setup -- --game <Name> --git_hooks
unity command heartwood setup --game <Name> --git_hooks     # against an open Editor
```

Other flags: `--no_game`, `--no_graphics`, `--playfab_title_id <id>`, `--firebase`. `--game` defaults to the
Product Name. Without the pipeline package, use `-executeMethod` instead:

```
Unity -batchmode -quit -projectPath <project> -executeMethod Heartwood.ProjectSetup.RunFromCommandLine -heartwoodGame <Name> -heartwoodGitHooks
```

(`-heartwoodNoGame`, `-heartwoodNoGraphics`, `-heartwoodPlayFab <TitleId>`, `-heartwoodFirebase`.) Both refuse to run,
with an error and nothing changed, if a selected step is blocked (SDK missing, not a git
repo, bad name). The SDK imports themselves still need the wizard or a manual import.

### Claude Code skill

`Skills/new-unity-project/` is a [Claude Code](https://claude.com/claude-code) skill that does
the whole new-project routine: creates the project with the Unity CLI, adds Heartwood pinned
to the latest pushed commit, runs the headless setup above, checks it compiles, and makes the
initial git commit. It isn't a Unity package; it just lives here so it stays in step with
`ProjectSetup`.

To install it as a user-level skill (available in every Claude Code session, desktop app or
CLI), link it into `~/.claude/skills` so pulling this repo keeps it current. On Windows, from
a Command Prompt (a directory junction needs no admin rights):

```
mkdir %USERPROFILE%\.claude\skills
mklink /J %USERPROFILE%\.claude\skills\new-unity-project %USERPROFILE%\Documents\Heartwood\Skills\new-unity-project
```

On macOS/Linux:

```
mkdir -p ~/.claude/skills
ln -s ~/Documents/Heartwood/Skills/new-unity-project ~/.claude/skills/new-unity-project
```

(Or copy the folder there instead, and re-copy after updates.) New sessions pick it up; ask
for a new Unity project or run `/new-unity-project <Name>`. It needs the Unity
CLI (`unity`; on Windows, `$env:UNITY_CLI_CHANNEL='beta'; irm https://public-cdn.cloud.unity3d.com/hub/prod/cli/install.ps1 | iex`
in PowerShell) and git with SSH access to this repo.

## Consuming these packages

Add the packages to the consuming project's `Packages/manifest.json`. Because UPM git
URLs support subfolders, each package is referenced with `?path=`:

```json
"com.thek42.heartwood": "git@github.com:theK42/heartwood.git?path=/Core#<sha>",
"com.thek42.heartwood.playfab": "git@github.com:theK42/heartwood.git?path=/PlayFab#<sha>"
```

For live editing, point them at a sibling checkout of this repo instead (Unity reads the
folders directly, so edits show up immediately with no publish step):

```json
"com.thek42.heartwood": "file:../../Heartwood/Core",
"com.thek42.heartwood.playfab": "file:../../Heartwood/PlayFab"
```

The core package adds an Editor menu, **Heartwood → Package Source**, that toggles every
installed Heartwood package between the two: **Use Local Copy** expects the checkout at
`../Heartwood` next to the project, and **Use Git Package (pin current commit)** pins to that
checkout's `HEAD` after checking it's clean and pushed. **Install Git Hooks** writes
`.githooks/pre-commit` into the project (if it isn't already there) and sets
`core.hooksPath`, so the `file:` form can't be committed by accident.

### Registering optional pieces

Core doesn't know about the modules; the game registers what it uses from a
`[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSplashScreen)]` method:

```csharp
Core.RegisterGame(() => new Game());
Core.RegisterCrashReporter(() => new FirebaseCrashReporter()); // optional
```

The game's own asmdef references `Heartwood`, plus `Heartwood.PlayFab` / `Heartwood.Firebase`
for the modules it installs.

## Third-party notes

- PlayFab and Firebase SDKs are not installed by these packages. Each module's asmdef
  references them by assembly name, so the project just needs them present.

## Layout of each package

- `Runtime/` — the runtime assembly (`Heartwood`, `Heartwood.PlayFab`, `Heartwood.Firebase`).
- `Editor/` — editor-only assemblies (`Heartwood.Editor`, `Heartwood.PlayFab.Editor`).
