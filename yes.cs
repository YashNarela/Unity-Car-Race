// ===== GAME MANAGER =====
using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using System.Collections;

public class RaceGameManager : MonoBehaviour
{
    [Header("Race Settings")]
    public float raceTime = 180f; // 3 minutes
    public int totalLaps = 3;
    public Transform[] checkpoints;
    public Transform startLine;
    
    [Header("UI References")]
    public Text timerText;
    public Text[] playerScoreTexts;
    public GameObject raceEndPanel;
    public Text winnerText;
    
    [Header("Player References")]
    public CarController[] cars;
    
    private float currentTime;
    private bool raceActive = false;
    private Dictionary<int, PlayerRaceData> playerData = new Dictionary<int, PlayerRaceData>();
    
    public static RaceGameManager Instance;
    
    void Awake()
    {
        Instance = this;
    }
    
    void Start()
    {
        InitializeRace();
    }
    
    void Update()
    {
        if (raceActive)
        {
            UpdateTimer();
            UpdateScores();
        }
    }
    
    void InitializeRace()
    {
        currentTime = raceTime;
        raceActive = true;
        
        // Initialize player data
        for (int i = 0; i < cars.Length; i++)
        {
            playerData[i] = new PlayerRaceData();
            cars[i].SetPlayerId(i);
        }
    }
    
    void UpdateTimer()
    {
        currentTime -= Time.deltaTime;
        timerText.text = "Time: " + Mathf.Ceil(currentTime).ToString();
        
        if (currentTime <= 0)
        {
            EndRace();
        }
    }
    
    void UpdateScores()
    {
        var sortedPlayers = new List<KeyValuePair<int, PlayerRaceData>>(playerData);
        sortedPlayers.Sort((x, y) => CompareRacePosition(y.Value, x.Value));
        
        for (int i = 0; i < sortedPlayers.Count && i < playerScoreTexts.Length; i++)
        {
            var player = sortedPlayers[i];
            playerScoreTexts[i].text = $"P{player.Key + 1}: L{player.Value.currentLap} D{player.Value.totalDistance:F0}m";
        }
    }
    
    int CompareRacePosition(PlayerRaceData a, PlayerRaceData b)
    {
        if (a.currentLap != b.currentLap)
            return a.currentLap.CompareTo(b.currentLap);
        return a.totalDistance.CompareTo(b.totalDistance);
    }
    
    public void UpdatePlayerProgress(int playerId, int lap, float distance)
    {
        if (playerData.ContainsKey(playerId))
        {
            playerData[playerId].currentLap = lap;
            playerData[playerId].totalDistance = distance;
            
            // Check for race completion
            if (lap >= totalLaps)
            {
                EndRace();
            }
        }
    }
    
    void EndRace()
    {
        raceActive = false;
        
        // Find winner
        var winner = GetWinner();
        winnerText.text = $"Winner: Player {winner + 1}";
        raceEndPanel.SetActive(true);
        
        // Send results to backend (placeholder)
        SendResultsToBackend();
    }
    
    int GetWinner()
    {
        int winnerId = 0;
        PlayerRaceData bestData = playerData[0];
        
        foreach (var kvp in playerData)
        {
            if (CompareRacePosition(kvp.Value, bestData) > 0)
            {
                winnerId = kvp.Key;
                bestData = kvp.Value;
            }
        }
        
        return winnerId;
    }
    
    void SendResultsToBackend()
    {
        // TODO: Implement backend communication
        // This is where you'll send race results to your server
        foreach (var kvp in playerData)
        {
            Debug.Log($"Player {kvp.Key}: Lap {kvp.Value.currentLap}, Distance {kvp.Value.totalDistance}");
        }
    }
}

[System.Serializable]
public class PlayerRaceData
{
    public int currentLap = 0;
    public float totalDistance = 0f;
    public float lapTime = 0f;
}

// ===== CAR CONTROLLER =====
using UnityEngine;

