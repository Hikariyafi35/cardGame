# cardGame

# Card Medieval

## Game Overview
**Card Medieval** is a 2D turn-based deckbuilder prototype focused on tactical combat and strong game feel. The core mechanic revolves around drawing cards from a deck, managing a hand, and dragging cards directly onto targets to execute actions[cite: 4, 9]. 

The player must survive and eliminate all enemies on the screen by carefully balancing offensive attacks and defensive shields. The win condition is triggered when all enemies are defeated[cite: 5]. The lose condition occurs if the player's HP reaches zero[cite: 5]. The game features an Enemy Intent system where enemies telegraph their next moves, allowing the player to strategize accordingly[cite: 7].

## How to Run
1. Clone or download the repository.
2. Navigate to the `/Build` folder.
3. Extract the contents (if zipped) and run `CardMedieval.exe`.
4. Use the mouse to drag and drop cards onto valid targets (Enemies for Attacks, Player for Buffs)[cite: 9].

- **Engine & version used:** Unity Engine 6000.0.75f1
- **Build location:** /Build/CardMedieval.exe *(Update this link if using Google Drive / itch.io)*

## Technical Decisions
Throughout the 7-day development period, I prioritized creating a robust foundation and a polished "game feel" over expanding content. Here are the key technical choices:

*   **Singleton Architecture:** I utilized a generic abstract `Singelton<T>` pattern for core managers (`GameManager`, `AudioManager`, `TurnManager`, `DeckManager`)[cite: 6]. This allowed for rapid prototyping and easy global access to core game states without the overhead of complex dependency injection frameworks, which fits the strict timebox.
*   **Centralized Combat Logic:** The `HealthManager` acts as the single source of truth for damage calculation, shield mitigation, UI updates, and triggering VFX/SFX/Animations[cite: 1, 2]. By centralizing this, cards and enemy AI only need to call `TakeDamage()` or `AddShield()`, keeping their respective scripts clean and preventing duplicated logic[cite: 7, 9].
*   **State-Driven Turns via Coroutines:** The `TurnManager` uses enums for state control (`PlayerTurn`, `EnemyTurn`) and Coroutines to sequentially execute enemy actions[cite: 3]. This ensures the player cannot act during the enemy's turn and allows for natural animation pacing.
*   **Procedural Animation over Animator Bloat:** I heavily integrated **DOTween** for UI and transform animations (e.g., card hovering, scaling upon creation, screen shake on damage, and enemy attack lunges)[cite: 1, 2, 7, 8]. This drastically reduced the complexity of Unity's Animator state machines while providing immediate, snappy feedback.
*   **3D Raycasting for 2D Logic:** For card drag-and-drop targeting, I projected screen space into world space and used 3D `Physics.RaycastAll` combined with tag validation (`"Enemy"`, `"Player"`) to ensure accurate drop detection[cite: 9]. If a target is invalid, the card visually snaps back to the hand[cite: 9].
*   **Visual Death State:** Instead of immediately calling `Destroy()` upon an enemy's death, I disable their colliders and `EnemyBrain` component, while untagging them[cite: 1, 2]. This allows death animations to play out naturally without breaking the combat loop or throwing null reference errors.

## What I Would Do With More Time
If I had an additional 2–3 days, I would prioritize the following:
*   **Object Pooling:** Currently, cards and hit effect VFX are instantiated and destroyed at runtime[cite: 2, 9]. I would implement an Object Pool pattern to reuse these assets, which is crucial for performance and garbage collection in a full-scale card game.
*   **Advanced AI State Machine:** I would upgrade the `EnemyBrain` from randomized intents[cite: 7] to a weighted State Machine, allowing enemies to synergize (e.g., one enemy always buffs while the other attacks).
*   **Vector Art Integration:** I would replace the remaining placeholder UI frames and background assets with custom stylized vector graphics to finalize the visual identity of the project.
*   **Node-Based Progression:** I would implement a simple overworld map structure to allow the player to choose their path between different encounters.

## Known Issues
*   **Animation Overlap:** Spam-clicking or rapidly playing multiple cards can occasionally cause DOTween tweens (like screen shake) to overlap or behave erratically if they aren't explicitly killed or completed before a new one starts.
*   **Card Hand Sorting:** When the player draws up to the maximum hand size, the visual overlapping and Z-index sorting of the cards in the `HandView` can sometimes become misaligned during drag-and-drop interactions.
*   **Lingering Audio:** If the game is restarted exactly during a specific frame of a sound effect, the loop pool might not clear properly.