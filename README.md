# Og Nomekop - AR Shooter Experience

**A Student Project for AR Course (MCI)**

Welcome to **Og Nomekop**, an immersive Augmented Reality (AR) shooter built with Unity and AR Foundation. This project demonstrates the power of mobile AR by transforming your real-world environment into a dynamic battlefield filled with enemies and virtual flora.

![Unity](https://img.shields.io/badge/Unity-2022.3%2B-black?style=flat&logo=unity)
![AR Foundation](https://img.shields.io/badge/AR%20Foundation-5.0-blue?style=flat)

## 🎮 Game Overview

Your mission is simple but challenging: **Survive**.
Enemies invade your physical space, and you must defend yourself by tapping to shoot. The game intelligently scans your floor plan to spawn enemies and decorative vegetation, blending the digital and physical worlds.

### Key Features

*   **🛡️ Robust AR Plane Detection**:
    *   The game scans your environment to identify horizontal surfaces (floors, tables).
    *   **Scan Mode**: Visualizes the detected planes so you know exactly where the game takes place.
    *   **Play Mode**: Hides the planes for a seamless immersive experience.

*   **👻 Dynamic Enemy Spawning**:
    *   Enemies spawn on valid surfaces around you.
    *   **Smart Fallback System**: If plane tracking is lost or imperfect, the game uses fallback logic to ensure enemies still spawn and the fun never stops.
    *   **Scaling Difficulty**: As you defeat more enemies, the game gets harder (increased projectile speed, faster shooting intervals).

*   **🌿 Virtual World Generation**:
    *   Procedurally places trees, bushes, and rocks on your floor to create a "forest in your living room" vibe.
    *   Objects are anchored to the real world using `ARAnchor` for stability.

*   **❤️ The "MCI Logo" Mechanic (Life Bonus)**:
    *   **Need a heal?** Find the **MCI Logo** (or the designated "heart" target image) in the real world!
    *   Scanning the logo with your camera instantly **heals 1 HP**.
    *   *Includes a cooldown system to prevent infinite healingspam.*

*   **💥 Combat System**:
    *   **Tap-to-Shoot**: Simple, intuitive controls. Tap on enemies to damage them.
    *   **Damage Feedback**: Visual flashes and UI updates for hits and damage taken.
    *   **Health System**: You start with 3 Lives. Watch out for enemy projectiles!

## 🛠️ Technical Details

This project utilizes advanced AR Foundation features:
*   **Raycasting**: (`ARRaycastManager`) for accurate placement on physical surfaces.
*   **Occlusion**: (`AROcclusionManager`) Configurable occlusion handling to manage how virtual objects hide behind real obstacles.
*   **Image Tracking**: (`ARTrackedImageManager`) for the bonus life mechanic.
*   **Custom Scripts**:
    *   `GameManager.cs`: The brain of the operation, handling state (Scan vs. Play), spawning logic, and difficulty progression.
    *   `HeartBonusManager.cs`: Handles image tracking events for the healing mechanic.
    *   `TapToDamage.cs`: Implements the raycast-based shooting mechanic.

## 📦 Installation & Setup

1.  **Clone the Repo**:
    ```bash
    git clone https://github.com/YOUR_USERNAME/Og-Nomekop.git
    ```
2.  **Open in Unity**:
    *   Use Unity Hub to add the project.
    *   Recommended Version: Unity 2022.3 LTS (or matching the project version).
3.  **Build to Device**:
    *   **Android**: Ensure "ARCore" logic is enabled in XR Plug-in Management.
    *   **iOS**: Ensure "ARKit" is enabled.
    *   Build and Run!

## 📸 Media

*(Video of gameplay to be added here)*

*(Picture of MCI Logo/Bonuses to be added here)*

---
*Created by [Your Name] for the AR Course at MCI.*