public class CarController : MonoBehaviour
{
    [Header("Car Physics")]
    public float motorTorque = 2000f;
    public float brakeTorque = 3000f;
    public float maxSteerAngle = 30f;
    
    [Header("Nitro Settings")]
    public float nitroBoostMultiplier = 2f;
    public float maxNitro = 100f;
    public float nitroConsumptionRate = 20f;
    public float nitroRechargeRate = 5f;
    
    [Header("Wheel Colliders")]
    public WheelCollider frontLeftWheel;
    public WheelCollider frontRightWheel;
    public WheelCollider rearLeftWheel;
    public WheelCollider rearRightWheel;
    
    [Header("Wheel Meshes")]
    public Transform frontLeftWheelMesh;
    public Transform frontRightWheelMesh;
    public Transform rearLeftWheelMesh;
    public Transform rearRightWheelMesh;
    
    [Header("UI References")]
    public Slider nitroSlider;
    public Button nitroButton;
    
    private Rigidbody rb;
    private float motor;
    private float steering;
    private float brake;
    private bool isNitroActive = false;
    private float currentNitro;
    private int playerId;
    
    // Progress tracking
    private int currentCheckpoint = 0;
    private int currentLap = 0;
    private float totalDistance = 0f;
    private Vector3 lastPosition;
    
    void Start()
    {
        rb = GetComponent<Rigidbody>();
        rb.centerOfMass = new Vector3(0, -0.5f, 0); // Lower center of mass for stability
        currentNitro = maxNitro;
        lastPosition = transform.position;
        
        if (nitroButton)
            nitroButton.onClick.AddListener(ToggleNitro);
    }
    
    void Update()
    {
        GetInput();
        UpdateNitro();
        UpdateUI();
        TrackProgress();
    }
    
    void FixedUpdate()
    {
        ApplyMotor();
        ApplySteering();
        ApplyBrake();
        UpdateWheelMeshes();
    }
    
    void GetInput()
    {
        // Mobile input - you can customize this based on your UI
        motor = Input.GetAxis("Vertical") * motorTorque;
        steering = Input.GetAxis("Horizontal") * maxSteerAngle;
        brake = Input.GetKey(KeyCode.Space) ? brakeTorque : 0f;
        
        // Apply nitro boost
        if (isNitroActive && currentNitro > 0)
        {
            motor *= nitroBoostMultiplier;
        }
    }
    
    void ApplyMotor()
    {
        frontLeftWheel.motorTorque = motor;
        frontRightWheel.motorTorque = motor;
    }
    
    void ApplySteering()
    {
        frontLeftWheel.steerAngle = steering;
        frontRightWheel.steerAngle = steering;
    }
    
    void ApplyBrake()
    {
        frontLeftWheel.brakeTorque = brake;
        frontRightWheel.brakeTorque = brake;
        rearLeftWheel.brakeTorque = brake;
        rearRightWheel.brakeTorque = brake;
    }
    
    void UpdateWheelMeshes()
    {
        UpdateWheelMesh(frontLeftWheel, frontLeftWheelMesh);
        UpdateWheelMesh(frontRightWheel, frontRightWheelMesh);
        UpdateWheelMesh(rearLeftWheel, rearLeftWheelMesh);
        UpdateWheelMesh(rearRightWheel, rearRightWheelMesh);
    }
    
    void UpdateWheelMesh(WheelCollider wheelCollider, Transform wheelMesh)
    {
        Vector3 pos;
        Quaternion rot;
        wheelCollider.GetWorldPose(out pos, out rot);
        wheelMesh.position = pos;
        wheelMesh.rotation = rot;
    }
    
    void UpdateNitro()
    {
        if (isNitroActive && currentNitro > 0)
        {
            currentNitro -= nitroConsumptionRate * Time.deltaTime;
            if (currentNitro <= 0)
            {
                isNitroActive = false;
                currentNitro = 0;
            }
        }
        else if (!isNitroActive && currentNitro < maxNitro)
        {
            currentNitro += nitroRechargeRate * Time.deltaTime;
            currentNitro = Mathf.Clamp(currentNitro, 0, maxNitro);
        }
    }
    
