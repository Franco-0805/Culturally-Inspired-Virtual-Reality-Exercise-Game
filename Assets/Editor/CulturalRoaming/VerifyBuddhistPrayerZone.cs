using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using CulturalRoaming;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem;
using HandDevice = UnityEngine.InputSystem.XR.XRController;

[InitializeOnLoad]
static class VerifyBuddhistPrayerZone
{
    const string Path = "Library/CulturalRoaming/verify-buddhist-zone.request";
    const string Key = "VerifyBuddhistZone";
    const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    static int step;
    static double deadline, next;
    static CulturalRoamingModule module;
    static BuddhistPrayerZone zone;
    static PagodaFortuneInteraction pagoda;
    static BuddhistDevotionPresentation practice;
    static Transform offset;
    static Vector3 position;
    static Quaternion rotation;
    static Transform[] hands;
    static Pose[] handPoses;
    static Behaviour[] inputs;
    static bool[] enabled;
    static float startKarma;
    static ArenaSwordInteraction weapon;

    static VerifyBuddhistPrayerZone() => EditorApplication.update += Tick;

    public static void RunBatch()
    {
        EditorSceneManager.OpenScene("Assets/Scenes_dst/Cultural Roaming.unity");
        var owner = UnityEngine.Object.FindObjectOfType<CulturalRoamingModule>();
        var hall = GameObject.Find("HZ116").GetComponentsInChildren<MeshFilter>(true);
        var original = hall.Select(f => f.sharedMesh).ToArray();
        try
        {
            QuestTrackMeshes.Reduce(owner);
            Check(hall.Length > 0 && hall.Select(f => f.sharedMesh).SequenceEqual(original),
                "The Quest build pass changed devotional hall meshes.");
            Debug.Log($"[Chinese verification] All {hall.Length} hall meshes retained their original references.");
        }
        catch (Exception error)
        {
            Finish("FAIL in Quest mesh pass: " + error);
            return;
        }
        EditorSceneManager.OpenScene("Assets/Scenes_dst/Cultural Roaming.unity");
        Start();
    }

    static void Start()
    {
        Directory.CreateDirectory("Library/CulturalRoaming");
        step = 0;
        deadline = 0;
        SessionState.SetBool(Key, true);
        EditorApplication.isPlaying = true;
    }

