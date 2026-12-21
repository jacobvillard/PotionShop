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

### Station circles and lessons

Every station has a small yellow circle, drawn by [StationMarker](../Assets/Scripts/Stations/StationMarker.cs). A station the player has not used yet shows an exclamation mark. The first interaction opens a window with a short clip and the steps, and the station is then in the Journal. Names, steps and the saved state are in [StationGuide](../Assets/Scripts/Stations/StationGuide.cs).

The clips are in `Assets/Resources/Stations`, named after the station's id. They are recorded from the real stations, so run **Tools > Potion Shop > Record Station Clips** again after you move or change one.

### Journal and enchantments

Press **J** to open the Journal. People keeps Alderwick's will and each customer's story so far. Stations keeps the lesson and clip for every station the player has used. Places covers the worlds behind the portal. The pages are built by [ShopMenus](../Assets/Scripts/ShopMenus.cs) with the same parts as the Potiondex, in [CodexWidgets](../Assets/Scripts/POTIONS/CodexWidgets.cs).

Press **L** to open Enchantments, a tree in the style of the Potiondex. They are free and permanent within a save. Renown opens them, and each one also waits until its station has been used once. Renown rises by one for every customer served and is never spent. Each station has enchantments that make it faster, followed by one that does part of the work by itself. Enchantments never open formulas. The list, requirements and text are in [EnchantmentCatalog](../Assets/Scripts/EnchantmentCatalog.cs). Stations read a speed bonus through `EnchantmentCatalog.Tune`. Everything resets when starting a new game.

### Customers

Once the will has been read, customers come in through the front door one at a time and wait at the counter for as long as it takes. Press Interact to hear the request again. Hold a potion and press Interact or Use on the customer to offer it. The wrong potion stays in your hand. The right one earns one renown and a fixed amount of rare ingredients.

Ser Aldrice, Wynne Ashgrove and Pip Fennick have five story visits each. A visit waits until its formula is open. The fifth visit is marked `afterAll` and waits until every formula in the Potiondex has been brewed, and it hands over a keepsake for the ending. When no story visit is ready, a regular asks for something you have already brewed. About half the time a regular wants their `favourite`, and the same order twice in a row is "the usual", which pays three instead of two. Regulars pick from their `greetings` and `thanksMore` lines at random. Dialogue, requests and gifts are in [CustomerStories.json](../Assets/Resources/CustomerStories.json). Pacing, the walking path and the door are on `Shop Systems/Customers` in `Scene`, owned by [CustomerDirector](../Assets/Scripts/Customers/CustomerDirector.cs).

The customer models are placeholders made from primitives. To swap one, replace the children of the prefab in `Assets/Prefab/Customers` and name the moving parts Body, Head, ArmL, ArmR, LegL and LegR.

### Rare ingredient rack

The rack on the counter shows how many of each rare ingredient you have. Press Interact to take one. Nothing on it grows back. More comes from customers or from the portal. Rare ingredients dry, cook and grind at the same stations as petals, one per mortar batch. [IngredientRack](../Assets/Scripts/Customers/IngredientRack.cs) owns the stock display. The species is the `rareSpecies` field on [Petal](../Assets/Scripts/POTIONS/Petal.cs).

### Portal and worlds

Use the staff on the Portal Arch in the corner of the main room, by the glass cabinet, to open it. Use the staff again, or interact, to turn to another world, and walk through. [PortalGate](../Assets/Scripts/Worlds/PortalGate.cs) owns the arch.

| World | Grows | How to gather |
| --- | --- | --- |
| Windy Meadow | Silverleaf, Swiftmint, Cloudmoss | Silverleaf opens in the moving sunbeam. Swiftmint runs until it tires. Cloudmoss drifts down |
| Cinder Cairn | Emberroot, Frostroot, Sunpetal | Dig between puffs of steam, crack the ice, cross the sinking stones |
| Moonlit Marsh | Moonflower, Nightshade, Glowcap | Moonflowers open beside the wandering wisp. Nightshade hides under logs |
| Starlit Glade | Mirror orchid, Starbloom | Orchids show in the pools until you are close. Starbloom falls where the ring appears |

A world opens with the first available formula that needs something from it. What you pick goes straight to the rack. Falling or failing costs nothing. [WorldCatalog](../Assets/Scripts/Worlds/WorldCatalog.cs) says what grows where, and every rare ingredient grows in exactly one world, so no formula has to wait for a customer. The prefabs in `Assets/Prefab/Worlds` are built by the scripts in `Assets/Scripts/Worlds/Editor`.

