using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CupTossGameTesting
{
    public sealed partial class CupTossGame
    {
        readonly Dictionary<Rigidbody, BoxCollider> kitchenTools = new();
        readonly Queue<GameObject> ingredients = new();
        Rigidbody knife, pepper;
        GameObject kitchenVisual;
        Transform pot;
        Vector3 waterCenter;
        Vector3 knifeBladeLocal;
        float potRadius;
        Vector3 lastPinch, lastBlade;
        Quaternion gestureRotation, toolRotation;
        float lastMotionTime, nextPepper;
        Vector3 previousShake;
        float lastShakeTime;

        void SetUpKitchen()
        {
            kitchenVisual = Resources.Load<GameObject>("KitchenVisual");
            knife = SetUpKitchenTool("KitchenKnife", .27f);
            if (knife) knifeBladeLocal = GetKnifeBladeCenter();
            pepper = SetUpKitchenTool("PepperShaker", .14f);
            var potObject = GameObject.Find("CookingPot");
            if (!potObject || !TryModelBounds(potObject.transform, out Bounds bounds)) return;
            pot = potObject.transform;
            FitModel(pot, bounds, .37f);
            Vector3 scale = pot.localScale;
            var location = new Vector3(-.36f, Deck, .78f);
            pot.position = transform.TransformPoint(location -
                Vector3.Scale(new Vector3(bounds.center.x, bounds.min.y, bounds.center.z), scale));
            pot.rotation = transform.rotation;
            potRadius = Mathf.Min(bounds.size.x * scale.x, bounds.size.z * scale.z) * .41f;
            waterCenter = pot.TransformPoint(new Vector3(bounds.center.x,
                Mathf.Lerp(bounds.min.y, bounds.max.y, .72f), bounds.center.z));
            CreateKitchenVisual("Water", waterCenter, new Vector3(potRadius * 2, .009f, potRadius * 2),
                new Color32(55, 168, 207, 255));
            CreateKitchenVisual("Water reflection", waterCenter + transform.TransformVector(new Vector3(-potRadius * .32f, .006f, -.02f)),
                new Vector3(potRadius * .63f, .002f, .015f), new Color32(160, 227, 241, 255));
        }

        Rigidbody SetUpKitchenTool(string objectName, float length)
        {
            var instance = GameObject.Find(objectName);
            if (!instance || !TryModelBounds(instance.transform, out Bounds bounds)) return null;
            FitModel(instance.transform, bounds, length);
            var box = instance.AddComponent<BoxCollider>();
            box.center = bounds.center;
            box.size = bounds.size;
            var body = instance.AddComponent<Rigidbody>();
            body.mass = .15f;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            kitchenTools.Add(body, box);
            return body;
        }

        static bool TryModelBounds(Transform root, out Bounds bounds)
        {
            bounds = default;
            bool initialized = false;
            foreach (var mesh in root.GetComponentsInChildren<MeshFilter>())
            {
                if (!mesh.sharedMesh) continue;
                Bounds local = mesh.sharedMesh.bounds;
                for (int corner = 0; corner < 8; corner++)
                {
                    Vector3 point = new Vector3((corner & 1) == 0 ? local.min.x : local.max.x,
                        (corner & 2) == 0 ? local.min.y : local.max.y,
                        (corner & 4) == 0 ? local.min.z : local.max.z);
                    point = root.InverseTransformPoint(mesh.transform.TransformPoint(point));
                    if (initialized) bounds.Encapsulate(point);
                    else { bounds = new Bounds(point, Vector3.zero); initialized = true; }
                }
            }
            return initialized;
        }

        static void FitModel(Transform model, Bounds bounds, float length)
        {
            float size = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
            if (size > .001f) model.localScale = Vector3.one * (length / size);
        }

        Vector3 KitchenOffset(Rigidbody item)
        {
            return item && kitchenTools.TryGetValue(item, out var collider)
                ? item.transform.TransformVector(collider.center) : Vector3.zero;
        }

        Rigidbody FindKitchenTarget(Rigidbody candidate, Vector3 pinch, System.Predicate<Vector3> targets)
        {
            float nearest = candidate ? (candidate.position + GrabOffset(candidate) - pinch).sqrMagnitude : float.MaxValue;
            foreach (var tool in kitchenTools.Keys)
            {
                Vector3 center = tool.position + KitchenOffset(tool);
                float distance = (center - pinch).sqrMagnitude;
                if (distance >= nearest || !targets(center)) continue;
                nearest = distance;
                candidate = tool;
            }
            return candidate;
        }

        void ResetKitchenTool(Rigidbody tool)
        {
            if (!tool) return;
            if (held == tool) EndGrab(Vector3.zero);
            var box = kitchenTools[tool];
            Vector3 scale = tool.transform.lossyScale;
            Vector3 spot = tool == knife ? new Vector3(.43f, Deck, .79f) : new Vector3(-.3f, Deck, .45f);
            spot.y -= box.center.y * scale.y - box.size.y * scale.y * .5f;
            spot.y += .006f;
            spot.x -= box.center.x * scale.x;
            spot.z -= box.center.z * scale.z;
            Place(tool, spot);
        }

        void ResetKitchen()
        {
            ResetKitchenTool(knife);
            ResetKitchenTool(pepper);
            while (ingredients.Count > 0) Destroy(ingredients.Dequeue());
        }

        void RecoverKitchenTools()
        {
            foreach (var tool in kitchenTools.Keys)
                if (held != tool && (tool.position.y < transform.position.y + Deck - .3f ||
                    (tool.position - transform.position).sqrMagnitude > 16f))
                    ResetKitchenTool(tool);
        }

        Vector3 BladePoint()
        {
            return knife.transform.TransformPoint(knifeBladeLocal);
        }

        Vector3 GetKnifeBladeCenter()
        {
            foreach (var mesh in knife.GetComponentsInChildren<MeshFilter>())
            {
                if (!mesh.sharedMesh || !mesh.TryGetComponent<MeshRenderer>(out var renderer)) continue;
                var materials = renderer.sharedMaterials;
                for (int i = 0; i < Mathf.Min(materials.Length, mesh.sharedMesh.subMeshCount); i++)
                {
                    if (!materials[i] || !materials[i].name.Contains("Steel")) continue;
                    var blade = mesh.sharedMesh.GetSubMesh(i).bounds;
                    if (blade.size.sqrMagnitude > .000001f)
                        return knife.transform.InverseTransformPoint(mesh.transform.TransformPoint(blade.center));
                }
            }
            var box = kitchenTools[knife];
            Vector3 size = box.size;
            Vector3 along = size.x >= size.y && size.x >= size.z ? Vector3.right * size.x :
                size.y >= size.z ? Vector3.up * size.y : Vector3.forward * size.z;
            return box.center + along * .26f;
        }

        void BeginKitchenGesture(Vector3 pinch, Quaternion rotation)
        {
            if (!held || !kitchenTools.ContainsKey(held)) return;
            lastPinch = pinch;
            gestureRotation = rotation;
            toolRotation = held.rotation;
            lastMotionTime = Time.time;
            lastBlade = held == knife ? BladePoint() : pinch;
            previousShake = Vector3.zero;
            lastShakeTime = float.NegativeInfinity;
        }

        void UpdateKitchenGesture(Vector3 pinch, Quaternion rotation)
        {
            if (!held || !kitchenTools.ContainsKey(held)) return;
            Quaternion space = eye.parent ? eye.parent.rotation : Quaternion.identity;
            held.rotation = space * rotation * Quaternion.Inverse(gestureRotation) *
                Quaternion.Inverse(space) * toolRotation;
            held.position = pinch - KitchenOffset(held);
            float dt = Time.time - lastMotionTime;
            if (dt > .0001f && dt < .15f && pot)
            {
                if (held == knife) TryChop(BladePoint(), dt);
                if (held == pepper) TrySeason(pinch, dt);
            }
            if (held == knife) lastBlade = BladePoint();
            lastPinch = pinch;
            lastMotionTime = Time.time;
        }

        void TryChop(Vector3 blade, float dt)
        {
            if (!carrot || !carrot.gameObject.activeInHierarchy) return;
            Vector3 sweep = blade - lastBlade;
            if (sweep.y > -.28f * dt) return;
            Bounds target = carrotCollider.bounds;
            target.Expand(.08f);
            if (!target.Contains(blade) &&
                (!target.IntersectRay(new Ray(lastBlade, sweep.normalized), out float hit) || hit > sweep.magnitude)) return;

            Vector3 center = target.center;
            carrot.gameObject.SetActive(false);
            for (int i = 0; i < 4; i++)
            {
                float offset = (i - 1.5f) * .025f;
                DropIngredient("Carrot piece", center + transform.right * offset, offset,
                    new Vector3(.042f, .027f, .033f), orange);
            }
        }

        void TrySeason(Vector3 pinch, float dt)
        {
            Vector3 movement = (pinch - lastPinch) / dt;
            if (movement.sqrMagnitude < .12f) return;
            Vector3 relative = pinch - waterCenter;
            var horizontal = Vector3.ProjectOnPlane(relative, Vector3.up);
            bool reversal = Time.time - lastShakeTime < .25f &&
                Vector3.Dot(movement.normalized, previousShake.normalized) < -.45f;
            previousShake = movement;
            lastShakeTime = Time.time;
            if (!reversal || Time.time < nextPepper || relative.y < .03f || relative.y > .48f ||
                horizontal.sqrMagnitude > potRadius * potRadius) return;
            nextPepper = Time.time + .18f;
            for (int i = 0; i < 3; i++)
                DropIngredient("Pepper", pinch - Vector3.up * .04f, (i - 1) * .016f,
                    Vector3.one * .008f, new Color32(47, 25, 23, 255));
        }

        GameObject CreateKitchenVisual(string itemName, Vector3 position, Vector3 size, Color color)
        {
            if (!kitchenVisual) return null;
            var visual = Instantiate(kitchenVisual, position, transform.rotation, transform);
            visual.name = itemName;
            visual.transform.localScale = size;
            visual.GetComponent<Renderer>().material.color = color;
            return visual;
        }

        void DropIngredient(string itemName, Vector3 start, float offset, Vector3 size, Color color)
        {
            var visual = CreateKitchenVisual(itemName, start, size, color);
            if (!visual) return;
            ingredients.Enqueue(visual);
            if (ingredients.Count > 48) Destroy(ingredients.Dequeue());
            Vector3 end = waterCenter + transform.right * offset + transform.forward * Random.Range(-.035f, .035f)
                + Vector3.up * (.006f + size.y * .35f);
            StartCoroutine(AnimateDrop(visual.transform, start, end, itemName == "Carrot piece"));
        }

        static IEnumerator AnimateDrop(Transform piece, Vector3 start, Vector3 end, bool arc)
        {
            float duration = arc ? .52f : .28f;
            for (float elapsed = 0; piece && elapsed < duration; elapsed += Time.deltaTime)
            {
                float t = elapsed / duration;
                piece.position = Vector3.Lerp(start, end, arc ? t : t * t)
                    + Vector3.up * (arc ? .18f * Mathf.Sin(t * Mathf.PI) : 0);
                yield return null;
            }
            if (piece) piece.position = end;
        }
    }
}