    static void Tick()
    {
        if (File.Exists(Path) && !EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling)
        {
            File.Delete(Path);
            Start();
        }
        if (!SessionState.GetBool(Key, false) || !EditorApplication.isPlaying || EditorApplication.isCompiling) return;
        try
        {
            double now = EditorApplication.timeSinceStartup;
            if (deadline == 0) deadline = now + 50;
            Check(now < deadline, "Timed out waiting for scene or gameplay.");
            switch (step)
            {
                case 0:
                    module = UnityEngine.Object.FindObjectOfType<CulturalRoamingModule>();
                    zone = UnityEngine.Object.FindObjectOfType<BuddhistPrayerZone>();
                    pagoda = UnityEngine.Object.FindObjectOfType<PagodaFortuneInteraction>();
                    if (!module || !module.ChineseScore || !zone || !zone.Presentation || !pagoda) return;
                    module.GetComponent<ChineseSimulatorGrounding>().enabled = false;
                    var travel = (System.Collections.IEnumerator)typeof(CulturalRoamingModule).GetMethod("Travel", Private)
                        .Invoke(module, new object[] { true, true });
                    module.StartCoroutine(travel);
                    step++;
                    break;
                case 1:
                    if (!module.InChinese || module.IsTravelling) return;
                    module.ChineseGuide.Close();
                    typeof(ChineseScoreManager).GetProperty("Elapsed").SetValue(module.ChineseScore, 18f);
                    AuditProps();
                    Place(zone.transform.position);
                    next = now + .65;
                    step++;
                    break;
                case 2:
                    if (now < next) return;
                    Check(zone.PlayerInside && !zone.GestureActive, "Entering the hall must not start prayer.");
                    CheckHud();
                    Snapshot();
                    startKarma = module.ChineseScore.Karma;
                    practice = zone.Presentation;
                    Check(practice.Begin(), "Could not start hall practice.");
                    next = now + .45;
                    step++;
                    break;
                case 3:
                    if (now < next) return;
                    Check(practice.CurrentStage == "合十" && practice.CompletedBows == 0, "Waiting advanced prayer.");
                    ExerciseBows(1.65f);
                    Check(!practice.IsActive && practice.CompletedBows == 3 && practice.CompletedRituals == 1, "Three player bows did not complete.");
                    Check(module.ChineseScore.Morning && module.ChineseScore.Karma == startKarma + 15f, "Morning prayer points changed.");
                    CheckRig();
                    Place(pagoda.prayerAnchor.position);
                    next = now + .5;
                    step++;
                    break;
                case 4:
                    if (now < next) return;
                    Check(pagoda.CurrentPhase == PagodaFortuneInteraction.Phase.AwaitPrayer &&
                        !pagoda.cylinder.GetComponent<XRGrabInteractable>().enabled, "Pagoda starts or unlocks on entry.");
                    Snapshot();
                    typeof(PagodaFortuneInteraction).GetMethod("BeginPrayer", Private).Invoke(pagoda, null);
                    practice = (BuddhistDevotionPresentation)typeof(PagodaFortuneInteraction).GetField("presentation", Private).GetValue(pagoda);
                    Check(practice.IsActive, "Pagoda practice did not start.");
                    step++;
                    break;
                case 5:
                    ExerciseBows(1.18f, cancel: true);
                    Check(!practice.IsActive && practice.CompletedRituals == 0, "Cancel awarded completion.");
                    CheckRig();
                    next = now + .22;
                    step++;
                    break;
                case 6:
                    if (now < next) return;
                    Check(pagoda.CurrentPhase == PagodaFortuneInteraction.Phase.AwaitPrayer &&
                        !pagoda.cylinder.GetComponent<XRGrabInteractable>().enabled, "Cancel unlocked the cylinder.");
                    typeof(PagodaFortuneInteraction).GetMethod("BeginPrayer", Private).Invoke(pagoda, null);
                    step++;
                    break;
                case 7:
                    ExerciseBows(1.18f);
                    Check(!practice.IsActive && practice.CompletedRituals == 1, "Seated bows did not complete.");
                    next = now + .3;
                    step++;
                    break;
                case 8:
                    if (now < next) return;
                    Check(pagoda.CurrentPhase == PagodaFortuneInteraction.Phase.Ready &&
                        pagoda.cylinder.GetComponent<XRGrabInteractable>().enabled, "Completed pagoda bows did not unlock the cylinder.");
                    Check(module.ChineseScore.Karma == startKarma + 15f, "Pagoda bows incorrectly gave scheduled prayer points.");
                    CheckRig();
                    CheckAltar();
                    CheckArena();
                    next = now + .20;
                    step++;
                    break;
                case 9:
                    if (now < next) return;
                    var body = weapon.Grab.GetComponent<Rigidbody>();
                    Check(!body.isKinematic && body.useGravity && body.collisionDetectionMode == CollisionDetectionMode.ContinuousDynamic,
                        "Dropped sword did not return to collision and gravity.");
                    var arena = module.GetComponent<ArenaDuel>();
                    var guardian = UnityEngine.Object.FindObjectOfType<BronzeGuardian>();
                    Check(guardian && guardian.GetComponentsInChildren<SkinnedMeshRenderer>().First(x=>x.enabled).sharedMesh.name == "Shaolin Guardian | authored bronze monk",
                        "The independent bronze mesh was not installed.");
                    Check(guardian.CurrentForm == BronzeGuardian.Form.Mountain, "Initial guardian form.");
                    var damage = typeof(ArenaDuel).GetMethod("DamageMonk", Private);
                    damage.Invoke(arena, new object[] {18f});
                    Check(arena.MonkEnergy == 70 && guardian.CurrentForm == BronzeGuardian.Form.Wind, "70% transition.");
                    damage.Invoke(arena, new object[] {35f});
                    Check(arena.MonkEnergy == 35 && guardian.CurrentForm == BronzeGuardian.Form.Awakened, "35% transition.");
                    Finish("PASS: altar front and side approaches, Bronze Guardian mesh and both phase changes. No automatic prayer. Standing and seated three-bow cycles passed. A spam, triggers alone, nodding and tracking loss gave no steps. Both hands aligned with wrists fixed. Relaxed controller angles, anchored guide, brief jitter tolerance, gentle bows, no rising while bowed, guide through release and tracking loss, and cancellation passed. Morning Karma +15, pagoda unlock on completion only. HUD fields and viewport, sword sweep, impact damage, release gravity and Chinese route renderer/support checkpoints passed.");
                    break;
            }
        }
        catch (Exception error) { Finish($"FAIL at step {step}: {error}"); }
    }

