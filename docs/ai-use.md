# AI-use note

An AI coding assistant in Cursor was used on this quad: the Fusion build script, the Unity plant and controllers, the build note, and this repository text.

## What was re-run

- Fusion wrote `fusion/BuildableQuad.f3d`, the STEP file, the arm DXF, and `fusion/buildable-build-log.txt`. The log ends in `BUILD_OK` and reports 0.653 kg.
- Unity imported the OBJ files Fusion exported, then flew the automatic pad-to-pad test. The passing lines are in `results/quad-flight-result.txt`.
- The scripted hand-controller result in `results/stick-flight-result.txt` is from the earlier model. It was not re-run after the receiver, the video transmitter, and the wider landing gear were added.

## What is still an estimate

The build note labels every number that is not from a catalogue page or the motor bench: thrust below 50% throttle, the 5% propeller interference cut, reaction torque, rotor inertia, motor lag, body drag area, the gust shape, and the single-rotor ground-effect formula. Those labels are part of the model. They are not measurements.

No supplier prices are listed. Read the supplier page on the day of an order.

A result that has not been re-run in Fusion or Unity is not evidence for the viva. Each person still has to be able to explain the part they are responsible for, and to change it if asked.
