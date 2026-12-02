using UnityEngine;

namespace CTCC
{
    internal sealed class PropTravel
    {
        private const float BearingClearance = .0015f;
        private readonly Transform root;
        private readonly BoxCollider body;
        private readonly Vector3 closedPosition;
        private readonly Quaternion closedRotation;
        private readonly Vector3 slide;
        private readonly float swing;
        private readonly Vector3 bodyOrigin;
        private readonly Vector3 bodyCenter;
        private readonly Quaternion bodyRotation;
        private readonly Collider[] contacts = new Collider[24];

        internal PropTravel(Transform root, BoxCollider body, Vector3 closedPosition,
            Quaternion closedRotation, Vector3 slide, float swing)
        {
            this.root = root;
            this.body = body;
            this.closedPosition = closedPosition;
            this.closedRotation = closedRotation;
            this.slide = slide;
            this.swing = swing;
            if (body == null) return;
            bodyOrigin = root.InverseTransformPoint(body.transform.position);
            bodyCenter = root.InverseTransformPoint(body.transform.TransformPoint(body.center));
            bodyRotation = Quaternion.Inverse(root.rotation) * body.transform.rotation;
        }

        internal float SlideMeters => ParentVector(slide).magnitude;

        internal Vector3 OpeningDirection(Vector3 contact, float openness)
        {
            Vector3 point = root.InverseTransformPoint(contact);
            // Use the tangent at the grip. Its opening sense stays fixed for the whole grab.
            float sample = .04f;
            return (At(openness + sample, point) - At(openness - sample, point)).normalized;
        }

        internal float Limit(float from, float requested, CharacterController player)
        {
            if (body == null || !body.enabled || from == requested) return requested;

            Vector3 halfExtents = Vector3.Scale(body.size * .5f, body.transform.lossyScale);
            // Small increments cover the moving edge of the leaf as well as thin obstacles on the rails.
            float pathMeters = SlideMeters + Mathf.Abs(swing) * Mathf.Deg2Rad *
                (Vector3.Scale(bodyCenter, root.lossyScale).magnitude + halfExtents.magnitude);
            int steps = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(requested - from) * pathMeters / .025f));
            Pose start = BodyPose(from);
            Pose closed = BodyPose(0f);
            float clear = from;
            for (int i = 1; i <= steps; i++)
            {
                float sample = Mathf.Lerp(from, requested, (float)i / steps);
                if (CanOccupy(sample, halfExtents, start, closed, player))
                {
                    clear = sample;
                    continue;
                }
                for (int refine = 0; refine < 3; refine++)
                {
                    float middle = (clear + sample) * .5f;
                    if (CanOccupy(middle, halfExtents, start, closed, player)) clear = middle;
                    else sample = middle;
                }
                break;
            }
            return clear;
        }

        private bool CanOccupy(float openness, Vector3 halfExtents, Pose start, Pose closed,
            CharacterController player)
        {
            Pose sample = BodyPose(openness);
            int count = Physics.OverlapBoxNonAlloc(At(openness, bodyCenter), halfExtents, contacts,
                sample.rotation, HospitalScene.SolidMask, QueryTriggerInteraction.Ignore);
            if (count == contacts.Length) return false;
            for (int i = 0; i < count; i++)
            {
                Collider hit = contacts[i];
                if (hit == player || hit.transform.IsChildOf(root)) continue;
                float depth = Penetration(sample, hit);
                if (depth <= BearingClearance) continue;
                // Authored door frames and drawer housings can touch the closed proxy.
                // Preserve that seating allowance for fixed geometry of the same scene only.
                float seating = hit.attachedRigidbody == null && hit.gameObject.scene == root.gameObject.scene
                    ? Penetration(closed, hit) : 0f;
                if (depth > Mathf.Max(seating + BearingClearance, Penetration(start, hit) + .0001f))
                    return false;
            }
            return player == null || !player.enabled || Penetration(sample, player) <=
                Mathf.Max(.0005f, Penetration(start, player) + .0001f);
        }

        private float Penetration(Pose position, Collider other) => Physics.ComputePenetration(
            body, position.position, position.rotation, other, other.transform.position, other.transform.rotation,
            out _, out float depth) ? depth : 0f;

        private Pose BodyPose(float openness) => new(At(openness, bodyOrigin),
            (root.parent != null ? root.parent.rotation : Quaternion.identity) * LocalRotation(openness) * bodyRotation);

        private Quaternion LocalRotation(float openness) => closedRotation * Quaternion.Euler(0f, swing * openness, 0f);

        private Vector3 At(float openness, Vector3 point)
        {
            Vector3 local = closedPosition + slide * openness + LocalRotation(openness) * Vector3.Scale(root.localScale, point);
            return root.parent != null ? root.parent.TransformPoint(local) : local;
        }

        private Vector3 ParentVector(Vector3 vector) => root.parent != null ? root.parent.TransformVector(vector) : vector;
    }
}