    void UpdateUI()
    {
        if (nitroSlider)
            nitroSlider.value = currentNitro / maxNitro;
    }
    
    void TrackProgress()
    {
        float distanceThisFrame = Vector3.Distance(transform.position, lastPosition);
        totalDistance += distanceThisFrame;
        lastPosition = transform.position;
        
        // Update race manager
        if (RaceGameManager.Instance)
        {
            RaceGameManager.Instance.UpdatePlayerProgress(playerId, currentLap, totalDistance);
        }
    }
    
    public void ToggleNitro()
    {
        if (currentNitro > 0)
        {
            isNitroActive = !isNitroActive;
        }
    }
    
    public void SetPlayerId(int id)
    {
        playerId = id;
    }
    
    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Checkpoint"))
        {
            CheckpointTrigger checkpoint = other.GetComponent<CheckpointTrigger>();
            if (checkpoint && checkpoint.checkpointIndex == currentCheckpoint)
            {
                currentCheckpoint++;
                if (currentCheckpoint >= RaceGameManager.Instance.checkpoints.Length)
                {
                    currentCheckpoint = 0;
                    currentLap++;
                }
            }
        }
        else if (other.CompareTag("NitroPickup"))
        {
            NitroPickup nitroPickup = other.GetComponent<NitroPickup>();
            if (nitroPickup)
            {
                nitroPickup.CollectNitro(this);
            }
        }
    }
    
    public void AddNitro(float amount)
    {
        currentNitro = Mathf.Clamp(currentNitro + amount, 0, maxNitro);
    }
}

// ===== MOBILE INPUT CONTROLLER =====
using UnityEngine;
using UnityEngine.UI;

public class MobileInputController : MonoBehaviour
{
    [Header("Input Buttons")]
    public Button leftButton;
    public Button rightButton;
    public Button accelerateButton;
    public Button brakeButton;
    public Button nitroButton;
    
    [Header("Car Reference")]
    public CarController carController;
    
    private bool isAccelerating = false;
    private bool isBraking = false;
    private bool isTurningLeft = false;
    private bool isTurningRight = false;
    
    void Start()
    {
        SetupButtons();
    }
    
    void SetupButtons()
    {
        // Accelerate button
        var accelEventTrigger = accelerateButton.gameObject.AddComponent<UnityEngine.EventSystems.EventTrigger>();
        var accelPointerDown = new UnityEngine.EventSystems.EventTrigger.Entry();
        accelPointerDown.eventID = UnityEngine.EventSystems.EventTriggerType.PointerDown;
        accelPointerDown.callback.AddListener((data) => { isAccelerating = true; });
        accelEventTrigger.triggers.Add(accelPointerDown);
        
        var accelPointerUp = new UnityEngine.EventSystems.EventTrigger.Entry();
        accelPointerUp.eventID = UnityEngine.EventSystems.EventTriggerType.PointerUp;
        accelPointerUp.callback.AddListener((data) => { isAccelerating = false; });
        accelEventTrigger.triggers.Add(accelPointerUp);
        
        // Similar setup for other buttons...
        SetupButton(brakeButton, ref isBraking);
        SetupButton(leftButton, ref isTurningLeft);
        SetupButton(rightButton, ref isTurningRight);
        
        if (nitroButton)
            nitroButton.onClick.AddListener(() => carController.ToggleNitro());
    }
    