    static void Place(Vector3 floor)
    {
        module.origin.MoveCameraToWorldLocation(floor + Vector3.up * module.origin.CameraInOriginSpaceHeight);
        Physics.SyncTransforms();
    }

    static void Snapshot()
    {
        offset = module.origin.CameraFloorOffsetObject.transform;
        position = offset.localPosition;
        rotation = offset.localRotation;
        inputs = module.origin.GetComponentsInChildren<Behaviour>(true).Where(x => x is XRBaseInteractor || x is LocomotionProvider).ToArray();
        enabled = inputs.Select(x => x.enabled).ToArray();
        hands = module.origin.GetComponentsInChildren<Transform>(true)
            .Where(t => t.name == "Left Virtual Hand" || t.name == "Right Virtual Hand").ToArray();
        handPoses = hands.Select(t => new Pose(t.localPosition, t.localRotation)).ToArray();
    }

    static void CheckRig()
    {
        Check(Vector3.Distance(offset.localPosition, position) < .001f &&
            Quaternion.Angle(offset.localRotation, rotation) < .01f, "Prayer moved the tracking offset.");
        Check(inputs.Select(x => x.enabled).SequenceEqual(enabled), "Prayer changed input state.");
        Check(hands.Length == 2, "Virtual hand models missing.");
        for (int i = 0; i < hands.Length; i++)
            Check(Vector3.Distance(hands[i].localPosition, handPoses[i].position) < .001f &&
                Quaternion.Angle(hands[i].localRotation, handPoses[i].rotation) < .05f, "Prayer moved a virtual hand.");
    }

