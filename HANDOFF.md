# Handoff

## Current state

Unity 6000.6.11f1 URP 2D with a portrait Android ARM64 IL2CPP target. The campaign now runs through seven missions, ending at Camp McCarran. Missions 2–7 have ten waves each; missions 5–7 add two converging routes, original board art, and a named final-wave boss. Rivet's bridge closes on waves 4 and 7 and those waves enter via the tidal ramp. Victories unlock the next mission and save the best star rating in local PlayerPrefs.

Production art is in `Assets/Resources/Art/Portrait`. `Campaign.json` sets mission order. Each map JSON owns route geometry, foundation coverage, and wave groups. The fixed-step simulation and the portrait battlefield view consume the same lane slots and coverage windows.

## Verification

The campaign PlayMode checks replay two distinct purchase plans per new mission through the real UI and deterministic wave simulation. The split-defense plan cleared Rivet with 17 lives and cleared Memorial and Goodsprings with 20. The shared-choke plan cleared all three with 20. All three undefended controls lost on wave 2. The tests also verify bosses, both routes, bridge closures, replay, and unlock persistence through Boot. Campaign renders and purchase logs are in `Build/CampaignQA`.

All 23 EditMode and four PlayMode tests passed. The Windows build passed startup and its bundled data contains all four missions. The rebuilt Android APK contains the same ordered campaign and ten-wave mission data, declares portrait, includes the ARM64 IL2CPP library, and passes signature verification. Stale read-only attributes in Unity's generated Gradle cache were cleared to finish packaging. ADB reported no connected Android device.

The prior portrait profile and layout comparison are in `Build/PortraitQA`. They cover Megaton at 9:16, 9:20, and 3:4 and include a desktop update sample.

## Remaining

Future work covers expanded guard squads, tier-three upgrades, projectile simulation, camera pan and pinch, heroes, audio, persistence, and broader progression systems. Dedicated enemy and tower cutouts, physical-device touch, and Android performance still need follow-up.

## Pre-remake playtest and review — 2026-12-07

Re-ran Unity checks: 20/20 EditMode and 1/1 PlayMode passed. The PlayMode test invokes UI callbacks directly; it does not establish physical hit-target or mobile behavior. Luna reviewers additionally ran three isolated source-linked simulation scenarios: unupgraded all-guard, all-ballistic and no-tower setups all lost on wave 3; the existing mixed-tower victory test passes. A live Windows interaction pass exercised deployment, pad selection, building three tower types, tier-2 upgrade and wave calls. Device touch, phone layout, and Android packaging remain unverified.

Review finding: startup data validation does not currently reject invalid tower damage, cooldown or range, or invalid enemy speed, melee damage, bounty or leak damage. The shipped data was not shown to contain those invalid values. Playtest outcomes and the deliberately unfinished Phase 2 mechanics should guide the next work.
The Windows player pass reached defeat when the wave-3 Brute breached, then verified Restart reset lives, caps and wave; a second run cleared wave 1 with three Ballistic Turrets. Live victory was not checked. At 1920×1080 the text and buttons were readable, but combat provides no projectile, health-bar, animation or range feedback.

## Pre-remake Megaton battlefield art — 2026-12-07

Added `Assets/Resources/Art/Maps/megaton_gate.png`, a full-color image generated with the built-in image generator using the Megaton concept as a visual reference. `PrototypeScreen` loads it as a non-interactive background and aligns the enemy lane with the road; dark backing keeps the existing HUD readable. The image is a single static backdrop, not layered scenery.

Verified 20/20 EditMode and 1/1 PlayMode tests, a Windows build, and live mouse interaction at 1920×1080 and a 1280×576 (20:9) Windows preview; the latter is not an Android or physical-touch test. Enemy/tower art, combat feedback, safe areas and other planned gameplay remain outstanding.

## Campaign expansion — 2026-12-08

Added Novac, Hoover Dam, and Camp McCarran as missions 5–7. Each has ten waves, two converging lanes, eight foundations, and a final boss. Hoover Dam closes its east and west deck lanes on waves 4 and 7. Added portrait board art and registered the map resources. Added Cazador, Night Stalker, NCR Ranger, Deathclaw Matriarch, and Enclave Commander enemy entries. Several catalog enemies use supported portrait proxies until dedicated cutouts are made.

The battle tray now offers five defenses: Guard Post, Ballistic Turret, Energy Pylon, Explosive Mortar, and Cryo / Chem Sprayer. Mortar splash damages enemies within 0.8 route units on the same lane. Cryo slows its target by 45% for 1.75 seconds. The two new tower cards reuse existing portrait tower sprites.

Static JSON/reference validation passed for all seven campaign maps, enemy spawn IDs, map boards, manifests, and portrait atlas IDs. An independent static review found no remaining launch blocker. A Windows build was attempted, but Unity's licensing client timed out/refused its IPC connection before a build result was produced. Tests and gameplay interaction were not run for this expansion; Android and physical-device behavior remain unverified.

## Refinement and debugging — 2026-12-08

Fixed the five-card build tray overlapping Start Wave; the wave button now changes width with the selected foundation state. Mortar and cryo proxies have distinct warm/cool tints, slowed enemies turn blue, and selected mortar/cryo towers show their role. Corrected partial-step slow expiration and cleared guard combat state on sale. Startup validation now rejects invalid combat values. Added focused EditMode regressions for guard rebuilding, slow expiration, and lane-limited mortar splash.

The shipped combat data passed a static value check. The simulation compiled in an isolated .NET harness and smoke checks passed for slow expiration and guard rebuilding. Unity batch build exited 127 without producing a build log; the Unity tests, updated player, visual layout, full campaign balance, Android and physical touch were not verified. The previously reported builds and tests predate these changes. Next: restore Unity editor startup/licensing, run EditMode and PlayMode suites, build, and play the new missions at portrait phone widths.

## Unity and campaign verification — 2026-12-08

Unity 6000.6.11f1 starts and licenses successfully when run outside the restricted sandbox; the sandbox denied its WMI hardware query and licensing IPC. Corrected Hoover Dam waves 4 and 7 to spawn only on the open intake route, fixing campaign startup validation. Overlapping foundation hit areas now choose the nearest pad instead of whichever was drawn last. Updated campaign tests for all seven missions and added UI-raycast playthroughs of the three new missions.

EditMode: 26/26 passed. PlayMode: 7/7 passed, including accelerated UI-driven ten-wave victories on Novac (20 lives), Hoover Dam (19), and Camp McCarran (18), with both lanes, final bosses, purchases and closures checked. The Windows build succeeded and its bundled dam data was checked. A player launch reached the campaign screen; the three board illustrations were inspected separately. Automated screenshot capture in batch mode produced no images, and full animated visual review, normal-speed manual play, Android build and physical-device touch/performance remain unverified. Several painted routes do not obviously match the authored lane paths and deserve an in-game visual alignment review.