### Potions

Each recipe has its own prefab, colours, particles and liquid shader, described by one row in [PotionCatalog](../Assets/Scripts/POTIONS/PotionCatalog.cs). The Motion column says how a loose bottle moves, through [PotionMotion](../Assets/Scripts/POTIONS/PotionMotion.cs): Speed runs about on legs, and Spirit Sight floats between the floor and nearby surfaces. The Charm column says what it looks like it is up to, through [PotionCharm](../Assets/Scripts/POTIONS/PotionCharm.cs): Spirit Sight fades in and out and is never solid, and Summoning stands in a circle of runes. Bottles do not move about on a shelf.

After changing a row, or a part in [CharmParts](../Assets/Scripts/POTIONS/Editor/CharmParts.cs), run **Rebuild Potion Prefabs** from the Tools menu.

Hold a potion and press Use to drink it. [PlayerEffects](../Assets/Scripts/PlayerEffects.cs) applies the effect and the time left is shown at the top left. Potions without an effect stay in your hand.

| Potion | Effect |
| --- | --- |
| Health, Antidote | Cures Poison and Confusion |
| Speed, Poison | Faster, slower |
| Jump, Feather Fall, Levitation | Space to jump, to drift, or held to rise |
| Dash | Left Shift to dash |
| Teleport | Blinks to open floor ahead. Kept if there is none |
| Phase Walk | Walk through walls. Returns you indoors when it ends |
| Miniaturisation, Gigantism | Smaller, larger |
| Strength, Clarity | Two fewer mortar smashes, double timing tolerance |
| Luck, Sleep | Doubles the next gift, brings the next customer |
| Invisibility, Night Vision, Glow, Confusion | Changes to view, light and controls |

### The ghosts' table

Drink Spirit Sight and three ghosts appear at the round table in the main room: Old Maud, Captain Pike and the Widow Crane. Press Interact on the empty chair to play Bones. Each player takes two bones and then throws more or stands. Over thirteen breaks the hand. The ghosts throw first, the player throws last, and the player wins ties. Each win takes one rare ingredient from a ghost's pouch, nine in all, and the first six wins each tell part of the uncle's secret. [GhostTable](../Assets/Scripts/Ghosts/GhostTable.cs) owns the ghosts, their lines and the pouches. [BonesGame](../Assets/Scripts/Ghosts/BonesGame.cs) holds the rules and is unit tested. The window is the Bones page of [ShopMenus](../Assets/Scripts/ShopMenus.cs).

### The ending

Once every formula in the Potiondex has been brewed, the honey cupboard in the alchemy room swings out from the south wall the next time the player can see it, and the door behind it leads to Alderwick's hidden study. Each story's fifth visit brings a keepsake. With all three keepsakes, the uncle's cauldron in the study brews Liquid Fate from one starbloom, one moonflower and one sunpetal. Liquid Fate is the forty-third potion. It is in no recipe book and not in the Potiondex graph.

Drinking it offers three destinies. Bring Alderwick home adds him to the regulars. Let the round table rest pays out the ghosts' pouches and hides the ghosts for good. Keep the shop's luck doubles every customer gift from then on. The first choice rolls the credits, then the shop carries on. The cauldron can brew another bottle to choose again.

