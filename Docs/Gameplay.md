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
| Pause, audio and saves | [PauseMenu](../Assets/Scripts/PauseMenu.cs) owns the pause and settings UI and Rigidbody transform persistence. [SettingsManager](../Assets/Scripts/SettingsManager.cs) loads controls/audio/display settings. [AudioManager](../Assets/Scripts/Audio/AudioManager.cs) and other scripts in `Assets/Scripts/Audio` cover audio routing and cues. | Scene PauseMenu and AudioManager references, mixer groups and [DefaultSettings.json](../Assets/Resources/DefaultSettings.json). Defaults include E to interact and left-click to use. |

### Mortar station

In the shop, look at the placeholder mortar on Workbench (1) and press Interact (E by default). [MortarStation](../Assets/Scripts/POTIONS/MortarStation.cs) uses its Top Down View Point child to position the gameplay camera. It frees the cursor, hides the crosshair and suspends player controls while the world keeps running. Escape or Interact restores the player view and controls. A separate Escape press opens the pause menu.

Use normal pickup and drop to place ingredients on the staging pad at the top left of the station view. The pad accepts up to three petals of the same flower or one compatible solid ingredient. In the station view, left-click and drag each ingredient into the mortar. An invalid drop returns that ingredient to the pad. Hold the left mouse button over the loaded mortar and pull down to swing the pestle. Push up to lift it before the next swing.

Before the final valid hit, Escape or Interact clears the fragments and returns the original ingredients to the pad. The final hit commits and consumes the batch. A receiving bowl phases in, and the dust lifts out of the mortar, arcs across the table and settles in the bowl. Escape or Interact restores player control immediately during the transfer. The transfer continues in the shop, and if you stay to watch, control returns automatically when the dust lands.

Look at the finished bowl and press Interact to pick it up. Drop it into the cauldron ingredient opening to deposit one dose. Three rose petals produce one dose of Rose Dust (`ingredient:rose:dust`). The station accepts another batch once you collect the finished bowl.

In Edit Mode, the `Ingredient Staging Pad` child of `Mortar Station (Placeholder)` defines the drop area and ingredient layout. Under Crushing, tune Impact Threshold (degrees per second) and Required Hit Count. The Pestle Pivot is authored at the bottom of the stroke, with its local X axis as the hinge.

- **Fragment Stages** sets the count and size per hit before the final hit. Element 0 is the first hit. If there are extra hits, they reuse the last entry. Solid Fragment Size Multiplier adjusts the size for non-petal ingredients.
- **Receiving Bowl** uses the Deposit Point at the base of the bowl and the Receiving Bowl Model prefab's Mesh Renderer. The station uses its mesh, materials and authored rotation. Settled Powder Height and Scale control how full the finished bowl looks.
- **Flying Dust** controls grain count, grain size, transfer duration and arc height. Dust Stream Radius controls the width of the soft ribbon and the spread of loose grains around it. Assign a material with GPU instancing enabled so the grain shader variant is included in player builds.

## From ingredients to discovery

1. Fill a cauldron and add the required solids. Petal type and state produce an ingredient ID. Essences such as `essence_honey` are counted ingredients.
2. Boil on the tripod when the recipe requires it. The tripod finishes the boil after its configured duration and cancels an active boil when the cauldron leaves. `BeginBoiling` requires a positive amount of base liquid.
3. Use the staff on the cauldron. `PotionRecipeBook` matches the boiled flag, liquid amounts and ingredient counts. The first exact match with an output prefab wins. On a match the cauldron spawns the potion, marks the recipe brewed and destroys itself. A miss leaves the cauldron in place.
4. Open the Potiondex with K. [PotiondexController](../Assets/Scripts/POTIONS/PotiondexController.cs) looks for `RootCodex/DraggableArea` and builds the map at runtime. [PotiondexSettings](../Assets/Scripts/POTIONS/PotiondexSettings.cs) supplies Inspector layout and test controls. `BuildData` binds node IDs and prerequisite node IDs to recipe names. Health starts available, brewing Health makes Speed available, and brewing Speed opens the first Transformation formula.

### Sources of truth

| Data | Where it lives |
| --- | --- |
| Formula and output prefab | [PotionRecipeBook.asset](../Assets/Resources/PotionRecipeBook.asset), loaded through Resources by default. Health uses its own prefab. Other entries currently share an output prefab. |
| Formula availability | `PotiondexController.BuildData` defines 42 nodes across Restoration, Movement, Transformation, Perception, Elemental & Arcane, and Mischief & Utility. Formula visibility and cauldron matching are independent. |
| Brewed recipes and shown reveals | [PotiondexProgress](../Assets/Scripts/POTIONS/PotiondexProgress.cs) uses PlayerPrefs keys `Potiondex.Brewed` and `Potiondex.Revealed`, keyed by recipe name. |
| Local settings and Rigidbody transforms | `settings.json` and `rigidbodies.save` under `Application.persistentDataPath`, managed by SettingsManager and PauseMenu respectively. Treat these as separate from Potiondex progress. |

## Design direction and implementation gaps

The intended loop is a cosy shop built around collecting and brewing, with shelf stocking and Potiondex completion as goals. Customers and narrative are planned supporting systems. Liquid Destiny and its endings and the ghost board game are design direction.

A formula in the asset establishes its matching data. To establish that it is playable, trace every ingredient to a shop source and test the finished brew. For example, Regeneration references `ingredient:silverleaf:dust`, and the current brewing pipeline has petal and essence producers. Phase Walk requires boiling with zero base liquid in its formula, while the current cauldron requires base liquid to start boiling. Treat these as integration gaps when expanding recipes.
