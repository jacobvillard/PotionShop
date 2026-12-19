# Potion Shop repository instructions

- Read [README.md](README.md) for setup and scene entry points. Read the relevant sections of [Docs/Gameplay.md](Docs/Gameplay.md) and [Docs/Development.md](Docs/Development.md) before modifying a system.
- Start with tracked files under Assets/Scripts, Assets/Scenes, Assets/Prefab and Assets/Resources. ProjectSettings and Packages define the editor, build, input and package setup. Use git ls-files and git grep if ripgrep is unavailable.
- MainMenu.unity launches Scene.unity. Identify the actual scene or prefab instance before changing behaviour. Resolve script references through the .cs.meta GUID, and inspect prefab overrides, layers, triggers and Inspector assignments as needed.
- Preserve Unity .meta files and GUIDs. For serialized field renames, preserve existing Inspector data with FormerlySerializedAs where appropriate. Treat recipe names, ingredient IDs, enum ordinals and Potiondex prerequisite IDs as compatibility-sensitive.
- Recipe data lives in Assets/Resources/PotionRecipeBook.asset. Formula availability lives in PotiondexGraph. Progress lives in PotiondexProgress. Enchantments only speed up or automate stations and never open formulas. Check all of these when changing discovery, and trace the actual ingredient producer and potion output prefab.
- Keep existing user edits. Keep generated Unity caches and IDE files out of changes. For scene/prefab edits, prefer the Unity Editor or connected Unity CLI and review the serialization diff.
- Validate the entry point affected by the change and report what actually ran. Update the relevant guide when wiring, gameplay flow or project conventions change.
