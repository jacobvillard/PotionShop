# Gameplay systems

## Scenes and runtime entry points

| Scene | Role | Wiring to inspect |
| --- | --- | --- |
| [MainMenu](../Assets/Scenes/MainMenu.unity) | First enabled build scene | [MainMenuActions](../Assets/Scripts/MainMenuActions.cs) targets scene name `Scene`. It supports additive preloading and a normal load path. Other MainMenu scripts own intro, cursor, music and credits. |
| [Scene](../Assets/Scenes/Scene.unity) | Shop and main gameplay iteration scene | Player rig, stations, pause UI, audio and `Canvas/RootCodex`. Props may be nested prefab instances with overrides. |
| [SampleScene](../Assets/Scenes/SampleScene.unity) | Additional enabled build scene | Use `Scene` for shop checks. Third-party demo scenes and `Assets/_Recovery` are separate from the menu-to-shop flow. |

## Player and stations

| System | What owns the behaviour | What to inspect in Unity |
| --- | --- | --- |
| Movement and interaction | [PlayerController](../Assets/Scripts/PlayerController.cs) handles movement and look. [PlayerInteraction](../Assets/Scripts/Interaction/PlayerInteraction.cs) routes interaction/use, manages held Rigidbody physics and returns eligible displaced props. The capability interfaces are [IInteractable](../Assets/Scripts/Interaction/IInteractable.cs), [IUseable](../Assets/Scripts/Interaction/IUseable.cs) and [IStaffable](../Assets/Scripts/Interaction/IStaffable.cs). | Player camera, interaction layers, child colliders and parent components, [InteractionCrosshair](../Assets/Scripts/Interaction/InteractionCrosshair.cs). |
| Ingredient supply | [RegenCupboard](../Assets/Scripts/RegenCupboard.cs) spawns props. [IngredientJar](../Assets/Scripts/POTIONS/IngredientJar.cs) represents jar contents. [PlantPetal](../Assets/Scripts/POTIONS/PlantPetal.cs) produces petals, which carry type and processing state in [Petal](../Assets/Scripts/POTIONS/Petal.cs). | Spawn lists and positions, HoneyJar and MilkJar in `Assets/Prefab`, harvested prefabs in `Assets/Prefab/Petals`. |
| Water and liquid | [Sink](../Assets/Scripts/POTIONS/Sink.cs) owns the vessel lock. [SinkTap](../Assets/Scripts/POTIONS/SinkTap.cs) drives filling through the sink. [DripDispenser](../Assets/Scripts/POTIONS/DripDispenser.cs) and [DripJarSlot](../Assets/Scripts/POTIONS/DripJarSlot.cs) provide the jar-to-cauldron liquid path. | Lock points, triggers, tap/stream references and the cauldron's per-liquid capacities. Check that station and vessel agree on who owns the lock. |
| Petal processing | [PetalDryingBox](../Assets/Scripts/POTIONS/PetalDryingBox.cs) advances drying. [Tray](../Assets/Scripts/POTIONS/Tray.cs) holds cookable items while upright. [TempOven](../Assets/Scripts/TempOven.cs) accepts the tray, runs cooking and returns it. [SkillCheck](../Assets/Scripts/SkillCheck.cs) reports the timing result to the oven, which adjusts the remaining time. | Drying trigger, tray orientation and item colliders, oven tray slot and door transforms, skill-check UI and timer popup references. |
| Essence extraction | [EssenceExtractor](../Assets/Scripts/POTIONS/EssenceExtractor.cs) coordinates the jar, [EssenceCauldronSlot](../Assets/Scripts/POTIONS/EssenceCauldronSlot.cs) and [EssenceNeedleController](../Assets/Scripts/POTIONS/EssenceNeedleController.cs). [Cauldron](../Assets/Scripts/POTIONS/Cauldron.cs) stores honey and milk essence as counted ingredient IDs. | Extractor and slot references, target angle and acceptance range, cauldron lock point, effects and rune display. |
| Brewing | [IngredientDetector](../Assets/Scripts/POTIONS/IngredientDetector.cs) shows contents on the chalkboard. [CauldronIngredientDeposit](../Assets/Scripts/POTIONS/CauldronIngredientDeposit.cs) records and consumes accepted solid ingredients. [TripodCookBox](../Assets/Scripts/POTIONS/TripodCookBox.cs) controls boiling while the cauldron stays in range. [Staff](../Assets/Scripts/Interaction/Staff.cs) dispatches the staff hit. | [Caldron.prefab](../Assets/Prefab/Caldron.prefab), [Tripod.prefab](../Assets/Prefab/Tripod.prefab), triggers, staff hit layers, and any cauldron recipe book override. |
| Pause, audio and saves | [PauseMenu](../Assets/Scripts/PauseMenu.cs) pauses the shop, returns to the title screen and persists Rigidbody transforms. [SettingsMenu](../Assets/Scripts/SettingsMenu.cs) wires Audio, Controls and Graphics in both scenes. [SettingsManager](../Assets/Scripts/SettingsManager.cs) applies and saves changes immediately. [AudioManager](../Assets/Scripts/Audio/AudioManager.cs) handles gameplay mixer routing. | Inspect `Canvas/RootPause` in Scene and the Settings Overlay under the title canvas in MainMenu. Both menus use [DefaultSettings.json](../Assets/Resources/DefaultSettings.json) and the same local settings file. Defaults include E to interact and left-click to use. |

