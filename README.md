# Card Medieval

## Game Overview
**Card Medieval** is a 2D turn-based deckbuilder prototype focused on tactical combat and strong game feel. The core mechanic revolves around drawing cards from a deck, managing a hand, and dragging cards directly onto targets to execute actions. 

The player must survive and eliminate all enemies on the screen by carefully balancing offensive attacks and defensive shields. The win condition is triggered when all enemies are defeated. The lose condition occurs if the player's HP reaches zero. The game features an Enemy Intent system where enemies telegraph their next moves, allowing the player to strategize accordingly.

## How to Run
1. Clone or download the repository.
2. Navigate to the `/Build` folder.
3. Extract the contents (if zipped) and run `CardMedieval.exe`.
4. Use the mouse to drag and drop cards onto valid targets (Enemies for Attacks, Player for Buffs).

- **Engine & version used:** Unity Engine 6000.0.75f1
- **Build location:** /Build/CardMedieval.exe *(Update this link if using Google Drive / itch.io)*

## Technical Decisions
Throughout the 7-day development period, I prioritized creating a robust foundation and a polished "game feel" over expanding content. Here are the key technical choices:

*   **Version Control Workflow:** Active development and iterative commits were deliberately tracked on the `prototyping` branch. This approach ensured a safe environment for rapid iteration and testing without polluting the main branch during the strict 7-day timebox.
*   **Singleton Architecture:** I utilized a generic abstract `Singelton<T>` pattern for core managers (`GameManager`, `AudioManager`, `TurnManager`, `DeckManager`). This allowed for rapid prototyping and easy global access to core game states without the overhead of complex dependency injection frameworks.
*   **Centralized Combat Logic:** The `HealthManager` acts as the single source of truth for damage calculation, shield mitigation, UI updates, and triggering VFX/SFX/Animations. By centralizing this, cards and enemy AI only need to call `TakeDamage()` or `AddShield()`, keeping their respective scripts clean and preventing duplicated logic.
*   **State-Driven Turns via Coroutines:** The `TurnManager` uses enums for state control (`PlayerTurn`, `EnemyTurn`) and Coroutines to sequentially execute enemy actions. This ensures the player cannot act during the enemy's turn and allows for natural animation pacing.
*   **Procedural Animation over Animator Bloat:** I heavily integrated **DOTween** for UI and transform animations (e.g., card hovering, scaling upon creation, screen shake on damage, and enemy attack lunges). This drastically reduced the complexity of Unity's Animator state machines while providing immediate, snappy feedback.
*   **3D Raycasting for 2D Logic:** For card drag-and-drop targeting, I projected screen space into world space and used 3D `Physics.RaycastAll` combined with tag validation (`"Enemy"`, `"Player"`) to ensure accurate drop detection. If a target is invalid, the card visually snaps back to the hand.
*   **Visual Death State:** Instead of immediately calling `Destroy()` upon an enemy's death, I disable their colliders and `EnemyBrain` component, while untagging them. This allows death animations to play out naturally without breaking the combat loop or throwing null reference errors.

## What I Would Do With More Time
Due to the strict 7-day timebox, I made a conscious decision to prioritize a robust, bug-free core combat loop (card drag-and-drop, state-driven turns, and enemy AI intents) over horizontal content. To fully meet the "Minimum Deliverable" and "Stretch Goals" of the brief, I would prioritize the following if I had 2-3 more days:

*   **Multi-Stage Run Structure & Progression:** Currently, the game is a single-stage combat encounter. I would implement a `RunManager` script to handle scene transitions, allowing the player to progress through multiple distinct stages (e.g., standard enemy, elite enemy, boss).
*   **Deck Progression (Drafting Screen):** I would build a post-combat reward UI (Stretch Goal) where the player can choose to add 1 of 3 randomized cards to their `startingDeckData`, enabling true roguelike deckbuilding progression between stages.
*   **Object Pooling:** Currently, cards and hit effect VFX are instantiated and destroyed at runtime. I would implement an Object Pool pattern to reuse these assets to improve garbage collection performance.
*   **Vector Art Integration:** I would replace the remaining placeholder UI frames and background assets with custom stylized vector graphics to finalize the visual identity of the project.
*   **Core UI Flow & Application Control:** The current build launches directly into the combat prototype. I would implement standard game flow UI, including a Main Menu, a Pause menu, and a graceful Quit button to provide a complete user experience.\
*   **Missing Exit Functionality:** Because standard UI flows were scoped out, there is currently no in-game option to quit. Players must force close the application using `Alt + F4` or the Task Manager.

## Known Issues
*   **Incomplete Minimum Deliverable:** As noted above, the run-based structure across multiple stages and deck progression mechanics were scoped out to ensure the core combat loop was stable and playable within the time limit.
*   **Animation Overlap:** Spam-clicking or rapidly playing multiple cards can occasionally cause DOTween tweens (like screen shake) to overlap or behave erratically.
*   **Card Hand Sorting:** When the player draws up to the maximum hand size, the visual overlapping and Z-index sorting of the cards in the `HandView` can sometimes become misaligned during drag-and-drop interactions.