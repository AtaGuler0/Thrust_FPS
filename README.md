# Thrust FPS

![Thrust FPS](preview.webp)

A fast online deathmatch built with Unity, C# and Photon PUN. I focused on movement, shooting and synchronizing match state. The game uses ready-made visuals and audio.

[Gameplay and build links on LinkedIn](https://www.linkedin.com/feed/update/urn:li:activity:7451018561822728192/) · [Portfolio](https://ataguler.com/index-en.html)

## Follow a match

1. [Launcher](Scripts/Launcher.cs) handles Photon connections and rooms.
2. [PlayerSpawner](Scripts/PlayerSpawner.cs) brings the player into the scene. [PlayerController](Scripts/PlayerController.cs) handles aiming, sprinting, shooting and damage.
3. [MatchManager](Scripts/MatchManager.cs) tracks three states, `Waiting`, `Playing` and `Ending`. The default win threshold is three kills.
4. [LeaderboardPlayer](Scripts/LeaderboardPlayer.cs) displays a player’s row.

## Network events

| Event | Purpose |
| --- | --- |
| NewPlayer / ListPlayers | Register a player and synchronize the roster. |
| UpdateStat | Carry a player identifier, a stat selector and a change amount. |
| TimerSync | Synchronize the match clock. |
| NextMatch | Coordinate the transition between rounds. |

To trace a score change, start at `UpdateStatsSend`, follow the event through `OnEvent`, then read `UpdateStatsReceive` and `UpdateStatsDisplay`.

This is a **scripts-only** repository. The playable build is linked from the post above. Opening this folder in Unity will not recreate the scenes, prefabs or Photon configuration.
