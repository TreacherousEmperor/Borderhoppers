using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    /// <summary>
    /// Vizuál jedné jednotky. Jen ukazuje stav z Core: fronta waypointů se přehrává plynule
    /// a logika na ni nečeká. Když se nic neděje, komponenta je vypnutá a nestojí žádný Update.
    /// </summary>
    public sealed class UnitView : MonoBehaviour
    {
        readonly Queue<Vector3> waypoints = new Queue<Vector3>();
        GameObject outline;
        float speed;

        public Unit Unit { get; private set; }
        public bool IsMoving => waypoints.Count > 0;

        public void Init(Unit unit, GameObject outlineObject, float moveSpeed, Vector3 position)
        {
            Unit = unit;
            outline = outlineObject;
            speed = moveSpeed;
            transform.position = position;
            SetSelected(false);
            enabled = false;
        }

        public void EnqueueMove(Vector3 worldPosition)
        {
            waypoints.Enqueue(worldPosition);
            enabled = true;
        }

        public void SetSelected(bool selected)
        {
            if (outline != null) outline.SetActive(selected);
        }

        void Update()
        {
            if (waypoints.Count == 0) { enabled = false; return; }

            Vector3 target = waypoints.Peek();
            transform.position = Vector3.MoveTowards(transform.position, target, speed * Time.deltaTime);
            if ((transform.position - target).sqrMagnitude < 1e-6f) waypoints.Dequeue();
        }
    }
}
