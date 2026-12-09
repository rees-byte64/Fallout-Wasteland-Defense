# Fallout: Wasteland Defense

A Unity 6 project based on the accompanying [build plan](BUILD_PLAN.md). The portrait campaign now runs through seven missions, from Megaton Gate to Camp McCarran.

Open the project in Unity **6000.6.11f1**, set the Game view to a portrait aspect such as **9:16**, open `Assets/Scenes/Boot.unity`, and press Play. Select a mission and deploy. Tap a foundation to build a Guard Post, Ballistic Turret, Energy Pylon, Explosive Mortar, or Cryo / Chem Sprayer. Mortars damage nearby enemies together; Cryo / Chem Sprayers slow their target. Built towers can be upgraded once or sold. Clear every wave to unlock the next mission. Local campaign progress keeps the best star rating for each clear.

Unity batch entry points `BuildPrototype.Windows` and `BuildPrototype.Android` write to `Build/Windows/WastelandDefense.exe` and `Build/Android/WastelandDefense.apk`. Build Android with the editor's Android, SDK, NDK, and OpenJDK modules and pass `-buildTarget Android` in batch mode. Builds and Unity's generated cache are ignored by Git.

Game definitions are in `Assets/StreamingAssets/Data`; the startup loader validates their references. The Blender proxy sheet pipeline can be rerun from the project root:

```powershell
& 'C:\Program Files\Blender Foundation\Blender 5.2\blender.exe' --background --factory-startup --python-exit-code 1 --python tools/blender/batch_build_assets.py
```

Playable artwork is in `Assets/Resources/Art/Portrait`. The atlas descriptors map artwork rectangles to catalog IDs. `Campaign.json` orders the missions, and each map JSON defines its illustrated routes and foundation positions. A foundation's coverage array gives a center in each lane's progress units, with `-1` for a lane outside that foundation's coverage. Wave groups choose a lane by index. Unity animates the painted cutouts and displays combat effects from resolved simulation events. The Blender command above maintains the proxy sheets for the rest of the roster.

The campaign includes Novac, Hoover Dam, and Camp McCarran. The new Mojave missions use new portrait board art and feature Nightstalkers, Cazadors, NCR Rangers, a Deathclaw Matriarch, and an Enclave Commander. Their portrait cutouts currently use existing atlas art as proxies. The broader roadmap covers guard squads and branch upgrades, pan and pinch controls, heroes, audio, persistence, and progression.
