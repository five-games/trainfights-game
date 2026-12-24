using UnityEngine;

public class FloatingCamera : MonoBehaviour
{
    [Header("Floating")]
    public float strength = 1f;
    public float stiffness = 100f;
    public float damping = 10f;
    public float maxOffset = 0.2f;

    [Header("Walking Bobbing")]
    public float bobAmount = 0.035f;
    public float bobSpeed = 7f;
    public float bobReturnSpeed = 8f;
    public float bobStrength = 2.5f;     // celkova sila bobbingu
    public float bobSideRatio = 0.5f;    // kolik z toho jde do stran

    [Header("Landing")]
    public float landStrength = 0.25f;
    public float landStiffness = 150f;
    public float landDamping = 14f;

    private float fallSpeed;
    private float landOffset;
    private float landVelocity;

    private Vector3 restPosition;
    private Vector3 offset;
    private Vector3 velocity;
    private Vector3 lastParentPosition;

    private float bobTimer;
    private float bobWeight;             // 0 = stojim, 1 = naplno jdu

    private Rigidbody parentRigidbody;

    void Start()
    {
        restPosition = transform.localPosition;
        lastParentPosition = transform.parent.position;

        // hlava ma Rigidbody nad sebou, ruce jsou pod kamerou, tak si ho vezmou od hrace
        parentRigidbody = GetComponentInParent<Rigidbody>();
        if (parentRigidbody == null)
            parentRigidbody = FindFirstObjectByType<player>().GetComponent<Rigidbody>();
    }

    void LateUpdate()
    {
        Vector3 currentParentPosition = transform.parent.position;
        Vector3 delta = currentParentPosition - lastParentPosition;

        //floating

        Vector3 localDelta = transform.parent.InverseTransformDirection(delta);

        offset -= localDelta * strength;

        Vector3 force =-stiffness * offset - damping * velocity;

        velocity += force * Time.deltaTime;
        offset += velocity * Time.deltaTime;

        offset = Vector3.ClampMagnitude(offset, maxOffset);

        //walk bobbing

        Vector3 horizontalVelocity = parentRigidbody.linearVelocity;
        horizontalVelocity.y = 0f;

        bool isMoving = horizontalVelocity.sqrMagnitude > 0.01f;

        if (isMoving)
            bobTimer += Time.deltaTime * bobSpeed;

        // plynuly nabeh pri rozejiti a dojezd pri zastaveni
        float targetWeight = isMoving ? 1f : 0f;
        bobWeight = Mathf.Lerp(bobWeight, targetWeight, bobReturnSpeed * Time.deltaTime);

        // nahoru/dolu jde dvakrat rychleji nez do stran = pohyb jako lezata osmicka
        float bobSize = bobAmount * bobStrength * bobWeight;
        float bobY = Mathf.Sin(bobTimer) * bobSize;
        float bobX = Mathf.Cos(bobTimer * 0.5f) * bobSize * bobSideRatio;

        //landing

        float verticalVelocity = parentRigidbody.linearVelocity.y;

        if (verticalVelocity < -1f)
        {
            // padani - nejvyssi rychlost padani
            fallSpeed = Mathf.Min(fallSpeed, verticalVelocity);
        }
        else
        {
            if (fallSpeed < -3)
            {
                landVelocity = fallSpeed * landStrength;
            }

            fallSpeed = 0f;
        }
        
        float landForce = -landStiffness * landOffset - landDamping * landVelocity;
        landVelocity += landForce * Time.deltaTime;
        landOffset += landVelocity * Time.deltaTime;
        
        // Floating + bobbing + landing together
        transform.localPosition =
            restPosition
            + offset
            + new Vector3(bobX, bobY + landOffset, 0f);

        lastParentPosition = currentParentPosition;
    }
}