using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Hands;

namespace CupTossGameTesting
{

    public sealed class CupTossGame : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (SceneManager.GetActiveScene().path == "Assets/_PicoSpaceProgram/Scenes/CupToss.unity")
                new GameObject("Cup Toss").AddComponent<CupTossGame>();
        }

        readonly Rigidbody[] cups = new Rigidbody[6];
        readonly bool[] tipped = new bool[6];
        readonly Renderer[] buttons = new Renderer[3];
        readonly List<XRHandSubsystem> systems = new();
        readonly bool[] closed = { true, true };
        readonly int[] touching = { -1, -1 };
        readonly Queue<(float time, Vector3 point)> history = new();
        readonly Color ink = new Color32(17, 31, 66, 255), mint = new Color32(36, 229, 186, 255);
        Rigidbody ball;
        Material ballMaterial;
        readonly Color orange = new Color32(255, 98, 36, 255);
        readonly float[] aimUntil = { -1f, -1f };
        readonly float[] pinchGap = new float[2];
        readonly bool[] needsOpen = { true, true };
        readonly TextMesh[] handRows = new TextMesh[2];
        TextMesh trackingHeader;
        float nextPanelUpdate;
        int displayedOwner = -2;
        bool highlighted;
        Material shapeMaterial;
        TextMesh score, assistLabel;
        Transform eye;
        int owner = -1, points;
        float cooldown, nextSearch, celebration;
        bool assist = true;
        XRHandSubsystem hands;
        const float Deck = .82f;

        GameObject Shape(string title, PrimitiveType type, Vector3 pos, Vector3 size, Color color)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = title;
            go.transform.SetParent(transform, false);
            go.transform.localPosition = pos;
            go.transform.localScale = size;
            var renderer = go.GetComponent<Renderer>();
            if (shapeMaterial) renderer.sharedMaterial = shapeMaterial;
            renderer.material.color = color;
            return go;
        }

        TextMesh Label(string message, Vector3 where, float scale)
        {
            var go = new GameObject("Label");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = where;
            var text = go.AddComponent<TextMesh>();
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.fontSize = 64;
            text.characterSize = scale;
            text.text = message;
            return text;
        }

        System.Collections.IEnumerator Start()
        {
            while (!Camera.main) yield return null;
            eye = Camera.main.transform;
            yield return null;
#if UNITY_ANDROID && !UNITY_EDITOR
        var xrCamera = eye.GetComponent<Camera>();
        xrCamera.clearFlags = CameraClearFlags.SolidColor;
        xrCamera.backgroundColor = Color.clear;
        xrCamera.allowHDR = false;
        xrCamera.GetUniversalAdditionalCameraData().renderPostProcessing = false;
        ByteDance.PICO.XR.PXR_Manager.EnableVideoSeeThrough = true;
#endif
            shapeMaterial = Resources.Load<Material>("CupTossMaterial");
            if (!shapeMaterial || !shapeMaterial.shader.isSupported)
                Debug.LogError("CupToss: URP Unlit material missing or unsupported.");
#if UNITY_EDITOR
            if (!UnityEngine.XR.XRSettings.isDeviceActive)
            {
                eye.root.gameObject.SetActive(false);
                var preview = new GameObject("Desktop preview", typeof(Camera), typeof(AudioListener));
                preview.tag = "MainCamera";
                eye = preview.transform;
                eye.position = new Vector3(0, 1.35f, -.5f);
                eye.rotation = Quaternion.Euler(14, 0, 0);
                Camera.main.clearFlags = CameraClearFlags.SolidColor;
                Camera.main.backgroundColor = new Color32(32, 53, 79, 255);
            }
#endif
            transform.SetPositionAndRotation(eye.position - Vector3.up * 1.35f,
                Quaternion.Euler(0, eye.eulerAngles.y, 0));
#if UNITY_EDITOR
            if (eye.name == "Desktop preview") transform.position = Vector3.zero;
#endif
            var lightSource = new GameObject("Key light").AddComponent<Light>();
            lightSource.transform.SetParent(transform, false);
            lightSource.type = LightType.Directional;
            lightSource.transform.localRotation = Quaternion.Euler(48, -35, 0);
            lightSource.intensity = 1.5f;
            Shape("Tray", PrimitiveType.Cube, new(0, Deck - .025f, .96f), new(1.24f, .05f, 1.48f), ink);
            Shape("Trim", PrimitiveType.Cube, new(0, Deck - .029f, .218f), new(1.24f, .012f, .006f), mint);
            Color[] palette = { new Color32(254, 80, 93, 255), mint, new Color32(255, 174, 35, 255) };
            for (int i = 0; i < 6; i++)
            {
                var cup = Shape("Cup " + (i + 1), PrimitiveType.Cylinder, Vector3.zero, new(.129f, .085f, .129f), palette[i % 3]);
                cup.GetComponent<Collider>().enabled = false;
                var box = cup.AddComponent<BoxCollider>();
                box.size = new(.94f, 2, .94f);
                var rim = Shape("Rim", PrimitiveType.Cylinder, Vector3.zero, new(.136f, .006f, .136f), Color.white);
                rim.GetComponent<Collider>().enabled = false;
                rim.transform.SetParent(cup.transform, true);
                rim.transform.localRotation = Quaternion.identity;
                rim.transform.localPosition = new(0, .9f, 0);
                cups[i] = cup.AddComponent<Rigidbody>();
                cups[i].mass = .055f;
                cups[i].interpolation = RigidbodyInterpolation.Interpolate;
            }
            ball = Shape("Soft ball", PrimitiveType.Sphere, Vector3.zero, Vector3.one * .105f, orange).AddComponent<Rigidbody>();
            ballMaterial = ball.GetComponent<Renderer>().material;
            ball.mass = .22f;
            ball.interpolation = RigidbodyInterpolation.Interpolate;
            ball.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            score = Label("", new(0, 1.53f, 1.38f), .012f);
            CreateTrackingPanel();
            Label("Point at the ball. Pinch when yellow.\nToss and release. Push Reset to replay.", new(0, 1.67f, 1.38f), .005f);
            for (int i = 0; i < 3; i++)
            {
                Vector3 p = new((i - 1) * .19f, .765f, .32f);
                buttons[i] = Shape("Control", PrimitiveType.Cube, p, new(.178f, .076f, .018f), ink).GetComponent<Renderer>();
                buttons[i].GetComponent<Collider>().enabled = false;
                var label = Label(i == 0 ? "Reset" : i == 1 ? "New Ball" : "Assist ON", p - Vector3.forward * .012f, .0046f);
                if (i == 2) assistLabel = label;
            }
            ResetRound();
            Debug.Log("CupToss ready");
        }

        void Place(Rigidbody body, Vector3 p)
        {
            body.isKinematic = false;
            body.linearVelocity = body.angularVelocity = Vector3.zero;
            body.position = transform.TransformPoint(p);
            body.rotation = transform.rotation;
        }

        void NewBall()
        {
            aimUntil[0] = aimUntil[1] = -1f;
            owner = -1;
            history.Clear();
            ball.detectCollisions = true;
            Place(ball, new(0, Deck + .057f, .43f));
        }

        void ResetRound()
        {
            points = 0;
            celebration = 0;
            score.text = "CUP TOSS    0 / 6";
            int i = 0;
            for (int row = 0; row < 3; row++)
                for (int col = 0; col < 3 - row; col++, i++)
                {
                    tipped[i] = false;
                    Place(cups[i], new((col - 1 + row * .5f) * .143f, Deck + .086f + row * .172f, 1.28f));
                }
            NewBall();
        }

        void CreateTrackingPanel()
        {
            var panel = new GameObject("Hand diagnostics").transform;
            panel.SetParent(transform, false);
            panel.localPosition = new Vector3(-.83f, 1.45f, 1.38f);
            panel.localRotation = Quaternion.LookRotation(panel.localPosition - Vector3.up * 1.35f);
            var back = Shape("Diagnostics background", PrimitiveType.Cube, Vector3.zero,
                new Vector3(.84f, .35f, .01f), ink);
            back.GetComponent<Collider>().enabled = false;
            back.transform.SetParent(panel, false);

            TextMesh Line(float y, float size)
            {
                var line = Label("", new Vector3(-.385f, y, -.009f), size);
                line.transform.SetParent(panel, false);
                line.anchor = TextAnchor.MiddleLeft;
                line.alignment = TextAlignment.Left;
                return line;
            }
            trackingHeader = Line(.117f, .006f);
            handRows[0] = Line(.037f, .0053f);
            handRows[1] = Line(-.037f, .0053f);
            var help = Line(-.118f, .0045f);
            help.text = "Pinch below 3.5 cm  /  Open to 5.2 cm";
            help.color = new Color32(175, 199, 240, 255);
        }

        void UpdateTrackingPanel()
        {
            // Throttle text allocations, but show grabs and releases immediately.
            if (Time.unscaledTime < nextPanelUpdate && displayedOwner == owner) return;
            nextPanelUpdate = Time.unscaledTime + .1f;
            displayedOwner = owner;
            bool running = hands != null && hands.running;
            trackingHeader.text = !running ? "XR HANDS  /  OFFLINE" :
                owner == 0 ? "BALL  /  LEFT HAND" : owner == 1 ? "BALL  /  RIGHT HAND" : "BALL  /  FREE";
            trackingHeader.color = running ? mint : Color.yellow;
            for (int i = 0; i < 2; i++)
            {
                string side = i == 0 ? "Left" : "Right";
                var row = handRows[i];
                row.color = Color.white;
                if (!running || pinchGap[i] < 0)
                {
                    row.text = side + (!running ? "   No XR data" :
                        pinchGap[i] == -1f ? "   Not tracked" : "   Missing fingertip data");
                    continue;
                }
                bool aimed = owner < 0 && Time.time <= aimUntil[i];
                string gesture = needsOpen[i] ? "Open first" : closed[i] ? "Pinched" : "Open";
                string target = owner == i ? "Held" : owner >= 0 ? "Busy" : aimed ? "On ball" : "Off ball";
                row.color = owner == i ? mint : aimed ? Color.yellow : Color.white;
                row.text = $"{side}   {pinchGap[i] * 100:F1} cm   {gesture}   {target}";
            }
        }

        void Update()
        {
            if (!ball) return;
#if UNITY_EDITOR
            var keys = UnityEngine.InputSystem.Keyboard.current;
            if (keys != null && owner < 0)
            {
                if (keys.rKey.wasPressedThisFrame) ResetRound();
                if (keys.nKey.wasPressedThisFrame) NewBall();
                if (keys.spaceKey.wasPressedThisFrame)
                {
                    NewBall();
                    float aim = (keys.rightArrowKey.isPressed ? 1 : 0) - (keys.leftArrowKey.isPressed ? 1 : 0);
                    const float flight = .28f;
                    var target = transform.TransformPoint(new(.14f * aim, .94f, 1.28f));
                    ball.linearVelocity = (target - ball.position) / flight - Physics.gravity * flight * .5f;
                }
            }
#endif
            if ((hands == null || !hands.running) && Time.time >= nextSearch)
            {
                nextSearch = Time.time + 1;
                SubsystemManager.GetSubsystems(systems);
                hands = systems.Find(s => s.running);
            }
            foreach (var b in buttons) b.material.color = ink;
            highlighted = false;
            if (hands != null && hands.running)
            {
                Track(hands.leftHand, 0);
                Track(hands.rightHand, 1);
            }
            else CancelTracking();
            UpdateTrackingPanel();
            ballMaterial.color = owner >= 0 ? mint : highlighted ? Color.yellow : orange;
            if (owner < 0 && (ball.position.y < transform.position.y - .3f || Vector3.Distance(ball.position, transform.position) > 4)) NewBall();
            for (int i = 0; i < 6; i++)
            {
                if (tipped[i] || (cups[i].transform.up.y > .55f && cups[i].position.y > transform.position.y + Deck - .12f)) continue;
                tipped[i] = true;
                points++;
                score.text = points == 6 ? "★  ALL SIX!  ★" : "CUP TOSS    " + points + " / 6";
                if (points == 6) celebration = Time.time + 2;
            }
            score.color = celebration > Time.time ? Color.Lerp(mint, Color.yellow, .5f + .5f * Mathf.Sin(Time.time * 10)) : Color.white;
        }

        // Use the fingertip's screen direction so webcam depth needn't match the ball.
        bool AimedAtBall(Vector3 point)
        {
            Vector3 offset = ball.position - eye.position;
            Vector3 direction = (point - eye.position).normalized;
            float along = Vector3.Dot(offset, direction);
            float tolerance = .065f + .055f * along;
            return along > 0 && along < 2.5f && Vector3.Dot(direction, eye.forward) > 0
                && (offset - direction * along).sqrMagnitude <= tolerance * tolerance;
        }

        void Track(XRHand hand, int id)
        {
            if (!hand.isTracked || !hand.GetJoint(XRHandJointID.IndexTip).TryGetPose(out var finger)
                || !hand.GetJoint(XRHandJointID.ThumbTip).TryGetPose(out var thumb))
            {
                if (owner == id) NewBall();
                pinchGap[id] = hand.isTracked ? -2f : -1f;
                needsOpen[id] = true;
                closed[id] = true;
                aimUntil[id] = -1f;
                touching[id] = -1;
                return;
            }
            var space = eye.parent;
            Vector3 tip = space ? space.TransformPoint(finger.position) : finger.position;
            Vector3 pad = space ? space.TransformPoint(thumb.position) : thumb.position;
            Vector3 pinch = (tip + pad) * .5f;
            float distance = Vector3.Distance(tip, pad);
            pinchGap[id] = distance;
            bool down = distance < (closed[id] ? .052f : .035f);
            if (!down) needsOpen[id] = false;
            bool select = down && !closed[id];
            closed[id] = down;
            var ray = new Ray(eye.position, (pinch - eye.position).normalized);
            if (owner == id)
            {
                if (history.Count > 0 && Vector3.Distance(ball.position, pinch) > .22f) { NewBall(); return; }
                while (history.Count > 0 && Time.time - history.Peek().time > .115f) history.Dequeue();
                if (down)
                {
                    history.Enqueue((Time.time, pinch));
                    ball.position = pinch;
                    return;
                }
                Vector3 velocity = Vector3.zero;
                if (history.Count >= 2)
                {
                    var first = history.Peek();
                    // Ignore finger spread on release. Use the last closed pinch instead.
                    velocity = Vector3.ClampMagnitude((ball.position - first.point) / Mathf.Max(.035f, Time.time - first.time), 6);
                }
                float forward = Vector3.Dot(velocity, transform.forward);
                if (assist && (forward > .22f || (velocity.y > .38f && forward > -.15f)))
                {
                    Vector3 target = transform.TransformPoint(new(0, .98f, 1.28f));
                    Vector3 delta = target - ball.position;
                    float flight = Mathf.Clamp(delta.magnitude / 3f, .28f, .48f);
                    velocity = Vector3.Lerp(velocity, delta / flight - Physics.gravity * flight * .5f, .88f);
                }
                owner = -1;
                ball.isKinematic = false;
                ball.detectCollisions = true;
                ball.linearVelocity = Vector3.ClampMagnitude(velocity, 6);
                history.Clear();
                return;
            }
            int contact = -1;
            for (int i = 0; i < buttons.Length; i++)
            {
                var b = buttons[i];
                bool poke = b.bounds.SqrDistance(tip) < .0004f;
                bool hover = b.bounds.IntersectRay(ray);
                if (poke) contact = i;
                if (poke || hover) b.material.color = poke ? Color.magenta : mint;
                if (Time.time < cooldown || !(poke && touching[id] != i || hover && select)) continue;
                cooldown = Time.time + .4f;
                if (i == 0) ResetRound();
                else if (i == 1) NewBall();
                else { assist = !assist; assistLabel.text = assist ? "Assist ON" : "Assist OFF"; }
                touching[id] = contact;
                aimUntil[id] = -1f;
                return;
            }
            touching[id] = contact;
            if (owner >= 0) return;
            // Keep the target briefly while the finger curls toward the thumb.
            if (Vector3.Distance(pinch, ball.position) < .16f || AimedAtBall(tip) || AimedAtBall(pinch))
                aimUntil[id] = Time.time + .16f;
            if (Time.time > aimUntil[id]) return;
            if (!down) highlighted = true;
            if (select)
            {
                owner = id;
                aimUntil[0] = aimUntil[1] = -1f;
                ball.isKinematic = true;
                ball.detectCollisions = false;
                ball.position = pinch;
                history.Clear();
                history.Enqueue((Time.time, pinch));
            }
        }

        void CancelTracking()
        {
            if (owner >= 0 && ball) NewBall();
            closed[0] = closed[1] = true;
            needsOpen[0] = needsOpen[1] = true;
            aimUntil[0] = aimUntil[1] = -1f;
        }
        void OnApplicationPause(bool paused) { if (paused) CancelTracking(); }
    }

}