    static void ExerciseBows(float height, bool cancel = false)
    {
        var hmd = InputSystem.GetDevice<XRSimulatedHMD>();
        var left = HandDevice.leftHand as XRSimulatedController;
        var right = HandDevice.rightHand as XRSimulatedController;
        Check(hmd != null && left != null && right != null, "Missing simulated XR devices.");
        var visuals = module.origin.GetComponent<ControllerHandVisuals>();
        var animate = typeof(ControllerHandVisuals).GetMethod("UpdateFingers", Private);
        var bones = hands.SelectMany(hand => hand.GetComponentsInChildren<Transform>(true)).ToArray();
        var rest = bones.ToDictionary(bone => bone, bone => new Pose(bone.localPosition, bone.localRotation));
        void CheckPose(bool extended)
        {
            foreach (var bone in bones)
            {
                Check(Vector3.Distance(bone.localPosition, rest[bone].position) < .0001f, "Guide moved " + bone.name);
                if (!extended || bone.name.EndsWith("Wrist") || hands.Contains(bone))
                    Check(Quaternion.Angle(bone.localRotation, rest[bone].rotation) < .06f, "Unexpected rotation on " + bone.name);
            }
            if (!extended) return;
            foreach (var prefix in new[] { "L_", "R_" })
            {
                Transform Find(string name) => bones.First(b => b.name == prefix + name);
                var palm = Find("MiddleProximal").position - Find("Wrist").position;
                foreach (var finger in new[] { "Index", "Middle", "Ring", "Little" })
                {
                    var direction = Find(finger + "Tip").position - Find(finger + "Proximal").position;
                    float angle = Vector3.Angle(direction, palm);
                    Check(angle < 8f, $"Guide failed to align {prefix}{finger} ({angle} degrees).");
                }
            }
        }
        var read = typeof(BuddhistDevotionPresentation).GetMethod("ReadPractice", Private);
        var guide = typeof(BuddhistDevotionPresentation).GetField("palmGuide", Private);
        bool Visible() => guide.GetValue(practice) is GameObject g && g.activeInHierarchy &&
            g.GetComponentsInChildren<SkinnedMeshRenderer>().Length == 2;

        void Sample(int frames, float spacing = .11f, float drop = 0, float angle = 0,
            float handsDown = 0, bool leftTrigger = false, bool rightTrigger = false,
            bool lostHand = false, bool lostHead = false, bool pressA = false, bool facing = true, bool leftOnly = false, bool matchGuide = false, bool comfortableGrip = false, float lateralOffset = 0)
        {
            var head = new XRSimulatedHMDState {
                devicePosition = Vector3.up * (height - drop), deviceRotation = Quaternion.Euler(angle, 0, 0),
                isTracked = !lostHead, trackingState = lostHead ? 0 : 3
            };
            var hand = new XRSimulatedControllerState {
                devicePosition = new Vector3(-spacing / 2, height - .24f - handsDown, .36f),
                deviceRotation = Quaternion.LookRotation(Vector3.up, facing ? Vector3.left : Vector3.right), isTracked = true, trackingState = lostHand ? 2 : 3,
                trigger = leftTrigger ? 1 : 0
            };
            InputState.Change(hmd, head);
            var trackingSpace = module.origin.CameraFloorOffsetObject.transform;
            void PlaceVisual(Transform tracker, Vector3 point, Quaternion turn) =>
                tracker.SetPositionAndRotation(trackingSpace.TransformPoint(point),trackingSpace.rotation*turn);
            PlaceVisual(module.origin.Camera.transform, head.devicePosition, head.deviceRotation);
            if (leftOnly || matchGuide)
            {
                hand.devicePosition = new Vector3(-.084f,height-.335f,.43f);
                hand.deviceRotation = Quaternion.LookRotation(new Vector3(.11f,1,.38f),new Vector3(-1,.46f,.05f));
            }
            if(comfortableGrip)hand.deviceRotation=Quaternion.Euler(25,40,35);
            hand.devicePosition.x+=lateralOffset;
            InputState.Change(left, hand);
            PlaceVisual(visuals.transform.GetComponentsInChildren<Transform>().First(x => x.name == "Left Controller"),
                hand.devicePosition,hand.deviceRotation);
            hand.devicePosition = new Vector3(leftOnly ? .36f : matchGuide ? .084f : spacing/2,
                matchGuide ? height-.30f : height-.24f-handsDown,.36f);
            hand.deviceRotation = comfortableGrip ? Quaternion.Euler(20,-30,-25) : Quaternion.LookRotation(Vector3.up, Vector3.right);
            hand.devicePosition.x+=lateralOffset;
            hand.trackingState = 3;
            hand.trigger = rightTrigger ? 1 : 0;
            PlaceVisual(visuals.transform.GetComponentsInChildren<Transform>().First(x => x.name == "Right Controller"),hand.devicePosition,hand.deviceRotation);
            for (int i = 0; i < frames; i++)
            {
                bool primary = pressA && i % 2 == 0;
                InputState.Change(right, hand.WithButton(ControllerButton.PrimaryButton, primary));
                if (primary) Check(!practice.Begin(), "A restarted an active prayer.");
                read.Invoke(practice, new object[] { false, .02f });
                animate.Invoke(visuals, new object[] { .02f });
            }
        }

        Sample(25, .45f, pressA: true);
        Check(practice.CurrentStage == "合十" && !Visible(), "A alone advanced prayer.");
        Sample(1, .45f, leftTrigger: true, rightTrigger: true);
        Check(Visible(), "Dual trigger guide did not appear immediately.");
        Sample(12, .45f);
        Check(Visible() && practice.CurrentStage == "合十", "Guide disappeared on trigger release.");
        CheckPose(true);
        bool IsAligned(string side)
        {
            var hint = (Transform)typeof(BuddhistDevotionPresentation).GetField(side + "Guide", Private).GetValue(practice);
            var props = new MaterialPropertyBlock();
            hint.GetComponentInChildren<SkinnedMeshRenderer>().GetPropertyBlock(props);
            return props.GetFloat("_Aligned") > .5f;
        }
        Sample(20,leftOnly:true);
        Check(IsAligned("left") && !IsAligned("right") && practice.CurrentStage == "合十",
            "One aligned hand should glow on its own without advancing.");
        Sample(20, .45f, facing: false);
        Check(practice.CurrentStage == "合十", "Separated hands counted as a join.");
        var guideRoot=((GameObject)guide.GetValue(practice)).transform;
        var guidePosition=guideRoot.localPosition;
        var guideRotation=guideRoot.localRotation;
        Sample(3,.45f,drop:.03f,angle:22);
        Check(Vector3.Distance(guideRoot.localPosition,guidePosition)<.001f && Quaternion.Angle(guideRoot.localRotation,guideRotation)<.1f,
            "The guide chased the player's moving head.");
        Sample(10, .45f, lostHand: true);
        Check(Visible(), "Tracking interruption hid the demonstration.");
        if (cancel)
        {
            Sample(10, .45f, leftTrigger: true, rightTrigger: true);
            CheckPose(true);
            read.Invoke(practice, new object[] { true, .02f });
            Check(!Visible(), "Cancel left the guide visible.");
            animate.Invoke(visuals, new object[] { .2f });
            CheckPose(false);
            return;
        }

        for (int bow = 0; bow < 3; bow++)
        {
            Sample(18, lostHand: true);
            Sample(8, matchGuide:true, comfortableGrip:true);
            Check(practice.CurrentStage == "合十", "Hand tracking loss accumulated time.");
            Check(IsAligned("left") && IsAligned("right"), "Guide did not recognize slightly offset palms.");
            Sample(2,matchGuide:true,comfortableGrip:true,lateralOffset:.30f);
            Check(practice.CurrentStage=="合十","Brief guide miss completed the join.");
            Sample(6, matchGuide:true, comfortableGrip:true);
            Check(practice.CurrentStage == "鞠躬" && Visible(), "Relaxed controller angles or a brief tracked jitter prevented joining.");
            Sample(20, angle: 36, pressA: true);
            CheckPose(true);
            Sample(20, drop: .10f, angle: 20, handsDown: .08f, lostHead: true);
            Check(practice.CurrentStage == "鞠躬", "Nod or lost headset counted as bow.");
            Sample(14, drop: .06f, angle: 10, handsDown: .045f,comfortableGrip:true);
            Check(practice.CurrentStage == "起身", "Gentle bow failed.");
            Sample(18,drop:.06f,angle:10,handsDown:.045f);
            Check(practice.CompletedBows==bow,"Remaining bowed was accepted as standing up.");
            Sample(20, lostHand: true);
            Check(practice.CompletedBows == bow, "Lost hand counted as rising.");
            Sample(17);
            Check(practice.CompletedBows == bow + 1, "Rise failed to finish bow.");
            Check(Visible() == (bow < 2), "Guide must persist until the last rise and then disappear.");
            animate.Invoke(visuals, new object[] { .2f });
            CheckPose(bow < 2);
        }
    }

