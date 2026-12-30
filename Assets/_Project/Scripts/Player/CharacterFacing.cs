using UnityEngine;

// Przed broniami, żeby w tej samej klatce widziały już aktualny kierunek postaci.
[DefaultExecutionOrder(-50)]
public class CharacterFacing : MonoBehaviour
{
    [SerializeField] private Rigidbody2D body;
    [SerializeField] private float deadZone = 0.05f;
    [Tooltip("Zaznacz, jeśli grafika postaci jest narysowana zwrócona w lewo.")]
    [SerializeField] private bool artFacesLeft = false;

    private float facing = 1f;

    private void Awake()
    {
        if (body == null) body = GetComponentInParent<Rigidbody2D>();
    }

    private void LateUpdate()
    {
        float vx = body.linearVelocity.x;
        if (vx > deadZone) facing = 1f;
        else if (vx < -deadZone) facing = -1f;
        // w miejscu zostaje ostatni kierunek

        float sign = artFacesLeft ? -facing : facing;
        Vector3 scale = transform.localScale;
        scale.x = Mathf.Abs(scale.x) * sign;
        transform.localScale = scale;
    }
}