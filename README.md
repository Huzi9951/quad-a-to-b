# Buildable quad, pad A to pad B

A student-workshop X-quad, drawn in Fusion 360, and a Unity 6 flight that takes the same mass from pad A to pad B, 40 m away. The frame is an original design. The motors, propellers, stack, battery, and camera are catalogue parts, and the holes in the model come from those parts' drawings.

This repository is only that quad and that flight. It does not include the hopper or the football-follow drone.

![Fusion preview of the buildable quad](fusion/buildable-preview.png)

## What is in the repository

| Path | What it is |
| --- | --- |
| `docs/drone-build.md` | Parts, holes, screws, masses, the motor bench, the flight model, and how to fly it |
| `docs/ai-use.md` | What the coding assistant wrote, and what was re-run |
| `fusion/BuildableQuad.f3d` | The Fusion archive. Open this to inspect the solid |
| `fusion/BuildableQuad.step` | The same solid for other CAD |
| `fusion/BuildableQuad-arm.dxf` | One carbon arm, in millimetres. Cut four |
| `fusion/BuildableQuad/` | The Fusion add-in that built the archive |
| `fusion/buildable-build-log.txt` | The build log. It ends in `BUILD_OK` |
| `fusion/buildable-preview.png` | A view of the solid |
| `unity/QuadFlight/` | The Unity 6 project |
| `unity/QuadFlight/Assets/Resources/BuildableQuad/` | The OBJ files Fusion exported, imported by Unity |
| `results/quad-flight-result.txt` | The last automatic pad-to-pad test |
| `results/stick-flight-result.txt` | The last scripted hand-controller test |
| `results/flight-shot.png` | A frame from the automatic flight |

Unity's `Library`, `Logs`, and `UserSettings` folders are not in the repository. Unity rebuilds them the first time the project opens.

## The vehicle

Motor diagonal 280 mm. Each motor centre is 140 mm from the middle. Flying mass in the simulation is 665.2 g. Fusion's drawn shells came out at 0.653 kg.

- Arms: 3 mm carbon, laser-cut from the DXF. The DXF is already in millimetres. The spar starts at 46 mm and the motor centre is at 140 mm. Cut it as millimetres. Do not scale it by 10.
- Body, battery pad, guards, landing gear, gimbal, and camera housing: PETG.
- Motors: 4× iFlight XING2 2207 1750KV, Gemfan Hurricane 51466 V2, on 6S.
- Stack: SpeedyBee F405 V4 and a 55 A 4-in-1 ESC, 30.5 × 30.5 mm holes.
- Radio: RadioMaster RP1 V2 receiver and a RadioMaster Pocket ELRS transmitter.
- Video: SpeedyBee TX800. The picture needs analog goggles. The quad can still fly line of sight without them.
- Battery: Tattu R-Line V6 1300 mAh 6S.
- Camera: Caddx Ratel 2, on a nose axle pitched 20° down.

The full parts list, the screw list, the mass table, and the supplier pages are in [`docs/drone-build.md`](docs/drone-build.md). No prices are listed. Read the supplier page on the day you order.

iFlight's bench for this motor, Gemfan 51466, 6S:

| Throttle | Current | Thrust |
| --- | ---: | ---: |
| 50% | 7.46 A | 588 g |
| 60% | 10.5 A | 803 g |
| 70% | 16.55 A | 1085 g |
| 80% | 21.91 A | 1268 g |
| 90% | 29.52 A | 1507 g |
| 100% | 36.03 A | 1703 g |

Hover for 665.2 g is about 166 g per motor, so hover sits near a quarter throttle. Full throttle is about 10 times the weight.

## Open the CAD

1. Open `fusion/BuildableQuad.f3d` in Fusion 360.
2. The STEP file is `fusion/BuildableQuad.step` if you need the solid outside Fusion.
3. To rebuild from the script, copy `fusion/BuildableQuad/` into Fusion's add-ins folder (`%APPDATA%\Autodesk\Autodesk Fusion 360\API\AddIns\BuildableQuad` on Windows) and run the add-in. The archive already in this repository is the build from 25 December 2026.

## Open the flight

1. Install Unity 6000.6.9f1, the version in `unity/QuadFlight/ProjectSettings/ProjectVersion.txt`.
2. In Unity Hub, add `unity/QuadFlight` and open it. The first open rebuilds the Library folder and takes a few minutes.
3. Open `Assets/Scenes/Flight.unity` if it is not already open.
4. Set the Game view scale to 1×, then press Play. Unity cannot open the `.f3d` file. Fusion exported that archive to OBJ, and Unity imports those files from `Assets/Resources/BuildableQuad`. The quad on the pad is that imported model.

The quad sits disarmed on pad A. Pressing Play does not start the automatic flight. You fly it.

### Keyboard, Mode 2

Mode 2 is the layout a SpeedyBee is normally set to. Left hand is throttle and yaw. Right hand is pitch and roll.

