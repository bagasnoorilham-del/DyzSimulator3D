using UnityEngine;
using WarnetTycoon.Core;

namespace WarnetTycoon.NPC
{
    /// <summary>Small deterministic state machine: enter, claim a PC, use it, pay, and leave.</summary>
    public sealed class CustomerNpc : MonoBehaviour
    {
        private enum VisitState { WalkingToComputer, UsingComputer, Leaving }

        [SerializeField] private float walkingSpeed = 1.65f;
        private Transform seat;
        private Vector3 entry;
        private Vector3 destination;
        private VisitState state;
        private float useTimer;
        private float walkPhase;
        private float bodyHeight = 1.7f;
        private bool completed;

        public bool BeginVisit(Transform assignedSeat, Vector3 entryPosition)
        {
            if (assignedSeat == null) return false;
            seat = assignedSeat;
            entry = entryPosition;
            destination = seat.position + new Vector3(0f, 0f, -0.55f);
            state = VisitState.WalkingToComputer;
            useTimer = Random.Range(10f, 18f);
            CreateVisual();
            return true;
        }

        private void Update()
        {
            if (state == VisitState.WalkingToComputer)
            {
                if (WalkToward(destination))
                {
                    state = VisitState.UsingComputer;
                    transform.position = new Vector3(transform.position.x, 0f, transform.position.z);
                    bodyHeight = 1.15f;
                }
            }
            else if (state == VisitState.UsingComputer)
            {
                useTimer -= Time.deltaTime;
                if (useTimer <= 0f)
                {
                    if (!completed && GameBootstrap.Instance != null)
                    {
                        GameBootstrap.Instance.RecordIncome(Random.Range(4500, 9001));
                        completed = true;
                    }
                    if (GameBootstrap.Instance != null) GameBootstrap.Instance.ReleaseSeat(seat);
                    destination = entry;
                    state = VisitState.Leaving;
                    bodyHeight = 1.7f;
                }
            }
            else if (state == VisitState.Leaving && WalkToward(destination))
            {
                Destroy(gameObject);
            }

            AnimateVisual();
        }

        private bool WalkToward(Vector3 target)
        {
            Vector3 direction = target - transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.05f) return true;
            Quaternion facing = Quaternion.LookRotation(direction.normalized, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, facing, Time.deltaTime * 8f);
            transform.position += direction.normalized * walkingSpeed * Time.deltaTime;
            walkPhase += Time.deltaTime * 9f;
            return false;
        }

        private void CreateVisual()
        {
            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Customer body";
            body.transform.SetParent(transform, false);
            body.transform.localPosition = new Vector3(0f, 0.85f, 0f);
            body.transform.localScale = new Vector3(0.48f, 0.85f, 0.48f);
            body.GetComponent<Collider>().enabled = false;
            body.GetComponent<Renderer>().material.color = Random.ColorHSV(0f, 1f, 0.35f, 0.75f, 0.55f, 0.9f);

            GameObject head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            head.name = "Customer head";
            head.transform.SetParent(transform, false);
            head.transform.localPosition = new Vector3(0f, 1.72f, 0f);
            head.transform.localScale = Vector3.one * 0.34f;
            head.GetComponent<Collider>().enabled = false;
            head.GetComponent<Renderer>().material.color = new Color(0.76f, 0.57f, 0.43f);
        }

        private void AnimateVisual()
        {
            Transform body = transform.Find("Customer body");
            Transform head = transform.Find("Customer head");
            if (body == null || head == null) return;
            bool walking = state != VisitState.UsingComputer;
            float bob = walking ? Mathf.Abs(Mathf.Sin(walkPhase)) * 0.06f : 0f;
            body.localPosition = new Vector3(0f, bodyHeight * 0.5f + bob, 0f);
            body.localScale = new Vector3(0.48f, bodyHeight * 0.5f, 0.48f);
            head.localPosition = new Vector3(0f, bodyHeight + 0.08f + bob, 0f);
        }
    }
}