    void SetupButton(Button button, ref bool buttonState)
    {
        var eventTrigger = button.gameObject.AddComponent<UnityEngine.EventSystems.EventTrigger>();
        
        var pointerDown = new UnityEngine.EventSystems.EventTrigger.Entry();
        pointerDown.eventID = UnityEngine.EventSystems.EventTriggerType.PointerDown;
        pointerDown.callback.AddListener((data) => { buttonState = true; });
        eventTrigger.triggers.Add(pointerDown);
        
        var pointerUp = new UnityEngine.EventSystems.EventTrigger.Entry();
        pointerUp.eventID = UnityEngine.EventSystems.EventTriggerType.PointerUp;
        pointerUp.callback.AddListener((data) => { buttonState = false; });
        eventTrigger.triggers.Add(pointerUp);
    }
    
    void Update()
    {
        HandleInput();
    }
    
    void HandleInput()
    {
        float motor = 0f;
        float steering = 0f;
        float brake = 0f;
        
        if (isAccelerating) motor = 1f;
        if (isBraking) brake = 1f;
        if (isTurningLeft) steering = -1f;
        if (isTurningRight) steering = 1f;
        
        // Apply to car controller (you'll need to modify CarController to accept these inputs)
        // carController.SetInput(motor, steering, brake);
    }
}

// ===== TRACK PIECE POOLING SYSTEM =====
using UnityEngine;
using System.Collections.Generic;

public class TrackPiecePooler : MonoBehaviour
{
    [Header("Pool Settings")]
    public GameObject[] trackPiecePrefabs;
    public int poolSize = 20;
    public Transform trackParent;
    
    [Header("Generation Settings")]
    public float pieceLength = 20f;
    public int visiblePieces = 10;
    public Transform playerTransform;
    
    private Queue<GameObject> trackPiecePool = new Queue<GameObject>();
    private List<GameObject> activePieces = new List<GameObject>();
    private Vector3 nextPiecePosition;
    private int pieceIndex = 0;
    
    void Start()
    {
        InitializePool();
        GenerateInitialTrack();
    }
    
    void Update()
    {
        UpdateTrackGeneration();
    }
    
    void InitializePool()
    {
        for (int i = 0; i < poolSize; i++)
        {
            GameObject piece = Instantiate(trackPiecePrefabs[Random.Range(0, trackPiecePrefabs.Length)]);
            piece.SetActive(false);
            piece.transform.SetParent(trackParent);
            trackPiecePool.Enqueue(piece);
        }
    }
    
    void GenerateInitialTrack()
    {
        nextPiecePosition = Vector3.zero;
        
        for (int i = 0; i < visiblePieces; i++)
        {
            SpawnTrackPiece();
        }
    }
    
    void UpdateTrackGeneration()
    {
        if (playerTransform == null) return;
        
        // Check if we need to spawn new pieces
        float playerZ = playerTransform.position.z;
        float lastPieceZ = nextPiecePosition.z - pieceLength;
        
        if (playerZ > lastPieceZ - (visiblePieces * pieceLength * 0.5f))
        {
            SpawnTrackPiece();
        }
        
        // Remove pieces that are too far behind
        for (int i = activePieces.Count - 1; i >= 0; i--)
        {
            if (activePieces[i].transform.position.z < playerZ - (visiblePieces * pieceLength))
            {
                ReturnPieceToPool(activePieces[i]);
                activePieces.RemoveAt(i);
            }
        }
    }
    
    void SpawnTrackPiece()
    {
        if (trackPiecePool.Count == 0) return;
        
        GameObject piece = trackPiecePool.Dequeue();
        piece.transform.position = nextPiecePosition;
        piece.SetActive(true);
        
        activePieces.Add(piece);
        nextPiecePosition += Vector3.forward * pieceLength;
        pieceIndex++;
    }
    
    void ReturnPieceToPool(GameObject piece)
    {
        piece.SetActive(false);
        trackPiecePool.Enqueue(piece);
    }
}

// ===== NITRO PICKUP SYSTEM =====
using UnityEngine;

public class NitroPickup : MonoBehaviour
{
    [Header("Nitro Settings")]
    public float nitroAmount = 25f;
    public float respawnTime = 10f;
    
