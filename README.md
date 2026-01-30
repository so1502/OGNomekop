# Project Report: Og Nomekop (AR Shooter)

**Course:** Augmented Reality (MCI)  
**Authors:** Raphael Rieder, Onur Soysal, Katarzyna Stefanowicz  
**Date:** January 2026  

---

## 1. Executive Summary

**Og Nomekop** is an immersive Augmented Reality (AR) First-Person Shooter designed to demonstrate the practical application of modern mobile AR technologies. The project transforms the user's physical surroundings into a dynamic combat arena.

The core objective of the project was to create a stable, interactive, and environmentally aware game loop. Unlike simple "sticker" AR apps that merely overlay 2D images, Og Nomekop utilizes environmental scanning to place 3D enemies and vegetation on real-world surfaces (floors and tables), ensuring they adhere to the physical laws of the user's space. The application features a complete game loop including a scanning phase, wave-based combat, a health system with AR marker-based healing, and a difficulty progression system.

## 2. Software Architecture & Design

The application follows a modular, component-based architecture designed for scalability and ease of debugging. The system is divided into three primary layers: **AR Infrastructure**, **Game Logic**, and **UI/Feedback**.

### 2.1 layer 1: AR Infrastructure (The Senses)
This layer handles the interface between the physical camera and the Unity virtual world. We utilize **AR Foundation** to abstract the underlying platform differences between ARCore (Android) and ARKit (iOS).

*   **Session Origin (XR Origin):** The root of the AR world. It handles the coordinate conversion between device motion and Unity virtual space.
*   **AR Plane Manager:**
    *   *Function:* Continuously scans feature points to detect horizontal surfaces.
    *   *Implementation:* We strictly filter for `HorizontalUp` and `HorizontalDown` alignments to ensure enemies only spawn on floors or tables, preventing them from appearing on walls or ceilings which would break immersion.
*   **AR Raycast Manager:** used for "Grounding" objects. When the code requests a spawn point, we fire a ray against the tracked planes to ensure the Y-coordinate (height) matches the physical floor exactly.
*   **AR Tracked Image Manager:** Pre-loaded with a Reference Library containing the "MCI Logo". When this specific pattern is recognized in the video feed, an event is triggered to the `HeartBonusManager`, interacting strictly with the game layer.

### 2.2 Layer 2: Game Logic (The Brain)
The core gameplay is orchestrated by the `GameManager` (Singleton pattern), which coordinates the `EnemyController` agents.

*   **GameManager.cs:**
    *   **State Machine:** The manager enforces a strict state flow: `Scan` $\to$ `Play` $\to$ `GameOver`.
        *   *Scan:* Enables plane visualization prefabs (meshes/lines) so the user understands what the device "sees".
        *   *Play:* Disables visuals for immersion and starts the `SpawnLoop`.
    *   **Robust Spawning Algorithm:** The most complex logic in the app. It attempts to find a valid position on a detected plane within the camera frustum. If environmental tracking fails (e.g., white floor, low light), it engages a **Fallback Mechanism** that spawns enemies relative to the camera's position, ensuring the game never breaks completely.
    *   **Procedural Environment:** To enhance realism, the manager procedurally scatters "decorations" (trees, bushes) effectively "skinning" the real world.

*   **EnemyController.cs (The Agents):**
    *   Implemented as a self-contained Finite State Machine (Idle $\to$ Move $\to$ Attack $\to$ Die).
    *   **Movement Logic:** Uses `Vector3.MoveTowards` combined with a "Y-Lock". This ensures that even if the AR plane tracking jitters (a common ARCore issue), the enemy does not vibrate vertically, maintaining a solid footing.
    *   **Visibility Check:** Before firing a projectile, the enemy calculates `Camera.WorldToViewportPoint`. If the enemy is off-screen, it pauses aggression to prevent unfair hits on the player.

### 2.3 Layer 3: Interaction & UI (The Feedback)
*   **Raycast Shooting (TapToDamage.cs):**
    *   Instead of physical colliders for bullets (which can be unreliable in fast AR movement), we use instantaneous Raycasting (`Physics.Raycast`).
    *   **Piercing Logic:** The raycast is configured to pierce through invisible "Occlusion Material" planes to ensure that if an enemy is slightly behind a real-world couch (virtual occlusion), the player can still register a hit if the enemy's model is visible.
