using UnityEngine;

public class car : MonoBehaviour
{
    //public WheelCollider wheelFL;
    //public WheelCollider wheelFR;
    //public WheelCollider wheelRL;
    //public WheelCollider wheelRR;

    //public Transform meshFL;
    //public Transform meshFR;
    //public Transform meshRL;
    //public Transform meshRR;

    //public float motorForce = 1500f;
    //public float maxSteerAngle = 30f;

    //private float steerInput;
    //private float motorInput;

    //void FixedUpdate()
    //{
    //    steerInput = Input.GetAxis("Horizontal");
    //    motorInput = Input.GetAxis("Vertical");

    //    // Apply motor torque to rear wheels
    //    wheelRL.motorTorque = motorInput * motorForce;
    //    wheelRR.motorTorque = motorInput * motorForce;

    //    // Steer front wheels
    //    wheelFL.steerAngle = steerInput * maxSteerAngle;
    //    wheelFR.steerAngle = steerInput * maxSteerAngle;

    //    UpdateWheelMesh(wheelFL, meshFL);
    //    UpdateWheelMesh(wheelFR, meshFR);
    //    UpdateWheelMesh(wheelRL, meshRL);
    //    UpdateWheelMesh(wheelRR, meshRR);
    //}

    //void UpdateWheelMesh(WheelCollider collider, Transform mesh)
    //{
    //    Vector3 pos;
    //    Quaternion rot;
    //    collider.GetWorldPose(out pos, out rot);
    //    mesh.position = pos;
    //    mesh.rotation = rot;
    //}



    [Header("Wheel Colliders")]
    public WheelCollider wheelFL;
    public WheelCollider wheelFR;
    public WheelCollider wheelRL;
    public WheelCollider wheelRR;

    [Header("Wheel Meshes")]
    public Transform meshFL;
    public Transform meshFR;
    public Transform meshRL;
    public Transform meshRR;

    [Header("Car Settings")]
    public float motorForce = 2000f;
    public float brakeForce = 3000f;
    public float maxSteerAngle = 30f;
    public float maxSpeed = 120f; // km/h
    public float downForce = 50f;

    [Header("Drift Settings")]
    public float driftStiffness = 0.5f;

    private Rigidbody rb;
    private float motorInput;
    private float steerInput;
    private float brakeInput;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        rb.centerOfMass = new Vector3(0, -0.5f, 0); // Lower center of mass for stability
    }

    void FixedUpdate()
    {
        GetInputs();
        ApplyMotor();
        ApplySteering();
        ApplyBrake();
        ApplyDownForce();
        LimitSpeed();
        UpdateWheels();
        ImproveGrip(wheelRL);
        ImproveGrip(wheelRR);
    }

    void GetInputs()
    {
        motorInput = Input.GetAxis("Vertical");
        steerInput = Input.GetAxis("Horizontal");
        brakeInput = Input.GetKey(KeyCode.Space) ? 1f : 0f;
    }

    void ApplyMotor()
    {
        float torque = motorInput * motorForce;
        wheelRL.motorTorque = torque;
        wheelRR.motorTorque = torque;
    }

    void ApplySteering()
    {
        float speedFactor = Mathf.Clamp01(rb.linearVelocity.magnitude / 50f); // ✅ Valid
                                                                              // less steering at high speed
        float steerAngle = steerInput * maxSteerAngle * (1 - speedFactor);
        wheelFL.steerAngle = steerAngle;
        wheelFR.steerAngle = steerAngle;
    }

    void ApplyBrake()
    {
        float appliedBrake = brakeInput * brakeForce;
        wheelFL.brakeTorque = appliedBrake;
        wheelFR.brakeTorque = appliedBrake;
        wheelRL.brakeTorque = appliedBrake;
        wheelRR.brakeTorque = appliedBrake;
    }

    void ApplyDownForce()
    {
        rb.AddForce(-transform.up * downForce * rb.linearVelocity.magnitude);
    }

    void LimitSpeed()
    {
        float maxSpeedMS = maxSpeed / 3.6f; // km/h to m/s
        if (rb.linearVelocity.magnitude > maxSpeedMS)
        {
            rb.linearVelocity = rb.linearVelocity.normalized * maxSpeedMS;
        }
    }
    void ImproveGrip(WheelCollider wheel)
    {
        WheelFrictionCurve sidewaysFriction = wheel.sidewaysFriction;
        sidewaysFriction.stiffness = motorInput < 0.1f ? driftStiffness : 1f;
        wheel.sidewaysFriction = sidewaysFriction;
    }

    void UpdateWheels()
    {
        UpdateWheelPose(wheelFL, meshFL);
        UpdateWheelPose(wheelFR, meshFR);
        UpdateWheelPose(wheelRL, meshRL);
        UpdateWheelPose(wheelRR, meshRR);
    }

    void UpdateWheelPose(WheelCollider col, Transform mesh)
    {
        Vector3 pos;
        Quaternion rot;
        col.GetWorldPose(out pos, out rot);
        mesh.position = pos;
        mesh.rotation = rot;
    }
}
