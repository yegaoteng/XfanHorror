using UnityEngine;

namespace XfanHorror
{
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        public Camera ViewCamera;
        public int Health = 3;
        public float SpeedBoost = 1f;
        public float BoostTimer = 0f;

        private CharacterController cc;
        private float yaw = 0f, pitch = 0f;
        private Vector2 joy = Vector2.zero;
        private float vy = 0f;
        private int lookFinger = -1, lookLastX, lookLastY;

        public Vector2 Joystick
        {
            set => joy = value;
        }

        void Awake()
        {
            cc = GetComponent<CharacterController>();
            if (ViewCamera == null) ViewCamera = GetComponentInChildren<Camera>();
        }

        void Start()
        {
            yaw = -72f; // 朝向 b 栋方向
        }

        public void ApplyLook(float dx, float dy)
        {
            yaw += dx * 0.15f;
            pitch = Mathf.Clamp(pitch - dy * 0.15f, -80f, 80f);
        }

        public void BeginLook(int finger, float x, float y)
        {
            if (lookFinger != -1) return;
            lookFinger = finger;
            lookLastX = (int)x; lookLastY = (int)y;
        }

        public void MoveLook(int finger, float x, float y)
        {
            if (finger != lookFinger) return;
            ApplyLook(x - lookLastX, y - lookLastY);
            lookLastX = (int)x; lookLastY = (int)y;
        }

        public void EndLook(int finger)
        {
            if (finger == lookFinger) lookFinger = -1;
        }

        void Update()
        {
            if (BoostTimer > 0) { BoostTimer -= Time.deltaTime; if (BoostTimer <= 0) SpeedBoost = 1f; }

            // 鼠标（PC）
            if (Input.GetMouseButton(0) && Input.mousePosition.x > Screen.width * 0.5f)
                ApplyLook(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y"));

            // 键盘 WASD
            float kx = Input.GetAxisRaw("Horizontal");
            float ky = Input.GetAxisRaw("Vertical");
            Vector2 input = new Vector2(kx, ky);
            if (input.sqrMagnitude < 0.01f) input = joy;

            float speed = GameConfig.PlayerSpeed * 2f * SpeedBoost;
            Vector3 forward = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
            Vector3 right = Quaternion.Euler(0, yaw, 0) * Vector3.right;
            Vector3 move = (forward * input.y + right * input.x) * speed;

            vy -= 20f * Time.deltaTime;
            if (cc.isGrounded && vy < 0) vy = -1f;
            cc.Move((move + Vector3.up * vy) * Time.deltaTime);

            if (ViewCamera != null)
                ViewCamera.transform.localRotation = Quaternion.Euler(pitch, 0, 0);
            transform.rotation = Quaternion.Euler(0, yaw, 0);
        }
    }
}