    static void CheckHud()
    {
        var camera = module.origin.Camera;
        var hud = (RectTransform)camera.transform.Find("Cultural Roaming HUD");
        Check(hud && hud.GetComponentInChildren<TMP_Text>().text == "CHINESE TRACK", "Missing Chinese HUD.");
        var values = hud.Find("Values").GetComponent<TMP_Text>().text;
        Check(values.Contains("TIME") && values.Contains("REMAIN") && values.Contains("KARMA") && values.Contains("QI"), "HUD lost readouts.");
        var corners = new Vector3[4];
        hud.GetWorldCorners(corners);
        foreach (var corner in corners)
        {
            var p = camera.WorldToViewportPoint(corner);
            Check(p.z > 0 && p.x > .04f && p.x < .96f && p.y > .04f && p.y < .96f, $"HUD corner {p} outside safe view.");
        }
    }

    static void CheckAltar()
    {
        var table = GameObject.Find("chinese_commode (1)");
        var top = table.GetComponents<BoxCollider>().Where(c => c.enabled && !c.isTrigger)
            .OrderByDescending(c => c.bounds.max.y).First();
        var fish = GameObject.Find("muyu").GetComponentInChildren<Renderer>().bounds;
        Check(Mathf.Abs(fish.min.y - top.bounds.max.y) < .035f, "Wooden fish does not rest on the altar.");
        var player = module.origin.GetComponent<CharacterController>();
        var probe = new GameObject("Altar approach test") { layer = player.gameObject.layer };
        try
        {
            var cc = probe.AddComponent<CharacterController>();
            cc.height = 1.7f;
            cc.center = Vector3.up * .85f;
            cc.radius = player.radius;
            cc.skinWidth = player.skinWidth;
            cc.stepOffset = player.stepOffset;
            foreach (var outward in new[] {Vector3.back, Vector3.left, Vector3.right})
            {
                var edge = top.bounds.center + Vector3.Scale(outward, top.bounds.extents);
                probe.transform.position = new Vector3(edge.x, .04f, edge.z) + outward * (cc.radius+.48f);
                Physics.SyncTransforms();
                for(int i=0;i<50;i++) cc.Move(-outward*.024f);
                float gap = Vector3.Dot(probe.transform.position-edge,outward);
                Check(gap >= cc.radius-cc.skinWidth-.03f && gap < cc.radius+.15f,
                    $"Altar approach {outward} stopped at {gap} m, radius {cc.radius}.");
            }
        }
        finally { UnityEngine.Object.Destroy(probe); }
    }