| Key | What it does |
| --- | --- |
| S | Lower the throttle. Hold it until the throttle reads 0 |
| Space | Arm. It will not arm above 8% throttle |
| W | Raise the throttle. It stays where you leave it. About a quarter throttle hovers |
| Up arrow | Stick away. Nose down, and the quad moves forward |
| Down arrow | Nose up |
| Left / Right arrow | Roll |
| A / D | Yaw left / right |
| M | Switch angle mode and acro. Angle mode is on at arming |
| N | Switch the 2 m/s crosswind on or off |
| R | Disarm and put the quad back on the pad. That is picking it up |

In angle mode the stick sets the tilt, and letting go levels the quad. It does not hold height. A gamepad uses the same Mode 2 hands: left stick yaw, right stick pitch and roll, south button arms, east button changes mode. A gamepad stick springs back, so the left stick adds or removes throttle and the middle holds the last value.

The rates and the PID are the Betaflight 4.5 defaults, written out in the build note, so the same numbers can be typed into the SpeedyBee. Angle limit in this model is 55°. A fresh board's limit is 60°.

## The automatic flight

The automatic flight is a batch test. It is not what you get when you press Play, and it is not inside the SpeedyBee. That stack has no GPS. In real life a person flies this quad with the sticks, unless a position sensor is added.

The test takes off from pad A, climbs to 8 m, flies to pad B at z = 40 m, and lands. It flies once in a 2 m/s crosswind and once in still air. It passes only if the quad takes off, crosses, and lands upright within 1.5 m of pad B, with more than half the pack left. Nothing in the controller writes the rigid body's velocity. Each motor pushes at its own position.

From a terminal, with the editor path changed if Unity is installed somewhere else:

```bat
"C:\Program Files\Unity\Hub\Editor\6000.6.9f1\Editor\Unity.exe" -batchmode -projectPath unity\QuadFlight -executeMethod FlightBuild.BuildAndPlay -logFile flight.log
```

The hand-controller test is the same command with `FlightBuild.BuildAndHandFly`.

The last automatic run, saved in `results/quad-flight-result.txt`:

```
wind 2 m/s  landed, 0.71 m from pad B, upright component 1.00, peak height 8.43 m, pack 0.86
still air   landed, 0.84 m from pad B, upright component 1.00, peak height 8.48 m, pack 0.93
PASS
```

The wind approach leans about 16°. That is the lean a 2 m/s wind needs with this disk loading. Once the skids are down, the motors stop so that lean cannot roll the quad over. The last hand-controller run climbed, pitched forward, levelled, drifted in the wind with the sticks centred, and rolled right when the stick asked it to. That hand-controller run was on the earlier model.

## What the simulation applies

Unity is not solving the airflow. The quad is a rigid body. Gravity is 9.80665 m/s². The physics step is 1 ms.

- Each motor's thrust and current come from the bench table. Below 50% throttle the curve is extended with the square of throttle, anchored at the 50% point, because the published table starts at 50%.
- Thrust and current scale with the square of pack voltage over 25.2 V.
- Pack voltage follows a typical LiPo resting curve, then sags by the published 9.3 mΩ. Tattu does not publish this pack's own curve.
- Reaction torque and a gyroscopic term act on the body.
- Rotor drag follows momentum theory. At a hover the induced speed through the disk is about 7 m/s, so a 2 m/s crosswind asks for about 16° of lean.
- Ground effect uses the Cheeseman and Bennett formula for one rotor, clamped between 1 and 1.25.
- The landing gear touches the ground. The pads are visual only.

The automatic guide is a position loop, then a tilt, then a rate loop, then a mixer about the centre of mass. It does not read the wind speed. A steady wind shows up as a position error, and the lean that cancels it builds from that error. The hand controller is the Betaflight-style loop: the stick sets a rate or a tilt, and the PID adds to the motor throttle.

## What a real flight will still do differently

These are labeled in the build note. They were left as estimates because a made-up bench number would look more measured than it is.

- Thrust and current below 50% throttle have not been measured. Hover lives in that gap.
- The 5% cut for propellers working in each other's air is a stand-in, not a measured installation loss.
- Reaction torque, 0.014 N·m per newton, and the rotor inertia are estimates. The bench page has no rpm column.
- The 30 ms motor lag is a time constant, not a figure from the ESC manual.
- The body drag areas are estimates. The gust is a repeating wobble, not a weather record.
- Ground effect is the single-rotor formula.
- Betaflight's gyro filters, anti-gravity, and dynamic idle are not in the loop. This gyro is clean. A tune that is smooth here can still buzz on the real board.
- The blades are rigid, the motors do not heat up, and the Gemfan aerofoil is not modelled.
- Weigh the finished quad. Wire, the battery strap, and the capacitor are not all in the 665.2 g.

## Before a real flight

Read [`docs/drone-build.md`](docs/drone-build.md) for the assembly order. Put the real motor on the arm before cutting a second set: the product page gives a 16 × 16 mm hole pattern, and one manual gives a 16 mm pitch circle. Weigh the arms, the printed parts, the strap, and the capacitor, and compare that mass with 665.2 g. Bind the RP1 to the Pocket, and check each motor's direction with the propellers off. Fit propellers only after the motor directions match the mixer: front-left and rear-right spin counter-clockwise when seen from above.
