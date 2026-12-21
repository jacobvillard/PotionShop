# Development guide

## Working with AI

Open the repository root as the workspace. Edit [AGENTS.md](../AGENTS.md) when a project-wide instruction changes. Keep the longer explanations in the gameplay and development guides so each task can load only the relevant sections.

| Assistant | How it gets project context |
| --- | --- |
| Codex | Reads the root `AGENTS.md`. [Codex documentation](https://developers.openai.com/codex/guides/agents-md) |
| Claude Code | [CLAUDE.md](../CLAUDE.md) imports `AGENTS.md`, including on setups that only load Claude instructions. Use `/memory` to inspect the loaded files. [Claude Code documentation](https://code.claude.com/docs/en/memory) |
| Google Antigravity | Reads the root `AGENTS.md` as workspace instructions. Check workspace rules in Customizations if using the App or IDE. [Antigravity documentation](https://antigravity.google/docs/rules) |

Give the assistant the player outcome, the scene or prefab if you know it, and the condition that proves the change works. For example, “In the shop scene, make an oven skill-check success reduce the remaining time. Verify the timer changes and the tray still returns at the end.” Ask it to identify the component that owns the state, the Inspector wiring it relies on and the check it performed. For a design-only task, state the proposed behaviour and where it should be documented.

If you switch assistants mid-task, share the goal, relevant scene or prefab, current diff and last verified result. Keep durable design decisions in the repository and include any questions that still affect the implementation. For a review on GitHub, include player-facing changes, serialized asset changes and verification in the PR description.

## Add or change a recipe

1. Edit the shared `PotionRecipeBook` asset in the Inspector. Set the recipe name, prefab and exact liquid, petal, essence or other ingredient requirements.
2. Trace each ingredient to a configured source in the shop and check the cauldron can hold the required amounts. A boiled recipe needs base liquid to start boiling. The matcher checks the final state, so order-specific mechanics need their own runtime rule.
3. In `PotiondexGraph`, add or update the matching node. Its recipe name joins to the recipe book. Its node ID joins to prerequisites, which use node IDs. A display label may differ from the recipe name. Keep saved recipe names compatible or migrate existing progress if renaming them.
4. Check that the formula appears when its prerequisite recipes are brewed. Test an exact brew and a near miss. Run `ShopContentTests`.
5. Add a row to `PotionCatalog` with the colours, particles, movement and effect, and a shader in `Assets/Shaders/Potions`. Each shader only defines `PotionPattern`, and `PotionCore.hlsl` does the rest. Then run **Tools > Potion Shop > Rebuild Potion Prefabs**. The rebuild updates prefabs in place and keeps their GUIDs, but it overwrites particles, legs and material colours, so make those changes in the catalog or `PotionContentBuilder`. A new drinkable effect needs a `PotionEffect` value and its behaviour in `PlayerEffects`.

## Find a station's wiring

1. Open `Assets/Scenes/Scene.unity` and select the station or its prefab instance. Inspect serialized fields, then open the source prefab where applicable. Compare instance overrides before changing the prefab for every caller.
2. Trace the player action or trigger to its owning script. For a GUID from a serialized `m_Script` reference, search the tracked script metadata with `git grep -l "<guid>" -- "Assets/*.cs.meta"`. For a known asset GUID, search its uses in `*.unity`, `*.prefab` and `*.asset`.
3. For a held Rigidbody or station lock, check both the normal release and an interrupted route. Include pickup/drop, collider and Rigidbody restoration, trigger exit and cancellation as applicable.
4. Use Unity to edit serialized objects. Commit their metadata alongside additions and moves. Review the diff for scene overrides and accidental changes to unrelated objects.

## Play tests and logs

Every play session writes a log, in the Editor and in builds. In the Editor the files are in `PlaytestLogs` beside `Assets`, and git ignores them. In a build they are in `PlaytestLogs` under `Application.persistentDataPath`. Each has a time line of what the player did and a summary: how long brews took, quiet stretches, unused stations, frame rate and errors. The newest 40 are kept. To log something new, call `PlaytestLog.Event(kind, detail)`.

**Tools > Potion Shop** has the automated play tests:

| Item | What it does |
| --- | --- |
| Run Automated Playtest (whole game) | Plays a new game through the real stations, customers and portal, at eight times speed |
| Run Automated Playtest (first 30 minutes) | The same, for the opening |
| Run Automated Playtest (worlds only) | Visits every world twice with every formula open |
| Check Station Circles And Menus | Aims at every circle, presses the real keys, opens the journal and enchantments, plays Bones with the ghosts, and saves pictures in `PlaytestLogs/Screens` |
| Check The Ending | Starts from a shop with every formula brewed and plays the cupboard, the last visits, the study, the notes, Liquid Fate, a destiny and the credits with the real keys |
| Record Station Clips | Films the lesson clips again |
| Open Playtest Logs | Opens the folder |

They start from an empty save, then put yours back when Play Mode stops. Until then it is in `Library/PlaytestSaveBackup.json`. The automated player moves straight between stations in the shop and calls them directly, so it cannot tell you whether something is hard to aim at, hard to find or dull. Have a person check those.

Play Mode keeps static values between sessions in this project. Reset them when a session starts.

## Verify changes

| Change | Check in Unity |
| --- | --- |
| Menu, pause or settings | Open Settings in MainMenu and change a setting. Enter the shop, open the matching pause tab and check that it shows the saved value. For Audio, move each slider independently and check its percentage, fill and handle at both ends. Check resume, cursor lock, a rebind and return to MainMenu. Quit Game stops Play Mode in the Editor and exits a standalone build. |
| Recipe or progression | Start in Scene and use Health as the smoke test. Gather 1 water, 1 honey and 2 dried rose petals, boil the mixture and use the staff on the cauldron. Expect the Health prefab to spawn and the cauldron to disappear. Check K for Health and newly available formulas. As a negative case, omit a petal and confirm the staff leaves the cauldron. Use a clean test profile when checking first-time reveals. |
| Oven or another station | Verify attach, processing, finish and retrieval. For the oven, check tray orientation, the popup and both skill-check outcomes. For the sink and essence extractor, check the lock while active and release afterwards. |
| Mortar | Stage three rose petals in Scene. Leave before the last hit and check that the ingredients return to the pad. Finish a grind while watching and check that a single bowl can be collected. Repeat and press Escape during the transfer. Check immediate movement, return for the bowl and drop it into the cauldron. Expect one `ingredient:rose:dust` dose. Check that staging is blocked during the transfer and until collection. |
| Customers, potions or enchantments | Run `ShopContentTests`. In Play Mode, read the will, wait for a customer, offer a wrong potion and then the right one. Check the renown and the rack, take an ingredient, and start a new game to check that it all resets. Run the automated play test after changing a recipe, a gift, a requirement or a station. |
| Formula text | Open Unity's Test Runner, select EditMode and run [PotionRecipeBookTests](../Assets/Tests/Editor/PotionRecipeBookTests.cs). These cover ingredient formatting and missing or empty formula data. Use the shop smoke test for matching and discovery. |

With a locally installed Unity CLI, run `unity status` from the repository to check whether the intended Editor is connected. Use the Editor Console and Test Runner for compilation and tests. Record the scene, steps and observed result for Play Mode checks. Saved Potiondex progress, settings and prop transforms can affect repeat runs.
