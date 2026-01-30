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
    *   **Scaling Difficulty & Levels**: The game features a 3-stage progression system:
        *   **Level 1**: 1 Enemy at a time.
        *   **Level 2**: 2 Simultaneous enemies.
        *   **Level 3**: 3 Simultaneous enemies (Maximum chaos!).
    *   As you progress, enemies also shoot faster and projectiles move quicker.

*   **� Custom Character Animations**:
    *   All enemy characters feature **custom-made animations** for idle states, movement, and attacks, bringing a unique and handcrafted feel to the AR experience.

*   **�🌿 Virtual World Generation**:
    *   Procedurally places trees, bushes, and rocks on your floor to create a "forest in your living room" vibe.

*   **❤️ The "MCI Logo" Mechanic (Life Bonus)**:
    *   **Need a heal?** Find the **MCI Logo** in the real world!
    *   Scanning the logo with your camera instantly **heals 1 HP**.
    *   *Includes a cooldown system to prevent infinite healingspam.*

*   **💥 Combat System**:
    *   **Tap-to-Shoot**: Simple, intuitive controls. Tap on enemies to damage them.
    *   **Damage Feedback**: Visual flashes and UI updates for hits and damage taken.
    *   **Health System**:
        *   **Player**: You start with **3 Lives**.
        *   **Enemies**: Each enemy requires **5 Hits** to defeat. Strategy and speed are key!

## 🛠️ Technical Details

This project utilizes advanced AR Foundation features:
*   **Raycasting**: (`ARRaycastManager`) for accurate placement on physical surfaces.
*   **Occlusion**: (`AROcclusionManager`) Configurable occlusion handling to manage how virtual objects hide behind real obstacles.
*   **Image Tracking**: (`ARTrackedImageManager`) for the bonus life mechanic.
*   **Custom Scripts**:
    *   `GameManager.cs`: The brain of the operation, handling state (Scan vs. Play), spawning logic, and difficulty progression.
    *   `HeartBonusManager.cs`: Handles image tracking events for the healing mechanic.
    *   `TapToDamage.cs`: Implements the raycast-based shooting mechanic.


## 📸 Media

### Gameplay Demo
[🎥 **Click here to watch the Gameplay Video**](Assets/Pictures/wideo_po_cieciu.mp4)

### Target Image (MCI Logo)
![MCI Logo Bonus](Assets/Pictures/228263791-e0c05b42-66fb-48cf-a795-328257553a3c.png)
**Scan this image during the game to receive an additional life!**


## 🤝 Version Control & Collaboration

During development, we actively used **Unity Version Control (Plastic SCM)** for collaboration. 

**Why this GitHub Repo?**
The free version of Unity Version Control is limited to **3 participants**, which prevented us from adding our professor to the original repository. Consequently, we migrated the final project to GitHub for submission and review purposes.

Below is documentation of our collaborative history (Branches & Changesets) from the original repository:

### Development Branches
![Branch History](Assets/Pictures/branches.jpg)
*Overview of the branching structure used during development.*

### Commit History (Changesets)
![Changeset History](Assets/Pictures/brancheschangesets.jpg)
*Detailed log of changesets and user contributions.*

---
*Created by Raphael Rieder, Onur Soysal, Katarzyna Stefanowicz for the AR Course at MCI.*