### Journal and enchantments

Press **J** to open the Journal. Its Story tab records Alderwick's will the first time you read it and lets you reread it. Its Equipment tab explains the sink, drying box, mortar, oven, essence extractor, liquid dispenser and brewing equipment.

Press **L** to open Enchantments. The starter enchantments are free and permanent within a save. The mortar needs two fewer smashes per batch, with a minimum of one. The oven takes 25% less time at normal heat. The Journal and enchantments are saved alongside Potiondex progress and reset when starting a new game. Press the same shortcut, Escape or Close to return to the shop.

### Uncle's note

Alderwick's will floats above the counter facing the shop entrance in `Scene`. Look at it and press Interact (E by default) to read it in a screen overlay. Press Interact again to close the will and drop it flat in front of you. Continue restores the dropped letter and its Journal entry. If the letter falls below the shop, it returns to the counter with physics active. Starting a new game resets it to its first hover. Edit the message, font, and parchment texture on [UncleNote](../Assets/Scripts/Interaction/UncleNote.cs). The scene transform sets its resting pose on the counter.

### Mortar station

In the shop, look at the placeholder mortar on Workbench (1) and press Interact (E by default). [MortarStation](../Assets/Scripts/POTIONS/MortarStation.cs) uses its Top Down View Point child to position the gameplay camera. It frees the cursor, hides the crosshair and suspends player controls while the world keeps running. Escape or Interact restores the player view and controls. A separate Escape press opens the pause menu.

Use normal pickup and drop to place ingredients on the staging pad at the top left of the station view. The pad accepts up to three petals of the same flower or one compatible solid ingredient. In the station view, left-click and drag each ingredient into the mortar. An invalid drop returns that ingredient to the pad. Once the mortar is loaded, draw circles anywhere in the game view without clicking. The pestle lifts and smashes automatically after you sustain enough spin speed. Keep circling to continue.

Before the final valid hit, Escape or Interact clears the fragments and returns the original ingredients to the pad. The final hit commits and consumes the batch. A receiving bowl phases in, and the dust lifts out of the mortar, arcs across the table and settles in the bowl. Escape or Interact restores player control immediately during the transfer. The transfer continues in the shop, and if you stay to watch, control returns automatically when the dust lands.

Look at the finished bowl and press Interact to pick it up. Drop it into the cauldron ingredient opening to deposit one dose. Three rose petals produce one dose of Rose Dust (`ingredient:rose:dust`). The station accepts another batch once you collect the finished bowl.

In Edit Mode, the `Ingredient Staging Pad` child of `Mortar Station (Placeholder)` defines the drop area and ingredient layout. Under Crushing, tune Minimum Grind Speed, Grind Time Per Smash and Required Hit Count. The Pestle Pivot is authored at the bottom of the stroke, with its local X axis as the smash hinge. Circular grinding rotates the pestle around a fixed world Y axis through its contact point. Pestle Spin Speed and Pestle Spin Acceleration control the animation.