    static void CheckArena()
    {
        var duel = module.GetComponent<ArenaDuel>();
        weapon = module.GetComponent<ArenaSwordInteraction>();
        var blade = weapon.Grab.GetComponent<ArenaBladeContact>();
        Check(blade && duel.OpponentBody, "Arena blade contact is not wired.");
        Vector3 centre = duel.OpponentBody.bounds.center;
        Vector3 bladeOffset = weapon.Blade.bounds.center - weapon.Grab.transform.position;
        Quaternion aim = weapon.Grab.transform.rotation;
        var from = new Pose(centre + Vector3.left * 2f - bladeOffset, aim);
        var to = new Pose(centre + Vector3.right * 2f - bladeOffset, aim);
        var sweep = typeof(ArenaBladeContact).GetMethod("ContactSweep", Private);
        object[] sample = { duel.OpponentBody, from, to, weapon.Grab.transform.lossyScale, default(Pose), default(Vector3), false };
        sweep.Invoke(blade, sample);
        Check((bool)sample[6], "A fast swing crossed the entire monk without contact.");
        var stop = (Pose)sample[4];
        Check(stop.position.x < to.position.x - 1.5f, $"Sword did not stop before passing through: {stop.position}");
        sample[2] = new Pose(from.position + Vector3.up * .12f, aim);
        sweep.Invoke(blade, sample);
        Check(!(bool)sample[6], "A swing beside the monk was blocked.");
        Place(new Vector3(553f, 6.37f, -36f));
        var hand = module.origin.GetComponentsInChildren<XRDirectInteractor>().First();
        var manager = weapon.Grab.interactionManager;
        manager.SelectEnter((IXRSelectInteractor)hand, (IXRSelectInteractable)weapon.Grab);
        Check(weapon.Grab.isSelected && duel.Active, "Picking up the sword did not start the duel.");
        typeof(ArenaDuel).GetMethod("HeldBladeContact", Private)
            .Invoke(duel, new object[] { centre, 2f, hand });
        Check(duel.MonkEnergy == 88f, "A valid blade strike did not award damage.");
        manager.SelectExit((IXRSelectInteractor)hand, (IXRSelectInteractable)weapon.Grab);

    }

