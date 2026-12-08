using UnityEngine;

namespace Game.Client
{
    /// <summary>
    /// Strategická kamera. Hýbe pivotem (tento GameObject) a nastavuje pozici/rotaci Cinemachine kamery,
    /// která je jeho potomek (bez Follow/Aim: Body i Aim = Do Nothing, resp. Position/Rotation Control = None).
    /// Vstup čte z GameInput, takže zná jen "co hráč chce", ne konkrétní klávesy.
    /// </summary>
    public sealed class StrategyCameraRig : MonoBehaviour
    {
        [SerializeField, Tooltip("Objekt Cinemachine kamery (potomek tohoto objektu)")] Transform cameraHolder;

        [Header("Pohyb")]
        [SerializeField] float moveSpeed = 40f;                  // rychlost při střední vzdálenosti
        [SerializeField] float dragSpeed = 0.0025f;              // citlivost tažení myší
        [SerializeField] bool edgeScroll = false;
        [SerializeField] float edgeSize = 12f;                   // šířka okraje v pixelech

        [Header("Otáčení a zoom")]
        [SerializeField] float rotateSpeed = 90f;
        [SerializeField] float zoomStep = 0.12f;                 // o kolik % se změní vzdálenost jedním krokem kolečka
        [SerializeField] float minDistance = 8f;
        [SerializeField] float maxDistance = 120f;
        [SerializeField] float pitchNear = 35f;                  // úhel pohledu při blízkém zoomu
        [SerializeField] float pitchFar = 70f;                   // úhel při oddáleném zoomu

        [Header("Plynulost")]
        [SerializeField] float smoothing = 10f;

        GameInput input;
        Rect boundsXZ;                                           // hranice mapy (x, z, šířka, hloubka)
        Vector3 pos, targetPos;
        float yaw, targetYaw;
        float dist, targetDist;
        bool ready;

        public void Initialize(GameInput gameInput, Rect mapBoundsXZ, Vector3 focusWorldPos)
        {
            input = gameInput;
            boundsXZ = mapBoundsXZ;
            pos = targetPos = new Vector3(focusWorldPos.x, 0f, focusWorldPos.z);
            yaw = targetYaw = 0f;
            dist = targetDist = Mathf.Lerp(minDistance, maxDistance, 0.3f);
            ready = true;
        }

        public void Unbind() { ready = false; input = null; }

        /// <summary>Přesune kameru na místo ve světě (např. na vybranou jednotku).</summary>
        public void FocusOn(Vector3 worldPos) => targetPos = new Vector3(worldPos.x, 0f, worldPos.z);

        void LateUpdate()
        {
            if (!ready || cameraHolder == null) return;

            float dt = Time.unscaledDeltaTime;
            ReadInput(dt);
            ClampToMap();

            // plynulé dotažení k cílovým hodnotám
            float k = 1f - Mathf.Exp(-smoothing * dt);
            pos = Vector3.Lerp(pos, targetPos, k);
            yaw = Mathf.LerpAngle(yaw, targetYaw, k);
            dist = Mathf.Lerp(dist, targetDist, k);

            float pitch = Mathf.Lerp(pitchNear, pitchFar, Mathf.InverseLerp(minDistance, maxDistance, dist));
            Quaternion tilt = Quaternion.Euler(pitch, 0f, 0f);

            transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            cameraHolder.localRotation = tilt;
            cameraHolder.localPosition = tilt * new Vector3(0f, 0f, -dist);
        }

        void ReadInput(float dt)
        {
            Quaternion yawRot = Quaternion.Euler(0f, targetYaw, 0f);
            Vector3 right = yawRot * Vector3.right, forward = yawRot * Vector3.forward;

            Vector2 axis = input.MoveAxis;
            Vector3 move = right * axis.x + forward * axis.y;

            targetYaw += input.RotateAxis * rotateSpeed * dt;

            float scroll = input.ZoomScroll;
            if (Mathf.Abs(scroll) > 0.01f)
                targetDist = Mathf.Clamp(targetDist * (1f - Mathf.Sign(scroll) * zoomStep), minDistance, maxDistance);

            if (input.IsPanning)
            {
                Vector2 d = input.PointerDelta;
                targetPos -= (right * d.x + forward * d.y) * dist * dragSpeed;
            }

            if (edgeScroll && Application.isFocused)
            {
                Vector2 m = input.PointerPosition;
                if (m.x <= edgeSize) move -= right;
                if (m.x >= Screen.width - edgeSize) move += right;
                if (m.y <= edgeSize) move -= forward;
                if (m.y >= Screen.height - edgeSize) move += forward;
            }

            // při větším oddálení se hýbe rychleji
            float speed = moveSpeed * (dist / Mathf.Lerp(minDistance, maxDistance, 0.3f));
            if (move.sqrMagnitude > 0f) targetPos += move.normalized * speed * dt;
        }

        void ClampToMap()
        {
            targetPos.x = Mathf.Clamp(targetPos.x, boundsXZ.xMin, boundsXZ.xMax);
            targetPos.z = Mathf.Clamp(targetPos.z, boundsXZ.yMin, boundsXZ.yMax);
            targetPos.y = 0f;
        }
    }
}