- **Fragment Stages** sets the count and size per hit before the final hit. Element 0 is the first hit. If there are extra hits, they reuse the last entry. Solid Fragment Size Multiplier adjusts the size for non-petal ingredients.
- **Receiving Bowl** uses the Deposit Point at the base of the bowl and the Receiving Bowl Model prefab's Mesh Renderer. The station uses its mesh, materials and authored rotation. Settled Powder Height and Scale control how full the finished bowl looks.
- **Flying Dust** controls grain count, grain size, transfer duration and arc height. Dust Stream Radius controls the width of the soft ribbon and the spread of loose grains around it. Assign a material with GPU instancing enabled so the grain shader variant is included in player builds.

## From ingredients to discovery

1. Fill a cauldron and add the required solids. Petal type and state produce an ingredient ID. Essences such as `essence_honey` are counted ingredients.
2. Boil on the tripod when the recipe requires it. The tripod finishes the boil after its configured duration and cancels an active boil when the cauldron leaves. `BeginBoiling` requires a positive amount of base liquid.
3. Use the staff on the cauldron. `PotionRecipeBook` matches the boiled flag, liquid amounts and ingredient counts. The first exact match with an output prefab wins. On a match the cauldron spawns the potion, marks the recipe brewed and destroys itself. A miss leaves the cauldron in place.
4. Open the Potiondex with K. When the shop loads, [PauseMenu](../Assets/Scripts/PauseMenu.cs) starts [PotiondexController](../Assets/Scripts/POTIONS/PotiondexController.cs) in the shop scene, where it builds the map from `RootCodex/DraggableArea`. [PotiondexSettings](../Assets/Scripts/POTIONS/PotiondexSettings.cs) supplies Inspector layout and test controls. `BuildData` binds node IDs and prerequisite node IDs to recipe names. Health starts available, brewing Health makes Speed available, and brewing Speed opens the first Transformation formula.

### Potion display

The six back-wall cupboards follow the Potiondex category order from left to right. Each category progresses from the lowest tier upward. Health starts at the bottom left. Each tier is assigned to one recipe and fits eight copies, four across and two deep.

Hold a brewed potion to see a pulsing outline around its assigned shelf tier. Move the bottle into the outline to snap it into the next free spot automatically. You can also aim inside the outline and press Interact to place it. Bottles fill the rear row first and stay locked until you interact with a bottle directly. A retrieved bottle must clear the shelf before it can snap back in. If a front bottle blocks a rear one, take the front one first. A full tier has no placement highlight.

In the Scene hierarchy, expand `Potion Display Slots` to find the category and recipe tiers. Select a tier or category with Gizmos enabled to see numbered bottle positions. [PotionShelf](../Assets/Scripts/POTIONS/PotionShelf.cs) matches the recipe name stamped onto the bottle when it is brewed.

### Sources of truth

For the first demo, Speed uses one part water, one part liquid milk, one milk essence and one dose of pink daisy dust. Antidote uses one part water, one part liquid milk and two oven-cooked white daisy petals. Both require boiling and are unlocked by brewing Health.

| Data | Where it lives |
| --- | --- |
| Formula and output prefab | [PotionRecipeBook.asset](../Assets/Resources/PotionRecipeBook.asset), loaded through Resources by default. Health uses its own prefab. Other entries currently share an output prefab. |
| Formula availability | `PotiondexController.BuildData` defines 42 nodes across Restoration, Movement, Transformation, Perception, Elemental & Arcane, and Mischief & Utility. Formula visibility and cauldron matching are independent. |
| Brewed recipes and shown reveals | [PotiondexProgress](../Assets/Scripts/POTIONS/PotiondexProgress.cs) uses PlayerPrefs keys `Potiondex.Brewed` and `Potiondex.Revealed`, keyed by recipe name. |
| Local settings and Rigidbody transforms | `settings.json` and `rigidbodies.save` under `Application.persistentDataPath`, managed by SettingsManager and PauseMenu respectively. Treat these as separate from Potiondex progress. |

## Design direction and implementation gaps

The intended loop is a cosy shop built around collecting and brewing, with shelf stocking and Potiondex completion as goals. Customers and narrative are planned supporting systems. Liquid Destiny and its endings and the ghost board game are design direction.

A formula in the asset establishes its matching data. To establish that it is playable, trace every ingredient to a shop source and test the finished brew. For example, Regeneration references `ingredient:silverleaf:dust`, and the current brewing pipeline has petal and essence producers. Phase Walk requires boiling with zero base liquid in its formula, while the current cauldron requires base liquid to start boiling. Treat these as integration gaps when expanding recipes.
