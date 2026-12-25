# Buildable follow quad

This is the vehicle a student workshop can actually make. The frame is an original X-quad. It is not a copy of a shop-bought frame. The motors, propellers, stack, battery, and camera are catalogue parts, and the holes in the model are taken from those parts' drawings.

The older solid in `fusion/FollowDrone.f3d` is a shape study. Do not machine it and do not use its 1.39 kg mass as the flying weight. The buildable model is `fusion/BuildableQuad.f3d`, with `fusion/BuildableQuad.step` and `fusion/BuildableQuad-arm.dxf`.

No prices are listed. Read the supplier page on the day you order.

Fusion's script units are centimetres. The arm DXF was written in the document's millimetres: the file header says millimetres, the spar starts at 46 mm, and the motor centre is 140 mm. Cut it as millimetres. Do not scale it.

## What someone is buying

### Motors

- 4× iFlight XING2 2207 1750KV, black unibell.
- Mass 30.5 g including the leads. The screws and the prop nut are packed with the motor and are not in that 30.5 g.
- Envelope used in the model: bell Ø29 mm, body height 19.25 mm from the mounting face, shaft Ø5 mm sticking out a further 13.5 mm. The product line Ø29 × 32.75 mm is that body plus the shaft.
- Mounting: the product page says 16 × 16 mm, Ø3 mm. Those holes in the motor are M3. The arm is drilled Ø3.2 mm clearance, and the M3×10 screws from the motor bag go up through the carbon into the motor.
- The Rotorama manual also says "Ø16 mm pitch circle". That is a different pattern. This model uses the 16 × 16 mm square from the product line. Put the real motor on the pad before you cut a second set of arms.
- Shaft hardware: M5 flanged nut, one per motor, from the same bag.
- Leads: 160 mm, 20 AWG, already on the motor.
- This winding is a 6S motor. The bench below is on 6S.
- Pages: [iFlight product page](https://shop.iflight.com/XING2-2207-4S-6S-FPV-Motor-Unibell-Black-for-Nazgul-Evoque-F5-pro1610), [Rotorama manual PDF](https://www.rotorama.cz/assets/docs/07f8c2398c64072423f9934f5176deb0/47600-1/manual-xing2-2207-1750kv-en.pdf).

iFlight's own bench for this 1750KV motor with a Gemfan 51466 on 6S, read from the published test table:

| Throttle | Current | Thrust |
| --- | ---: | ---: |
| 50% | 7.46 A | 588 g |
| 60% | 10.5 A | 803 g |
| 70% | 16.55 A | 1085 g |
| 80% | 21.91 A | 1268 g |
| 90% | 29.52 A | 1507 g |
| 100% | 36.03 A | 1703 g |

The same table does not list rpm. The flight model says how it estimates torque without that number.

### Propellers

- 4× Gemfan Hurricane 51466 V2 (two clockwise, two counter-clockwise).
- Diameter 131.8 mm, pitch 3.6 in, three blades, polycarbonate, 4.2 g, hub thickness 6.8 mm, M5 bore.
- Page: [Gemfan Hurricane 51466 V2](https://www.gemfanhobby.com/hurricane-51466-v2-pc-3-blade.html).
- The ring guard is not from Gemfan. Its inner radius is half of 131.8 mm plus a 4 mm tip gap, so the inner diameter is 139.8 mm. The blades in the CAD use the published diameter, hub thickness, and M5 bore. They are not Gemfan's aerofoil. Gemfan does not publish the blade sections.

### Flight stack

- SpeedyBee F405 V4 flight controller, 41.6 × 39.4 × 7.8 mm, 10.5 g, and SpeedyBee BLS 55A 4-in-1 ESC, 45.6 × 44 × 8 mm, 23.5 g.
- Stack envelope from the manual: 45.6 × 44 × 18.3 mm, 34 g together.
- Holes: 30.5 × 30.5 mm, Ø4 mm, on both boards.
- Power 3S to 6S. Protocol DShot300 or DShot600. The kit includes a 1000 µF low-ESR capacitor. Its mass is not on the manual, so it is not in the flying-mass total. Weigh it and add it.
- SpeedyBee's own shop page listed this stack as discontinued when the drawing was made. The bay is the ordinary 30.5 mm pattern. Another stack with 30.5 × 30.5 mm holes and a similar envelope fits the same standoffs. Do not redraw the arms for that swap.
- Manual: [SpeedyBee F405 V4 stack manual](https://www.flyingtech.co.uk/wp-content/uploads/2024/02/SpeedyBee_F405_V4_Stack_Manual_EN.pdf).
- The stack has no receiver. Fit a RadioMaster RP1 V2: 13 × 11 × 3 mm, 2.2 g with the antenna, CRSF, 5 V. Solder RX, TX, 5V, and G to the flight controller UART2 pads, RX to T2 and TX to R2. Antenna cable 65 mm, T crossbar 55 mm. Manual: [RP1 V2](https://www.rotorama.com/assets/docs/06f91080cbceddcd26fc37f74e4abdf3/47604-1/radiomaster-rp1-v2-manual-en.pdf).
- The radio is a RadioMaster Pocket ELRS, Mode 2, 288 g without the two 18650 cells. The cells are not included. Manual: [Pocket ELRS](https://www.rotorama.com/assets/docs/63a13cba3f066c8fedf39d0a1149e203/44365-1/radiomaster-pocket-elrs-manual-en_6ad1f4eeedd8a.pdf).
- The Ratel 2 is an analog camera. It does not send a picture by itself. Fit a SpeedyBee TX800: 28 × 28 mm, 20 × 20 mm mounting, 5.6 g without the antenna, 6.9 g with the heatsink and antenna. The manual does not publish the thickness, so the CAD plate is the footprint only. Wire camera video to the flight controller, and the TX800 to 5 V, ground, video, and an IRC pad. Manual: [TX800](https://www.flyingtech.co.uk/wp-content/uploads/2024/01/TX800-manual-EN1.pdf).
- Seeing that picture needs analog 5.8 GHz goggles. The quad can still fly line of sight without them.
- The stack kit includes a Chengx 1000 µF 35 V capacitor and a 70 mm XT60 cable. The manual does not publish the capacitor size or the XT60 housing, so neither is drawn. Solder the capacitor across the ESC battery pads, stripe to negative.

The Ø4 mm holes are the board holes. Use the M3 screws and grommets that come with the stack. The 18.3 mm envelope already includes the gap between the two boards, so the frame only has four short feet, Ø6 mm and 4 mm tall, under that stack. The kit M3×30 screws are too long for this stack and will hit the battery pad. Use a screw that clamps the stack and stops in the foot.

### Battery

- Tattu R-Line V6 1300 mAh 6S1P ST, SKU TAA13006S16ST.
- 22.2 V nominal, 25.2 V full, 78 × 39.5 × 33 mm, 203 g, pack resistance 9.3 mΩ as published.
- Discharge lead XT60U-F, 12 AWG, 45 mm. Balance lead JST-XHR-7P, 45 mm.
- Page: [Tattu R-Line V6 1300 mAh 6S ST](https://www.tattuworld.com/products/tattu-r-line-6-0-1300mah-6s1p-22-2v-160c-st-fpv-lipo-battery.html).
- It sits on an 80 × 42 × 2 mm pad on top of the body, long side across the body. Two slots, 22 × 4 mm, take a 20 mm strap. The strap's mass is not published and is not in the total. The rear wall has an 18 mm lead slot. Tattu does not dimension the XT60 housing; open the slot to the plug you have in your hand.

### Camera

- Caddx Ratel 2, model MN01-2000B (black) or MN01-2000R (red).
- Body 19 × 19 mm, mass 5.9 g. Retail listings also give the depth as 20 mm, which is the depth used here. Caddx's own page quotes 19 × 19 mm and does not state the depth, so check the camera you receive.
- Lens 2.1 mm focal length, field of view about 165°. The barrel diameter is not published. The model has a front boss as a marker only. Measure the lens and bore the housing to suit. Do not treat the boss as a machining size.
- Two M2 screws in the sides. The manual says to pick the length for the plate thickness. The model uses M2×6 as a starting length.
- The camera hangs on the nose axle, pitched 20° down, and an M3×12 clamp screw locks that angle.
- Pages: [Caddx Ratel 2](https://en.caddxfpv.com.cn/products/ratel-2.html), [manual PDF](https://www.rotorama.com/assets/docs/516d0ac82047cbe1313164c8d9ad83a8/46296-1/caddx-ratel-2-manual-en.pdf).

## What someone is making

Motor diagonal 280 mm. Each motor centre is 140 mm from the middle. Adjacent motors are 198 mm apart, and the 131.8 mm propellers clear each other by about 66 mm.

- Arms: 3 mm carbon plate, laser-cut from `fusion/BuildableQuad-arm.dxf`. Four identical arms. A printed arm will not survive a 5-inch propeller. Carbon density used for the mass estimate is 1.55 g/cm³, a typical laminate figure, not a weighed sheet. Weigh the cut arms.
- Body, battery pad, standoffs, ring guards, landing gear, gimbal, and camera housing: PETG, 1.27 g/cm³, the usual filament density. Print the body and the skids at 0.2 mm layers, four perimeters, 30% infill. Print the guards with five perimeters. Weigh them. The estimate assumes solid shells of the drawn thickness, so a sparse infill will come out lighter.
- Arm outline: spar 12 mm wide from 46 mm to 122 mm radius, then a pad 32 mm wide out to 158 mm. Six Ø3.2 mm holes: four on the 16 × 16 mm motor pattern, two at the root.
- Body: outer 116 × 96 mm, walls 29 mm tall, floor 2.5 mm, open top. The rear is longer than the nose so the receiver and the video transmitter sit behind the stack. The stack sits on the 4 mm feet. The battery pad is the lid, and it clears the stack screw heads.
- Root joint: M3×12 screw down through the carbon and the floor, with an M3 nut under the floor. Two screws per arm.
- Landing gear: four Ø7 mm struts, 70 mm tall, and two skids, 150 × 8 × 5 mm. The skids are 100 mm apart. The earlier 64 mm track tipped the quad on a windy landing after the battery was raised.
- Guards: inner radius 69.9 mm, outer radius 72.5 mm, 6 mm tall, with two ribs under the propeller disc.

### Screws in the model

These are simplified cylinders at the steel density 7.85 g/cm³, not a weighed fastener. An M5 nut is stood in for ISO 4032 (8 mm across flats, 4.7 mm thick) by a cylinder of that diameter. Weigh the real bag.

- 16× M3×10, motor bag, heads under the carbon pad.
- 8× M3×12, arm to floor.
- 4× stack screws. The kit includes M3×30 screws. On this stack those are too long: from the flight-controller top they reach the battery pad. Use a screw that clamps the 18.3 mm stack and stops in the foot. The model draws a 25 mm screw.
- 8× M3 nuts, under the floor. An M3 nut is ISO 4032: 5.5 mm across flats, 2.4 mm thick. The model uses a cylinder on the circumscribed diameter.
- 1× M3×12, gimbal clamp.
- 2× M2×6, camera side screws.
- 4× M5 nuts, propeller.

## Mass the simulation flies

Catalogue masses are from the pages above. Structure masses are volume times the density named in this note. Hardware is the simplified steel volume.

| Part | Mass |
| --- | ---: |
| 4× XING2 2207 1750KV | 122.0 g |
| 4× Gemfan 51466 V2 | 16.8 g |
| SpeedyBee stack | 34.0 g |
| Tattu R-Line V6 1300 6S | 203.0 g |
| Caddx Ratel 2 | 5.9 g |
| RadioMaster RP1 V2 with antenna | 2.2 g |
| SpeedyBee TX800 with heatsink and antenna | 6.9 g |
| Four carbon arms | 37.5 g |
| Printed body | 69.7 g |
| Battery pad | 8.1 g |
| Stack feet | 0.6 g |
| Four guards | 43.6 g |
| Landing gear | 28.9 g |
| Gimbal | 22.8 g |
| Camera housing | 13.2 g |
| Simplified steel screws and nuts | 50.0 g |
| **Flying mass** | **665.2 g** |

Not in that 665.2 g: the ESC capacitor, the battery strap, and any lead you add. Weigh those and add them before a real flight.

Hover is 665.2 g on four motors, about 166 g each. The bench gives 588 g at half throttle, so hover is near a quarter throttle and the quad has climb margin. The Unity project uses this 665.2 g. Fusion's shells came out at 653 g.

After Fusion builds, the log prints the model's mass. The build on 24 December 2026 reported 0.653 kg. That is the drawn shells, close to the 0.6652 kg line-item estimate. Several kilograms would mean a part was still a solid brick. The flight sim uses the 0.6652 kg estimate, which includes the longer body, the receiver, and the video transmitter.

## How it goes together

1. Cut four arms from 3 mm carbon. Check the 140 mm motor-centre dimension on the DXF.
2. Print the body, pad, standoffs, guards, skids, gimbal, and housing in PETG.
3. Bolt each arm to the floor with two M3×12 screws and nuts.
4. Screw each motor on from below with the four M3×10 screws in the bag. Do not fit propellers yet.
5. Stand the ESC on the four standoffs, then the flight controller above it, with the stack screws. Solder the motor leads to the ESC motor pads, front-left, front-right, rear-right, rear-left. Solder the capacitor across the ESC battery pads. Solder the RP1 to UART2 and the TX800 to 5 V, ground, video, and IRC. Bind the RP1 to the Pocket before the propellers go on.
6. Strap the battery on the pad. Plug XT60 only when the props are off.
7. Fit the Ratel 2 in the housing with two M2 screws, set the axle to 20° down, and tighten the M3 clamp.
8. Fit the rings.
9. Fit two clockwise and two counter-clockwise propellers so neighbours spin opposite ways. Tighten the M5 nuts. The Unity mixer assumes front-left and rear-right spin counter-clockwise when seen from above, and the other two spin clockwise.

## Flight model, and what it is not

`unity/QuadFlight` flies this mass from pad A to pad B, 40 m away, with gravity on. The visible quad is the OBJ Fusion exported from `fusion/BuildableQuad.f3d`. Unity imports that file. The imported model is turned so Fusion's nose, +X, is Unity's nose, +Z. The flying mass stays 665.2 g. Nothing in the controller writes the rigid body's velocity. Each motor pushes at its own position. On landing, once the skids are down and the quad is still upright, the motors stop so the wind lean cannot roll it over.

- Thrust and current come from the bench table above. From 0 to 50% the curve is extended with the square of throttle, anchored at the 50% point, because the table starts at 50%. A 5% interference factor then cuts the thrust, as a stand-in for the four propellers working in each other's air. It is labeled as that stand-in, not as a measured installation loss.
- Both thrust and current scale with the square of (pack voltage / 25.2 V). 25.2 V is the full 6S voltage the motor's peak figures are quoted at.
- Pack voltage is a typical LiPo resting curve, 4.20 V per cell full and about 3.7 V in the middle of the pack, minus current times the published 9.3 mΩ. Tattu does not publish that curve for this pack, so the shape is the usual LiPo chart, not a measurement of this battery. At hover the sag from 9.3 mΩ is only about 0.07 V. The sim does not inflate that resistance.
- Reaction torque is 0.014 N·m per newton of thrust. The bench has no rpm column, so this ratio is estimated from about 30 000 rpm at full throttle and the electrical power on that row. It is an estimate.
- Rotor inertia for the gyroscopic term is 2×10⁻⁵ kg·m² per motor, and rpm is KV × voltage × throttle × 0.72. The 0.72 is a load factor, also an estimate.
- Body drag uses ½ρv|v| with ρ = 1.225 kg/m³ and a frontal area-coefficient product of 0.010 m² sideways and 0.018 m² vertical. Those areas are estimates.
- Rotor drag uses momentum theory. Each propeller's horizontal force is about thrust times airspeed divided by the induced velocity, and the induced velocity is sqrt(thrust / (2 ρ A)). At a hover that is roughly 7 m/s through the disk, so a 2 m/s crosswind asks for about 16° of lean to stay still. The old flat 0.15 coefficient only asked for about 2°, which is too little for this disk loading. Body drag alone on a quad this small is only a few hundredths of a newton. The 2 m/s wind also has a small repeating gust of a few tenths of a metre per second. That gust is not a recording of a real day.
- Ground effect uses Cheeseman and Bennett, 1 / (1 − (R / 4z)²), and the factor is clamped between 1 and 1.25. That formula is for one rotor over open ground. Four rotors over grass are messier, and the clamp is there so the formula cannot explode at zero height.
- The guide is a position loop, then a tilt, then a rate loop, then a mixer. It does not read the wind. Horizontal error is integrated only while the quad is nearly stopped, and that integral is backed off when the tilt command is already at its limit, so the cruise does not store a bias. A constant wind is trimmed by the lean that integral builds. That lean is about 16° in a 2 m/s wind, so the touchdown accepts it. The same lean stays available on the way down: the guide holds a low hover until it is within about a metre of the pad, then drops. The wind itself is only in the forces.

Not modelled: flexible blades, motor temperature, a real four-rotor wake, and the Gemfan aerofoil. Unity is not solving the airflow. It is applying the measured thrust and the rigid-body laws that decide whether this weight can take off, cross 40 m, and land.

## Flying it by hand

Press Play in `unity/QuadFlight` and the quad sits disarmed on pad A. The automatic pad-to-pad flight runs only in the batch test. The hand controller is the same kind of radio and flight controller this stack actually runs.

Mode 2, which is the layout a SpeedyBee is normally set to:

- Left hand, throttle and yaw. W raises the throttle and S lowers it, and it stays where you leave it, because a radio throttle is not sprung. A and D yaw. Throttle down and full right yaw for a third of a second also arms, which is the stick command Betaflight uses. Throttle down and full left yaw disarms.
- Right hand, pitch and roll. The arrow keys are that stick. Up is stick away from you, nose down, and the quad moves forward.
- Space is the arm switch. It will not arm above 8% throttle.
- M is the mode switch. Angle mode is on at arming. Acro is the rate mode.
- N switches the 2 m/s crosswind. The sticks are not told the wind speed. The wind is only a force on the body.
- R puts the quad back on the pad and disarms. That is picking it up, not a flight command.
- A gamepad uses the same Mode 2 hands: left stick yaw, right stick pitch and roll, south button arms, east button changes mode. A gamepad stick springs back to the middle, and a radio throttle does not, so the left stick adds or removes throttle and the middle holds the last value.

The rates are Betaflight rates, the curve in `fc/rc.c`. On the Rates page of the SpeedyBee, with the Betaflight rates type:

| Axis | RC rate | Super rate | Expo | Full stick |
|---|---|---|---|---|
| Roll | 0.80 | 0.60 | 0.20 | 400 deg/s |
| Pitch | 0.80 | 0.60 | 0.20 | 400 deg/s |
| Yaw | 0.70 | 0.50 | 0.10 | 280 deg/s |

Angle limit is 55°. In angle mode the stick sets that tilt and letting go levels the quad. It does not hold height. Hover for this weight on the bench table is about 28% throttle. In acro the stick sets the rotation rate directly. The CLI form of the same numbers on Betaflight 4.x is `roll_rc_rate 80`, `roll_srate 60`, `roll_expo 20`, pitch the same, yaw `70`, `50`, `10`, and `level_angle_limit 55`.

The stick throttle is the throttle in the motor bench table, not a speed. 28% asks the bench for the thrust that percentage produced. Betaflight then adds its PID on top of that throttle, the same way the SpeedyBee does, and the plant turns each motor's throttle back into thrust with the bench table. An armed idle of 4.5% spins the propellers without lifting the quad. Nothing in the hand controller writes the velocity.

The PID numbers are the Betaflight 4.5 defaults in `pid.h`: roll 45 / 80 / 40 with feedforward 120, pitch 47 / 84 / 46 with feedforward 125, yaw 45 / 80 / 0 with feedforward 120. The scales are the ones in that header: P × 0.032029, I × 0.244381, D × 0.000529, feedforward × 0.013754. The sum is divided by 1000 and added to the motor throttle, and it is limited to 500 on roll and pitch and 400 on yaw. Level P is 50, which is 5 deg/s of correction per degree of tilt, and that correction is capped at 90 deg/s. Without the cap the motor lag lets the quad roll past level. Angle mode does not add feedforward. I-term integration pauses above 40 deg/s of stick rate, which is the iterm-relax threshold. The D term is low-passed at about 100 Hz, in place of Betaflight's gyro and D filters. The physics step is 1 ms, because these default gains are not stable in a loop that only runs at 200 Hz. A fresh SpeedyBee's angle limit is 60°; this model is set to 55°.

## What a real build will still do differently

These are in the sim now, and they are the part a builder can check: the motor bench, the pack resistance, the Betaflight rates and PID, and a rotor drag that follows from the disk loading.

These are still not the same as flying the real quad:

- Thrust and current below 50% throttle are extended with the square of throttle, because iFlight's table starts at 50% and hover is near 28%. The real curve through that gap has not been measured.
- The 5% interference cut is a stand-in for the four propellers working in each other's air. It is not a measured installation loss.
- Reaction torque, 0.014 N·m per newton, and the rotor inertia are estimates. The bench page has no rpm column.
- The 30 ms motor lag is a time constant, not a figure from the ESC manual.
- The body drag areas are estimates. The gust on the wind is a repeating wobble, not a weather record.
- Ground effect is the single-rotor formula, clamped.
- Betaflight's gyro filters, D-term filters, anti-gravity, and dynamic idle are not in the loop. A real gyro is noisy. This one is clean, so a tune that looks fine here can still buzz on the real board.
- The blades are rigid, the motors do not get hot, and the Gemfan aerofoil is not in the model. Unity is not solving the airflow.
- The finished quad has to be weighed. The sim uses 665.2 g. Fusion's shells came out at 653 g. Wire, the strap, and the capacitor are extra, and their masses are not all published.
- The automatic flight from pad A to pad B is not inside the SpeedyBee. That stack has no GPS. In real life a person flies it with the sticks, unless a position sensor is added.
