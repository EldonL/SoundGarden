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
            ball = Shape("Soft ball", PrimitiveType.Sphere, Vector3.zero, Vector3.one * .105f, new Color32(255, 98, 36, 255)).AddComponent<Rigidbody>();
            ball.mass = .22f;
            ball.interpolation = RigidbodyInterpolation.Interpolate;
            ball.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            score = Label("", new(0, 1.53f, 1.38f), .012f);
            Label("Pinch to grab. Toss to knock down cups.\nPush Reset to play again.", new(0, 1.67f, 1.38f), .005f);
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
            if (hands != null && hands.running)
            {
                Track(hands.leftHand, 0);
                Track(hands.rightHand, 1);
            }
            else CancelTracking();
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

        void Track(XRHand hand, int id)
        {
            if (!hand.isTracked || !hand.GetJoint(XRHandJointID.IndexTip).TryGetPose(out var finger)
                || !hand.GetJoint(XRHandJointID.ThumbTip).TryGetPose(out var thumb))
            {
                if (owner == id) NewBall();
                closed[id] = true;
                touching[id] = -1;
                return;
            }
            var space = eye.parent;
            Vector3 tip = space ? space.TransformPoint(finger.position) : finger.position;
            Vector3 pad = space ? space.TransformPoint(thumb.position) : thumb.position;
            Vector3 pinch = (tip + pad) * .5f;
            float distance = Vector3.Distance(tip, pad);
            bool down = distance < (closed[id] ? .044f : .026f);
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
                    velocity = Vector3.ClampMagnitude((pinch - first.point) / Mathf.Max(.035f, Time.time - first.time), 6);
                }
                if (assist && Vector3.Dot(velocity, transform.forward) > .35f)
                {
                    const float flight = .32f;
                    Vector3 target = transform.TransformPoint(new(0, 1.02f, 1.28f));
                    velocity = Vector3.Lerp(velocity, (target - pinch) / flight - Physics.gravity * flight * .5f, .72f);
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
                return;
            }
            touching[id] = contact;
            if (owner < 0 && select && Vector3.Distance(pinch, ball.position) < .135f)
            {
                owner = id;
                ball.isKinematic = true;
                ball.detectCollisions = false;
                ball.position = pinch;
                history.Clear();
            }
        }

        void CancelTracking()
        {
            if (owner >= 0 && ball) NewBall();
            closed[0] = closed[1] = true;
        }
        void OnApplicationPause(bool paused) { if (paused) CancelTracking(); }
    }

}