*   **Dynamic HUD:** The UI uses `Canvas Scaler` to adapt to different phone aspect ratios. It provides immediate feedback via a full-screen red flash overlaid on the camera feed when damage is taken.

---

## 3. Key Technical Challenges & Solutions

During development, we encountered several specific challenges inherent to AR development. Below are the solutions implemented.

### 3.1 challenge: The "Floating/Sinking" Object Issue
**Problem:** In early testing, 3D models (enemies and trees) would often appear floating 10-20cm above the floor or sunk halfway into it. This is due to discrepancies between the model's Pivot Point (often Center) and the AR Plane's surface level.
**Solution:** We implemented an **Auto-Height Correction** script.
*   *Algorithm:* Upon instantiation, the script calculates the `Renderer.bounds.size.y` (the total height of the mesh).
*   *Correction:* It then shifts the object's local position down by exactly `Height / 2`. This purely mathematical approach ensures that the "feet" of the model align with the detected plane, regardless of the model's scale.

### 3.2 Challenge: Loss of Tracking (The White Wall Problem)
**Problem:** AR Plane detection requires textural contrast. In rooms with plain white walls or carpets, the `ARPlaneManager` would return 0 planes, causing the game to confusingly stop spawning enemies.
**Solution:** A **Hybrid Spawning System**.
1.  **Priority 1 (Plane):** The system queries `ARRaycastManager`. If a plane is hit, the enemy is anchored there.
2.  **Priority 2 (Fallback):** If no plane is found after 2 seconds, the system calculates a position: `Camera.main.transform.position + (Camera.forward * 3 meters)`. It then artificially sets the Y-height to the last known floor level (-1.5m typically). This allows the game to continue "floating" enemies even when tracking is lost.

### 3.3 Challenge: Scale & Distance Perception
**Problem:** Objects spawned 5 meters away looked too small on a phone screen, while objects 1 meter away felt uncomfortably intimate and clipped through the camera.
**Solution:** We implemented a **Viewport Clamping** algorithm.
*   The spawn logic filters random points. It rejects any point that is `< 1.2m` or `> 12.0m` from the user.
*   It also rejects points that are too close to the screen edges (within 10% margin), preventing enemies from popping into existence while only half-visible.

## 4. Game Mechanics Breakdown

### 4.1 The Loop
1.  **Start:** User scans the floor. `ARPlaneMeshVisualizer` draws grids.
2.  **Action:** User presses "Start". Grids vanish. `GameManager` determines the wave size (Level 1: 1 Enemy, Level 3: 3 Enemies).
3.  **Combat:**
    *   Player has **3 Lives**.
    *   Enemies obey a "Cooldown" shooting mechanic.
    *   Player taps enemy $\to$ Enemy flashes white (Material swap shader) $\to$ Enemy HP -1.
4.  **Healing:** Player finds the printed MCI Logo. The camera recognizes the feature points. Use of `ARTrackedImageManager.trackedImagesChanged` event instantly restores 1 HP to the player.

### 4.2 Version Control Strategy
Development was conducted using **Unity Version Control (Plastic SCM)** to manage the large binary assets (Effects, Textures, 3D Models) that Git handles poorly. We utilized a **Branch-per-Feature** workflow:
*   `main`: Stable build.
*   `feature/enemies`: Enemy AI and prefabs.
*   `feature/ar-setup`: AR Foundation configuration.

*Note: For the final submission, the repository was migrated to GitHub to bypass user-seat licensing restrictions on the free tier of Plastic SCM.*

## 5. Future Outlook
While the current version is a complete MVP (Minimum Viable Product), the architecture supports future extensions:
*   **Multiplayer (AR Cloud):** Using *ARCloudAnchors* (Google) to allow two phones to see the same enemy in the same physical spot.
*   **Body Occlusion:** Implementing the *AR Depth API* so that if a person walks in front of the enemy, the enemy is correctly hidden (pixel-masked) behind the person.

---
*End of Report.*