    [Header("Visual Effects")]
    public GameObject pickupEffect;
    public AudioSource pickupSound;
    
    private bool isCollected = false;
    
    void OnTriggerEnter(Collider other)
    {
        if (isCollected) return;
        
        CarController car = other.GetComponent<CarController>();
        if (car != null)
        {
            CollectNitro(car);
        }
    }
    
    public void CollectNitro(CarController car)
    {
        if (isCollected) return;
        
        isCollected = true;
        car.AddNitro(nitroAmount);
        
        // Play effects
        if (pickupEffect)
            Instantiate(pickupEffect, transform.position, transform.rotation);
        
        if (pickupSound)
            pickupSound.Play();
        
        // Hide pickup
        GetComponent<Renderer>().enabled = false;
        GetComponent<Collider>().enabled = false;
        
        // Respawn after delay
        Invoke("RespawnPickup", respawnTime);
    }
    
    void RespawnPickup()
    {
        isCollected = false;
        GetComponent<Renderer>().enabled = true;
        GetComponent<Collider>().enabled = true;
    }
}

// ===== CHECKPOINT TRIGGER =====
using UnityEngine;

public class CheckpointTrigger : MonoBehaviour
{
    public int checkpointIndex;
    
    void OnTriggerEnter(Collider other)
    {
        CarController car = other.GetComponent<CarController>();
        if (car != null)
        {
            // Checkpoint logic is handled in CarController
            Debug.Log($"Car {car.name} passed checkpoint {checkpointIndex}");
        }
    }
}

// ===== MULTIPLAYER NETWORK MANAGER (Basic Structure) =====
using UnityEngine;

public class MultiplayerManager : MonoBehaviour
{
    [Header("Network Settings")]
    public string serverUrl = "ws://localhost:8080";
    
    private bool isConnected = false;
    
    void Start()
    {
        ConnectToServer();
    }
    
    void ConnectToServer()
    {
        // TODO: Implement WebSocket or other networking solution
        // This is where you'll connect to your backend server
        Debug.Log("Connecting to server: " + serverUrl);
    }
    
    public void SendPlayerPosition(Vector3 position, Quaternion rotation, int playerId)
    {
        // TODO: Send player data to server
        if (isConnected)
        {
            // Format and send position data
        }
    }
    
    public void SendRaceResults(PlayerRaceData[] results)
    {
        // TODO: Send race results to server
        if (isConnected)
        {
            // Format and send race results
        }
    }
    
    void OnReceivePlayerData(string jsonData)
    {
        // TODO: Handle incoming player data from server
        // Update other players' positions
    }
}

// ===== CAMERA CONTROLLER =====
using UnityEngine;

public class CarCameraController : MonoBehaviour
{
    [Header("Camera Settings")]
    public Transform target;
    public float distance = 6f;
    public float height = 2f;
    public float damping = 5f;
    public float rotationDamping = 5f;
    
    void LateUpdate()
    {
        if (target == null) return;
        
        Vector3 wantedPosition = target.position - target.forward * distance + Vector3.up * height;
        transform.position = Vector3.Slerp(transform.position, wantedPosition, damping * Time.deltaTime);
        
        Quaternion wantedRotation = Quaternion.LookRotation(target.position - transform.position, target.up);
        transform.rotation = Quaternion.Slerp(transform.rotation, wantedRotation, rotationDamping * Time.deltaTime);
    }
}

// ===== MINIMAP SYSTEM =====
using UnityEngine;

public class MinimapController : MonoBehaviour
{
    [Header("Minimap Settings")]
    public Transform player;
    public float mapSize = 100f;
    
    void LateUpdate()
    {
        if (player != null)
        {
            Vector3 newPosition = player.position;
            newPosition.y = transform.position.y;
            transform.position = newPosition;
            
            transform.rotation = Quaternion.Euler(90f, player.eulerAngles.y, 0f);
        }
    }
}