# Silat activation prototype

Scene: `Assets/Scenes_dst/Silat scene.unity`.

## Test without PICO

1. Press Play and focus the Game view.
2. Click START with the mouse. The panel counts down 3, 2, 1.
3. Hold Q and move the mouse over the cyan L target. Release Q to park the left hand.
4. Hold E and move the mouse over the violet R target. Release E to park the right hand.
5. Both hands must remain inside their matching target for two continuous seconds.
6. Moving either hand away resets progress. TRY AGAIN starts a fresh countdown.

Small crosshair rings represent the hands; large labeled rings are the targets.
Mouse movement is projected onto the reach plane, not snapped to targets.
Scroll while holding Q or E to change that hand's depth if desired.
The mouse preview is compiled only in the Editor; PICO uses tracked controllers.

## Adjust in Inspector

Select **Silat Activation Station**:

- **Hold Seconds**: default 2 seconds.
- **Target Radius**: default 0.12 metres, a spherical position tolerance.
- **Left / Right Offset**: relative to head height and starting facing direction.
- **Use Mouse Preview**: leave enabled for the simple desktop controls. Disable before
  Play to use the project's automatically instantiated standard XR Device Simulator.
- **On Activated**: event for connecting the future coach/training sequence.

Targets are placed when START is clicked and remain fixed during the attempt.
Tracking loss and leaving either target reset progress. The station measures controller
positions, not fingers or full-body pose. No hardware validation has been performed yet.

## Setup and checks

**Tools > Silat > Set Up Activation In Current Scene** creates the station if missing,
or refreshes reticle renderers on an existing station. It only operates on the Silat scene.

In Play mode, **Tools > Silat > Verify Activation In Play Mode** checks the actual
world-space button raycast, countdown stages, one-hand rejection, partial hold,
reset on departure, success, single event delivery, retry and tracking loss.
Results are written to `Library/SilatActivationVerification.txt` and the Console.
The checker temporarily drives the hand transforms and resets to START afterward.

The original camera is retained but disabled. The room geometry is unchanged.

## Warm-up flow

START -> 3, 2, 1 -> hold both targets for 2 seconds -> success burst ->
transparent hands -> coach warm-up -> WARM-UP COMPLETE.
The existing 11.17-second clip plays once at 0.65x speed (about 17.18 seconds).
The progress bar during warm-up measures animation completion, not accuracy.
There is no second static-target exercise or accuracy/smoothness score yet.
After warm-up, START TRAINING opens the foundation routine described below.
Calling ResetSession returns to controller visuals and a fresh activation attempt.

`SilatHandVisuals` uses the project's XR Hands FBX meshes as controller-driven visuals.
The fingers keep their authored pose; this does not enable optical hand tracking.
The material alpha can be adjusted in `Assets/Silat/Hands/HologramHand.mat`.
Warm-up speed is adjustable on the station. Focus loss pauses the coach timeline.

Tools > Silat > Set Up Warm-up Hands creates the visual hands and saves their references.
Tools > Silat > Preview Warm-up In Play Mode holds a visual preview for inspection;
stop Play afterward to restore the saved input configuration.
The activation verifier now includes burst lifetime, visual switching, slowed playback,
full clip completion, warm-up completion messaging and restart.

## Shared hand trails

`SilatHandTrails` is a session-level visual component. Activation enables it together
with the hands; warm-up completion leaves it enabled for later coach-following stages.
A final training stage can call `EndSession()`. Restart clears both trails.
Left-hand strokes are cyan and right-hand strokes violet. Defaults are 2 seconds of
lifetime and 0.012 metres of width, adjustable on Silat Activation Station.
Strokes are world-space, anchored at the palm, and naturally fade as they age.
Tracking loss stops emission; reacquisition or a large position jump clears old points
so a tracking discontinuity does not draw a long connecting streak. Focus loss clears
trails. Optical finger tracking and movement scoring are not required for this effect.

Tools > Silat > Set Up Hand Trails saves the two trail renderers, material and palm
references without rebuilding the coach or resetting the grey hand material.
Tools > Silat > Verify Hand Trails In Play Mode tests drawing circles, point expiry,
clearing and resuming. The activation verifier also checks that trails remain active
after warm-up and are cleared by restart. Always stop Play before compiling scripts.

## Foundation routine

`Assets/Silat/Training/SilatFoundations.anim` is a 26-second, hand-authored prototype
baked for the exact `SilatCoach` skeleton. It plays at 0.8x (32.5 seconds) and includes
a wider low stance, lateral weight shifts, staggered steps, hip/chest turns, left/right
outward deflections and controlled palm extensions. Finger joints are curled into
distinct open-palm, lead-claw and rear-fist shapes for the relevant cues. This is an
original animation inspired by basic Silat concepts;
it is not motion capture or a verified traditional jurus. The routine asset records
the cultural reference and the need for review by a qualified Malay Silat instructor.

Warm-up complete -> START TRAINING -> watch one demonstration -> 3, 2, 1 -> mirror
the coach -> TRAINING COMPLETE -> PRACTISE AGAIN.
The panel shows the current movement and timeline progress. During follow-along,
the cyan/purple guides mirror the coach's opposite wrists and turn active when the
matching controller is close. These guides use bounded reach and do not score
body posture, accuracy or smoothness. The original grey hands and trails continue.

`SilatTrainingRoutine` stores the clip, speed and time-based cues separately from
the warm-up. `SilatTrainingSession` owns demonstration, countdown, follow-along and
replay. `SilatCoachPlayback` starts in the looping `SilatNaturalIdle` direct-bone
pose with relaxed arms at the sides. `SilatWarmupTransition` begins at that same
pose, eases into the retargeted source warm-up over 1.2 seconds, then continues
the original motion. Direct-bone clips temporarily remove the Humanoid Avatar;
reset restores the Avatar and controller before returning to natural idle.
The generated clips are specific to this coach; regenerate after changing its skeleton.
Tools > Silat > Generate Natural Coach Stance rebuilds both clips and saves a
timestamped scene backup before replacing the references.

Tools > Silat > Generate Foundation Animation And Install rebuilds the animation,
connects the scene and saves a timestamped scene backup under Library first.
It also writes `Library/SilatFoundationsPreview.png` with poses at 2, 5, 8, 13, 18
and 25 seconds, read left to right, top to bottom.
Tools > Silat > Preview Foundation Training In Play Mode skips activation for visual
inspection. Stop Play afterward to return to the saved scene.
Tools > Silat > Verify Foundation Training In Play Mode checks the original warm-up,
demonstration, countdown, moving guides, completion, replay and Avatar restoration.
The result is saved as `Library/SilatTrainingVerification.txt`.
