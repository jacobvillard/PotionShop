# Potion Shop

Potion Shop is a first-person cosy alchemy game. The design centres on gathering and processing ingredients, brewing potions, stocking the shop and completing the Potiondex. The current Unity project has the brewing and discovery systems described in the [gameplay guide](Docs/Gameplay.md).

## Open the project

1. Add this repository folder to Unity Hub. Install the editor version listed in [ProjectVersion.txt](ProjectSettings/ProjectVersion.txt). The current version is 6000.6.0f1.
2. Let Unity restore packages from [Packages/manifest.json](Packages/manifest.json). The project uses URP, the Input System, uGUI and TextMeshPro.
3. Open [MainMenu.unity](Assets/Scenes/MainMenu.unity) and press Play for the menu-to-shop flow. Open [Scene.unity](Assets/Scenes/Scene.unity) directly to iterate on gameplay. The build scene list is in [EditorBuildSettings.asset](ProjectSettings/EditorBuildSettings.asset).

## Where to start

| I want to… | Start here |
| --- | --- |
| Find a gameplay system, scene object or prefab | [Gameplay guide](Docs/Gameplay.md) |
| Add a recipe, debug a station or test a change | [Development guide](Docs/Development.md) |
| Work with Codex, Claude Code or Antigravity | [AI workflow](Docs/Development.md#working-with-ai) |
| Find asset credits | [Third-party credits](Assets/Credits/THIRD_PARTY_CREDITS.md) |