    static void AuditProps()
    {
        var root = module.chineseArea.transform.root;
        var camera = module.origin.Camera.transform;
        Vector3 previousEye = camera.position;
        var visibility = root.gameObject.AddComponent<QuestTrackVisibility>();
        visibility.Initialize(camera, module);
        var all = root.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.enabled && r.gameObject.activeInHierarchy).ToArray();
        var checkpoints = new[]
        {
            module.chineseSpawn.position, new Vector3(500, 0, 4), zone.transform.position,
            new Vector3(480, 1, 4), new Vector3(522, 0, 4), new Vector3(528, 3, -32),
            new Vector3(547, 6.37f, -36), pagoda.prayerAnchor.position
        };
        var notes = new List<string> { $"Distance-managed meshes: {visibility.ManagedRendererCount}" };
        foreach (var checkpoint in checkpoints)
        {
            Place(checkpoint);
            visibility.Refresh();
            int left = all.Count(r => !r.forceRenderingOff);
            notes.Add($"{checkpoint}: {left}/{all.Length} meshes within rendering range");
            Check(left > 0 && left < all.Length, "Distance visibility did not filter the Chinese route.");
        }
        string[] tokens = { "Stool", "Bench", "Vase", "Incense", "Penjing", "Horse Sculpture", "Ceramic Bowl",
            "Stone Table", "Bookshelf", "Food", "Mallet", "Pagoda offering table", "Resting bamboo slip",
            "Plum Blossom", "street lamp", "route lamp", "Fisherman", "Chinese Lantern",
            "Cold Noodles", "Banquet Sword", "fortune-stick cylinder" };
        foreach (var prop in root.GetComponentsInChildren<Transform>(true))
        {
            if (!prop.gameObject.activeInHierarchy || !tokens.Any(prop.name.Contains)) continue;
            var meshes = prop.GetComponentsInChildren<Renderer>().Where(r => r.enabled).ToArray();
            if (meshes.Length == 0) continue;
            var b = meshes[0].bounds;
            foreach (var mesh in meshes.Skip(1)) b.Encapsulate(mesh.bounds);
            var hits = Physics.RaycastAll(b.center, Vector3.down, Mathf.Max(3f, b.extents.y + 3f), ~0, QueryTriggerInteraction.Ignore)
                .Where(hit => !hit.transform.IsChildOf(prop) && hit.point.y <= b.min.y + .10f).OrderBy(hit => hit.distance).ToArray();
            string support = hits.Length > 0 ? $"{hits[0].transform.name}; gap={b.min.y - hits[0].point.y:F3}" : "no collider below";
            notes.Add($"{prop.name} {b.center.ToString("F3")} bottom={b.min.y:F3}: {support}");
            if (prop.name.StartsWith("CTI Incense Burner ") && !prop.name.EndsWith(".Shape") ||
                prop.name.StartsWith("DragonVase") || prop.name.StartsWith("Resting bamboo slip") ||
                prop.name == "Dragon Incense Urn - Hall Centre" || prop.name.StartsWith("231117_Cold Noodles"))
                Check(hits.Length > 0 && Mathf.Abs(b.min.y - hits[0].point.y) < .015f,
                    $"Missing support for {prop.name}: {support}");
        }
        File.WriteAllLines("Library/CulturalRoaming/chinese-route-audit.txt", notes);
        module.origin.MoveCameraToWorldLocation(previousEye);
        UnityEngine.Object.Destroy(visibility);
    }

    static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    static void Finish(string result)
    {
        File.WriteAllText(Path + ".result", result);
        SessionState.SetBool(Key, false);
        EditorApplication.isPlaying = false;
        if (Application.isBatchMode) EditorApplication.delayCall += () => EditorApplication.Exit(result.StartsWith("PASS") ? 0 : 1);
    }

}
