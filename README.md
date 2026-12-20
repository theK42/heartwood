# Heartwood

Shared framework code for Kelson's Unity prototypes, split into a core package and
optional modules. Each package lives in its own subfolder of this repo.

| Package | Folder | Contents |
| --- | --- | --- |
| `com.thek42.heartwood` | `Core/` | Async-first `Core` utilities, the `View`/`Screen` UI system, the `ICrashReporter` hook. |
| `com.thek42.heartwood.playfab` | `PlayFab/` | PlayFab-backed `ServerAPI` and the editor account switcher. Needs the PlayFab Unity SDK (asmdef `PlayFab`). |
| `com.thek42.heartwood.firebase` | `Firebase/` | `FirebaseCrashReporter` (Crashlytics). Needs the Firebase Unity SDK (`Firebase.App.dll`, `Firebase.Crashlytics.dll`). |

Core has no dependency on PlayFab or Firebase; install only the modules a project uses.
The modules require the core package.

## Starting a new project

Add just the core package (below), then open **Heartwood → New Project Setup**. The wizard
lets you opt in to PlayFab and/or Firebase and generates a starter `Game` class. For each
SDK it detects whether the SDK is in the project and, if not, links to the official download
and offers an **Import .unitypackage…** button (the PlayFab legacy SDK and the Firebase Unity
SDK are both `.unitypackage`-only). Once an SDK is present, **Apply**:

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

### Headless setup

The same setup (`ProjectSetup` in `Core/Editor`) runs without the window. With the Unity CLI,
in a project that has `com.unity.pipeline` (which `unity projects create` adds):

```
unity run <project> --command heartwood.setup -- --game <Name> --git_hooks
unity command heartwood setup --game <Name> --git_hooks     # against an open Editor
```

Other flags: `--no_game`, `--playfab_title_id <id>`, `--firebase`. `--game` defaults to the
Product Name. Without the pipeline package, use `-executeMethod` instead:

```
Unity -batchmode -quit -projectPath <project> -executeMethod Heartwood.ProjectSetup.RunFromCommandLine -heartwoodGame <Name> -heartwoodGitHooks
```

(`-heartwoodNoGame`, `-heartwoodPlayFab <TitleId>`, `-heartwoodFirebase`.) Both refuse to run,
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