[UncleEnding](../Assets/Scripts/Ending/UncleEnding.cs) holds the saved state, the keepsakes, the notes and the destinies. [HiddenStudy](../Assets/Scripts/Ending/HiddenStudy.cs) on `Shop Systems/Hidden Study` moves the cupboard and takes the player to and from the study. The study is `Assets/Prefab/Study/UnclesStudy.prefab`. It is built by **Tools > Potion Shop > Rebuild Hidden Study** and loaded far from the shop only while the player is inside. **Wire Hidden Study In Scene** sets up the scene object.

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
3. Use the staff on the cauldron. `PotionRecipeBook` matches the boiled flag, liquid amounts and ingredient counts. The first exact match with an output prefab wins. On a match the cauldron spawns the potion, marks the recipe brewed and destroys itself. [CauldronSupply](../Assets/Scripts/POTIONS/CauldronSupply.cs) later puts an empty cauldron back where that one started. A miss leaves the cauldron in place.
4. Open the Potiondex with K. When the shop loads, [PauseMenu](../Assets/Scripts/PauseMenu.cs) starts [PotiondexController](../Assets/Scripts/POTIONS/PotiondexController.cs) in the shop scene, where it builds the map from `RootCodex/DraggableArea`. [PotiondexSettings](../Assets/Scripts/POTIONS/PotiondexSettings.cs) supplies Inspector layout and test controls. [PotiondexGraph](../Assets/Scripts/POTIONS/PotiondexGraph.cs) binds node IDs and prerequisite node IDs to recipe names. Health starts available, brewing Health makes Speed available, and brewing Speed opens the first Transformation formula.

   From the third column on (graph X of 880 or more), an open formula is a puzzle. The tooltip shows its liquids, whether it boils and how much of each ingredient it takes, but each unnamed ingredient is a clue: where it grows, or that it is a garden flower, and how it is prepared. A staff blast on any cauldron names, for good, every hidden ingredient of an open formula that the cauldron holds prepared the right way. Brewing the formula names everything. [FormulaClues](../Assets/Scripts/POTIONS/FormulaClues.cs) owns the rule and the PlayerPrefs key `Potiondex.Clues`. Every staff blast gives feedback: a burst in the potion's colours on success, gold sparkle when a guess names something, violet for a near miss and a grey puff otherwise.

### Potion display

The six back-wall cupboards follow the Potiondex category order from left to right. Each category progresses from the lowest tier upward. Health starts at the bottom left. Each tier is assigned to one recipe and fits eight copies, four across and two deep.

Hold a brewed potion to see a pulsing outline around its assigned shelf tier. Move the bottle into the outline to snap it into the next free spot automatically. You can also aim inside the outline and press Interact to place it. Bottles fill the rear row first and stay locked until you interact with a bottle directly. A retrieved bottle must clear the shelf before it can snap back in. If a front bottle blocks a rear one, take the front one first. A full tier has no placement highlight.

In the Scene hierarchy, expand `Potion Display Slots` to find the category and recipe tiers. Select a tier or category with Gizmos enabled to see numbered bottle positions. [PotionShelf](../Assets/Scripts/POTIONS/PotionShelf.cs) matches the recipe name stamped onto the bottle when it is brewed.

### Sources of truth

For the first demo, Speed uses one part water, one part liquid milk, one milk essence and one dose of pink daisy dust. Antidote uses one part water, one part liquid milk and two oven-cooked white daisy petals. Both require boiling and are unlocked by brewing Health.

| Data | Where it lives |
| --- | --- |
| Formula and output prefab | [PotionRecipeBook.asset](../Assets/Resources/PotionRecipeBook.asset), loaded through Resources by default. Every recipe has its own prefab, in `Assets/Prefab/Potions` apart from Health. |
| Formula availability | `PotiondexGraph` defines 42 nodes across Restoration, Movement, Transformation, Perception, Elemental & Arcane, and Mischief & Utility. Brewing is the only thing that opens a formula. Formula visibility and cauldron matching are independent. |
| Renown, enchantments, story steps, learned stations and rare stock | [ShopProgress](../Assets/Scripts/ShopProgress.cs) uses PlayerPrefs keys that start with `Shop.`. A new game clears them. |
| Brewed recipes and shown reveals | [PotiondexProgress](../Assets/Scripts/POTIONS/PotiondexProgress.cs) uses PlayerPrefs keys `Potiondex.Brewed` and `Potiondex.Revealed`, keyed by recipe name. [FormulaClues](../Assets/Scripts/POTIONS/FormulaClues.cs) keeps named ingredients in `Potiondex.Clues`. |
| Local settings and Rigidbody transforms | `settings.json` and `rigidbodies.save` under `Application.persistentDataPath`, managed by SettingsManager and PauseMenu respectively. Treat these as separate from Potiondex progress. |

## Design direction and implementation gaps

The intended loop is a cosy shop built around collecting and brewing, with shelf stocking and Potiondex completion as goals. Customer stories lead into the ending through the hidden study and Liquid Fate.

A formula in the asset establishes its matching data. To establish that it is playable, trace every ingredient to a shop source and test the finished brew. [ShopContentTests](../Assets/Tests/Editor/ShopContentTests.cs) plays the progression as data and fails if a story gets stuck or a recipe can never be brewed. Potions without an effect, such as Summoning and Fire Breath, can be sold to regulars but not drunk yet.
