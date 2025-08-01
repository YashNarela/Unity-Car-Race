// 1. ENHANCED CAR CONTROLLER (Based on your existing script)
using UnityEngine;
using System.Collections;

public class CarController : MonoBehaviour
{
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

    [Header("Nitro System")]
    public float nitroForceMultiplier = 2.5f;
    public float maxNitro = 100f;
    public float nitroConsumptionRate = 25f;
    public float nitroRegenRate = 5f;
    public ParticleSystem nitroEffect;

    [Header("Mobile Controls")]
    public bool isMobileInput = true;

    [Header("Network Settings")]
    public string playerId;
    public bool isLocalPlayer = false;
    public Material playerMaterial;

    private Rigidbody rb;
    private float motorInput;
    private float steerInput;
    private float brakeInput;
    
    // Nitro system
    private float currentNitro = 100f;
    private bool isNitroActive = false;
    
    // Network state
    private Vector3 networkPosition;
    private Quaternion networkRotation;
    private float networkSpeed;
    private bool networkNitroActive;
    
    // Mobile input
    private float mobileSteer = 0f;
    private float mobileMotor = 0f;
    private bool mobileBrake = false;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        rb.centerOfMass = new Vector3(0, -0.5f, 0);
        
        // Network initialization
        if (!isLocalPlayer)
        {
            rb.isKinematic = true; // Non-local players are kinematic
        }
        
        // Set player material color
        if (playerMaterial != null)
        {
            GetComponent<Renderer>().material = playerMaterial;
        }
    }

    void FixedUpdate()
    {
        if (isLocalPlayer)
        {
            GetInputs();
            ApplyMotor();
            ApplySteering();
            ApplyBrake();
            ApplyDownForce();
            LimitSpeed();
            HandleNitro();
            
            // Send state to backend
            SendCarStateToNetwork();
        }
        else
        {
            // Interpolate network player position
            InterpolateNetworkPlayer();
        }
        
        UpdateWheels();
        ImproveGrip(wheelRL);
        ImproveGrip(wheelRR);
    }

    void GetInputs()
    {
        if (isMobileInput)
        {
            motorInput = mobileMotor;
            steerInput = mobileSteer;
            brakeInput = mobileBrake ? 1f : 0f;
        }
        else
        {
            motorInput = Input.GetAxis("Vertical");
            steerInput = Input.GetAxis("Horizontal");
            brakeInput = Input.GetKey(KeyCode.Space) ? 1f : 0f;
            
            if (Input.GetKeyDown(KeyCode.LeftShift))
            {
                ToggleNitro();
            }
        }
    }

    // Mobile input methods
    public void SetMobileSteer(float value) { mobileSteer = value; }
    public void SetMobileMotor(float value) { mobileMotor = value; }
    public void SetMobileBrake(bool value) { mobileBrake = value; }
    
    public void ToggleNitro()
    {
        if (currentNitro > 0)
        {
            isNitroActive = !isNitroActive;
            if (nitroEffect != null)
            {
                if (isNitroActive)
                    nitroEffect.Play();
                else
                    nitroEffect.Stop();
            }
        }
        else
        {
            isNitroActive = false;
            if (nitroEffect != null) nitroEffect.Stop();
        }
    }

    void HandleNitro()
    {
        if (isNitroActive && currentNitro > 0)
        {
            currentNitro -= nitroConsumptionRate * Time.fixedDeltaTime;
            if (currentNitro <= 0)
            {
                currentNitro = 0;
                isNitroActive = false;
                if (nitroEffect != null) nitroEffect.Stop();
            }
        }
        else if (!isNitroActive && currentNitro < maxNitro)
        {
            currentNitro += nitroRegenRate * Time.fixedDeltaTime;
            currentNitro = Mathf.Clamp(currentNitro, 0, maxNitro);
        }
    }

    void ApplyMotor()
    {
        float torque = motorInput * motorForce;
        
        if (isNitroActive && currentNitro > 0)
        {
            torque *= nitroForceMultiplier;
        }
        
        wheelRL.motorTorque = torque;
        wheelRR.motorTorque = torque;
    }

    void ApplySteering()
    {
        float speedFactor = Mathf.Clamp01(rb.linearVelocity.magnitude / 50f);
        float steerAngle = steerInput * maxSteerAngle * (1 - speedFactor * 0.5f);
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
        float maxSpeedMS = maxSpeed / 3.6f;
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
        if (col != null && mesh != null)
        {
            Vector3 pos;
            Quaternion rot;
            col.GetWorldPose(out pos, out rot);
            mesh.position = pos;
            mesh.rotation = rot;
        }
    }

    // Network methods
    void SendCarStateToNetwork()
    {
        if (NetworkManager.Instance != null)
        {
            CarNetworkState state = new CarNetworkState
            {
                playerId = this.playerId,
                position = transform.position,
                rotation = transform.rotation,
                speed = rb.linearVelocity.magnitude * 3.6f, // km/h
                isNitroActive = this.isNitroActive,
                nitroAmount = this.currentNitro,
                timestamp = System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
            };
            
            NetworkManager.Instance.SendCarState(state);
        }
    }
    
    public void ReceiveNetworkState(CarNetworkState state)
    {
        if (!isLocalPlayer)
        {
            networkPosition = state.position;
            networkRotation = state.rotation;
            networkSpeed = state.speed;
            networkNitroActive = state.isNitroActive;
            
            // Update nitro effect for network players
            if (nitroEffect != null)
            {
                if (networkNitroActive && !nitroEffect.isPlaying)
                    nitroEffect.Play();
                else if (!networkNitroActive && nitroEffect.isPlaying)
                    nitroEffect.Stop();
            }
        }
    }
    
    void InterpolateNetworkPlayer()
    {
        float lerpSpeed = 10f;
        transform.position = Vector3.Lerp(transform.position, networkPosition, Time.fixedDeltaTime * lerpSpeed);
        transform.rotation = Quaternion.Lerp(transform.rotation, networkRotation, Time.fixedDeltaTime * lerpSpeed);
    }

    // Public getters
    public float GetCurrentSpeed() => rb.linearVelocity.magnitude * 3.6f;
    public float GetNitroPercentage() => (currentNitro / maxNitro) * 100f;
    public void AddNitro(float amount) => currentNitro = Mathf.Clamp(currentNitro + amount, 0, maxNitro);
    public Vector3 GetVelocity() => rb.linearVelocity;
}

// 2. RACE MANAGER WITH BACKEND INTEGRATION
using UnityEngine;
using System.Collections.Generic;
using System.Linq;

public class RaceManager : MonoBehaviour
{
    [Header("Race Settings")]
    public float raceDuration = 180f; // 3 minutes
    public int totalLaps = 3;
    public Transform[] checkpoints;
    public Transform startLine;
    
    [Header("Players")]
    public List<CarController> localPlayers = new List<CarController>();
    
    private float raceTimer;
    private bool raceActive = false;
    private bool raceFinished = false;
    private Dictionary<string, PlayerRaceData> playerData = new Dictionary<string, PlayerRaceData>();
    private List<string> finishOrder = new List<string>();
    
    public static RaceManager Instance;
    
    // Events for UI updates
    public System.Action<PlayerRaceData[]> OnLeaderboardUpdate;
    public System.Action<string> OnRaceWinner;
    public System.Action<float> OnTimerUpdate;
    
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
        if (raceActive && !raceFinished)
        {
            raceTimer -= Time.deltaTime;
            OnTimerUpdate?.Invoke(raceTimer);
            
            if (raceTimer <= 0)
            {
                EndRace();
            }
            
            UpdateLeaderboard();
        }
    }
    
    void InitializeRace()
    {
        raceTimer = raceDuration;
        
        // Initialize local players
        foreach (var player in localPlayers)
        {
            if (!string.IsNullOrEmpty(player.playerId))
            {
                playerData[player.playerId] = new PlayerRaceData
                {
                    playerId = player.playerId,
                    currentLap = 0,
                    currentCheckpoint = 0,
                    totalDistance = 0f,
                    position = 1,
                    isFinished = false,
                    bestLapTime = float.MaxValue
                };
            }
        }
    }
    
    public void StartRace()
    {
        raceActive = true;
        raceFinished = false;
        
        // Send race start to backend
        NetworkManager.Instance?.SendRaceStart();
    }
    
    public void AddNetworkPlayer(string playerId)
    {
        if (!playerData.ContainsKey(playerId))
        {
            playerData[playerId] = new PlayerRaceData
            {
                playerId = playerId,
                currentLap = 0,
                currentCheckpoint = 0,
                totalDistance = 0f,
                position = playerData.Count + 1,
                isFinished = false,
                bestLapTime = float.MaxValue
            };
        }
    }
    
    void UpdateLeaderboard()
    {
        var sortedPlayers = playerData.Values
            .OrderByDescending(p => p.currentLap)
            .ThenByDescending(p => p.totalDistance)
            .ThenBy(p => p.bestLapTime)
            .ToArray();
            
        for (int i = 0; i < sortedPlayers.Length; i++)
        {
            sortedPlayers[i].position = i + 1;
        }
        
        OnLeaderboardUpdate?.Invoke(sortedPlayers);
    }
    
    public void PlayerPassedCheckpoint(string playerId, int checkpointIndex)
    {
        if (!playerData.ContainsKey(playerId) || raceFinished) return;
        
        var data = playerData[playerId];
        
        // Validate checkpoint sequence
        int expectedCheckpoint = (data.currentCheckpoint + 1) % checkpoints.Length;
        if (checkpointIndex != expectedCheckpoint) return;
        
        data.currentCheckpoint = checkpointIndex;
        
        // Calculate distance
        Vector3 checkpointPos = checkpoints[checkpointIndex].position;
        data.totalDistance += Vector3.Distance(data.lastPosition, checkpointPos);
        data.lastPosition = checkpointPos;
        
        // Check if lap completed
        if (checkpointIndex == 0 && data.currentCheckpoint != data.currentLap)
        {
            data.currentLap++;
            float lapTime = Time.time - data.lapStartTime;
            if (lapTime < data.bestLapTime)
            {
                data.bestLapTime = lapTime;
            }
            data.lapStartTime = Time.time;
            
            if (data.currentLap >= totalLaps)
            {
                PlayerFinishedRace(playerId);
            }
        }
        
        // Send checkpoint data to backend
        NetworkManager.Instance?.SendCheckpointData(playerId, checkpointIndex, data.currentLap);
    }
    
    void PlayerFinishedRace(string playerId)
    {
        if (playerData.ContainsKey(playerId) && !playerData[playerId].isFinished)
        {
            playerData[playerId].isFinished = true;
            playerData[playerId].finishTime = raceDuration - raceTimer;
            finishOrder.Add(playerId);
            
            // Check if this is the first player to finish
            if (finishOrder.Count == 1)
            {
                OnRaceWinner?.Invoke(playerId);
                EndRace();
            }
        }
    }
    
    void EndRace()
    {
        raceActive = false;
        raceFinished = true;
        
        // Determine final results
        var finalResults = playerData.Values
            .OrderBy(p => p.isFinished ? finishOrder.IndexOf(p.playerId) : int.MaxValue)
            .ThenByDescending(p => p.currentLap)
            .ThenByDescending(p => p.totalDistance)
            .ToArray();
        
        // Send results to backend
        NetworkManager.Instance?.SendRaceResults(finalResults);
    }
    
    // Backend state updates
    public void UpdatePlayerState(string playerId, int lap, int checkpoint, float distance)
    {
        if (playerData.ContainsKey(playerId))
        {
            var data = playerData[playerId];
            data.currentLap = lap;
            data.currentCheckpoint = checkpoint;
            data.totalDistance = distance;
        }
    }
    
    public PlayerRaceData GetPlayerData(string playerId)
    {
        return playerData.ContainsKey(playerId) ? playerData[playerId] : null;
    }
    
    public float GetRemainingTime() => raceTimer;
    public bool IsRaceActive() => raceActive;
    public PlayerRaceData[] GetLeaderboard() => playerData.Values.OrderBy(p => p.position).ToArray();
}

// 3. PLAYER RACE DATA (Backend Compatible)
[System.Serializable]
public class PlayerRaceData
{
    public string playerId;
    public int currentLap;
    public int currentCheckpoint;
    public float totalDistance;
    public int position;
    public bool isFinished;
    public float finishTime;
    public float bestLapTime;
    public Vector3 lastPosition;
    public float lapStartTime;
}

// 4. NETWORK MANAGER FOR COLYSEUS INTEGRATION
using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class NetworkManager : MonoBehaviour
{
    [Header("Colyseus Settings")]
    public string serverURL = "ws://localhost:2567";
    public string roomName = "racing_room";
    
    public static NetworkManager Instance;
    
    // Colyseus room connection (you'll implement this with Colyseus SDK)
    // private Room<RaceRoomState> room;
    
    private Dictionary<string, CarController> networkPlayers = new Dictionary<string, CarController>();
    
    void Awake()
    {
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }
    
    void Start()
    {
        ConnectToRoom();
    }
    
    async void ConnectToRoom()
    {
        // Colyseus connection code will go here
        Debug.Log("Connecting to Colyseus room...");
        
        // Example connection (implement with Colyseus SDK):
        /*
        try
        {
            room = await client.JoinOrCreate<RaceRoomState>(roomName);
            
            room.OnStateChange += OnRoomStateChange;
            room.OnMessage<CarNetworkState>("car_update", OnCarUpdate);
            room.OnMessage<PlayerJoinedMessage>("player_joined", OnPlayerJoined);
            room.OnMessage<PlayerLeftMessage>("player_left", OnPlayerLeft);
        }
        catch (Exception e)
        {
            Debug.LogError($"Failed to connect: {e.Message}");
        }
        */
    }
    
    public void SendCarState(CarNetworkState state)
    {
        // Send to Colyseus room
        // room?.Send("car_update", state);
        Debug.Log($"Sending car state for player {state.playerId}");
    }
    
    public void SendRaceStart()
    {
        // room?.Send("race_start");
        Debug.Log("Race started");
    }
    
    public void SendCheckpointData(string playerId, int checkpoint, int lap)
    {
        var data = new CheckpointData
        {
            playerId = playerId,
            checkpoint = checkpoint,
            lap = lap,
            timestamp = System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
        };
        
        // room?.Send("checkpoint_passed", data);
        Debug.Log($"Player {playerId} passed checkpoint {checkpoint}");
    }
    
    public void SendRaceResults(PlayerRaceData[] results)
    {
        // room?.Send("race_finished", results);
        Debug.Log("Race finished, sending results");
    }
    
    // Network message handlers
    void OnCarUpdate(CarNetworkState state)
    {
        if (networkPlayers.ContainsKey(state.playerId))
        {
            networkPlayers[state.playerId].ReceiveNetworkState(state);
        }
    }
    
    void OnPlayerJoined(string playerId)
    {
        Debug.Log($"Player {playerId} joined");
        SpawnNetworkPlayer(playerId);
    }
    
    void OnPlayerLeft(string playerId)
    {
        Debug.Log($"Player {playerId} left");
        RemoveNetworkPlayer(playerId);
    }
    
    void SpawnNetworkPlayer(string playerId)
    {
        // Spawn network player car
        GameObject networkCar = Instantiate(Resources.Load<GameObject>("NetworkCarPrefab"));
        CarController controller = networkCar.GetComponent<CarController>();
        controller.playerId = playerId;
        controller.isLocalPlayer = false;
        
        networkPlayers[playerId] = controller;
        RaceManager.Instance?.AddNetworkPlayer(playerId);
    }
    
    void RemoveNetworkPlayer(string playerId)
    {
        if (networkPlayers.ContainsKey(playerId))
        {
            Destroy(networkPlayers[playerId].gameObject);
            networkPlayers.Remove(playerId);
        }
    }
}

// 5. NETWORK DATA STRUCTURES
[System.Serializable]
public class CarNetworkState
{
    public string playerId;
    public Vector3 position;
    public Quaternion rotation;
    public float speed;
    public bool isNitroActive;
    public float nitroAmount;
    public long timestamp;
}

[System.Serializable]
public class CheckpointData
{
    public string playerId;
    public int checkpoint;
    public int lap;
    public long timestamp;
}

// 6. ENHANCED TRACK PIECE POOL
using UnityEngine;
using System.Collections.Generic;

public class TrackPiecePool : MonoBehaviour
{
    [Header("Track Pieces")]
    public GameObject[] straightPieces;
    public GameObject[] curvePieces;
    public GameObject[] nitroTrackPieces; // Pieces with nitro
    
    [Header("Pool Settings")]
    public int poolSize = 30;
    public float nitroSpawnChance = 0.3f;
    
    private Queue<GameObject> availablePieces = new Queue<GameObject>();
    private List<GameObject> activePieces = new List<GameObject>();
    private Transform poolParent;
    
    public static TrackPiecePool Instance;
    
    void Awake()
    {
        Instance = this;
        poolParent = new GameObject("TrackPool").transform;
        InitializePool();
    }
    
    void InitializePool()
    {
        // Create mixed pool of track pieces
        for (int i = 0; i < poolSize; i++)
        {
            GameObject piece;
            
            if (Random.value < nitroSpawnChance && nitroTrackPieces.Length > 0)
            {
                piece = Instantiate(nitroTrackPieces[Random.Range(0, nitroTrackPieces.Length)]);
            }
            else
            {
                bool useCurve = Random.value < 0.4f;
                if (useCurve && curvePieces.Length > 0)
                {
                    piece = Instantiate(curvePieces[Random.Range(0, curvePieces.Length)]);
                }
                else
                {
                    piece = Instantiate(straightPieces[Random.Range(0, straightPieces.Length)]);
                }
            }
            
            piece.transform.SetParent(poolParent);
            piece.SetActive(false);
            availablePieces.Enqueue(piece);
        }
    }
    
    public GameObject GetTrackPiece(Vector3 position, Quaternion rotation)
    {
        GameObject piece;
        
        if (availablePieces.Count > 0)
        {
            piece = availablePieces.Dequeue();
        }
        else
        {
            // Pool exhausted, create new piece
            piece = Instantiate(straightPieces[Random.Range(0, straightPieces.Length)]);
        }
        
        piece.transform.position = position;
        piece.transform.rotation = rotation;
        piece.SetActive(true);
        activePieces.Add(piece);
        
        return piece;
    }
    
    public void ReturnTrackPiece(GameObject piece)
    {
        if (activePieces.Contains(piece))
        {
            activePieces.Remove(piece);
            piece.SetActive(false);
            piece.transform.SetParent(poolParent);
            availablePieces.Enqueue(piece);
        }
    }
}

// 7. MINIMAP SYSTEM
using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class MinimapManager : MonoBehaviour
{
    [Header("Minimap Settings")]
    public Camera minimapCamera;
    public RectTransform minimapPanel;
    public GameObject playerDotPrefab;
    public float mapScale = 0.1f;
    public float trackBounds = 100f;
    
    private Dictionary<string, RectTransform> playerDots = new Dictionary<string, RectTransform>();
    private RectTransform localPlayerDot;
    
    void Start()
    {
        SetupMinimap();
    }
    
    void SetupMinimap()
    {
        if (minimapCamera == null)
        {
            GameObject mapCamObj = new GameObject("MinimapCamera");
            minimapCamera = mapCamObj.AddComponent<Camera>();
            minimapCamera.orthographic = true;
            minimapCamera.orthographicSize = trackBounds;
            minimapCamera.transform.position = new Vector3(0, 100, 0);
            minimapCamera.transform.rotation = Quaternion.Euler(90, 0, 0);
        }
    }
    
    public void AddPlayerToMinimap(string playerId, bool isLocalPlayer = false)
    {
        if (!playerDots.ContainsKey(playerId))
        {
            GameObject dot = Instantiate(playerDotPrefab, minimapPanel);
            RectTransform dotRect = dot.GetComponent<RectTransform>();
            
            // Color code players
            Image dotImage = dot.GetComponent<Image>();
            if (isLocalPlayer)
            {
                dotImage.color = Color.green;
                localPlayerDot = dotRect;
            }
            else
            {
                dotImage.color = Color.red;
            }
            
            playerDots[playerId] = dotRect;
        }
    }
    
    public void UpdatePlayerPosition(string playerId, Vector3 worldPosition)
    {
        if (playerDots.ContainsKey(playerId))
        {
            Vector2 minimapPos = WorldToMinimapPosition(worldPosition);
            playerDots[playerId].anchoredPosition = minimapPos;
        }
    }
    
    Vector2 WorldToMinimapPosition(Vector3 worldPos)
    {
        float mapWidth = minimapPanel.rect.width;
        float mapHeight = minimapPanel.rect.height;
        
        float x = (worldPos.x / trackBounds) * (mapWidth / 2f);
        float y = (worldPos.z / trackBounds) * (mapHeight / 2f);
        
        return new Vector2(x, y);
    }
    
    void Update()
    {
        // Update all player positions
        if (RaceManager.Instance != null)
        {
            foreach (var player in RaceManager.Instance.localPlayers)
            {
                if (player.isLocalPlayer)
                {
                    UpdatePlayerPosition(player.playerId, player.transform.position);
                }
            }
        }
    }
    
    public void RemovePlayerFromMinimap(string playerId)
    {
        if (playerDots.ContainsKey(playerId))
        {
            Destroy(playerDots[playerId].gameObject);
            playerDots.Remove(playerId);
        }
    }
}

// 8. ENHANCED UI MANAGER
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class UIManager : MonoBehaviour
{
    [Header("Race UI")]
    public TextMeshProUGUI timerText;
    public TextMeshProUGUI speedText;
    public TextMeshProUGUI positionText;
    public TextMeshProUGUI lapText;
    public Slider nitroSlider;
    public TextMeshProUGUI nitroPercentText;
    
    [Header("Mobile Controls")]
    public Button leftButton;
    public Button rightButton;
    public Button accelerateButton;
    public Button brakeButton;
    public Button nitroButton;
    public Slider steeringSlider;
    
    [Header("Leaderboard")]
    public Transform leaderboardParent;
    public GameObject leaderboardEntryPrefab;
    
    [Header("Results")]
    public GameObject raceResultsPanel;
    public TextMeshProUGUI winnerText;
    public Transform resultsListParent;
    
    private CarController localPlayer;
    private List<GameObject> leaderboardEntries = new List<GameObject>();
    
    public static UIManager Instance;
    
    void Awake()
    {
        Instance = this;
    }
    
    void Start()
    {
        FindLocalPlayer();
        SetupMobileControls();
        SetupRaceManagerEvents();
    }
    
    void FindLocalPlayer()
    {
        if (RaceManager.Instance != null)
        {
            foreach (var player in RaceManager.Instance.localPlayers)
            {
                if (player.isLocalPlayer)
                {
                    localPlayer = player;
                    break;
                }
            }
        }
    }
    
    void SetupMobileControls()
    {
        // Nitro button
        nitroButton.onClick.AddListener(() => localPlayer?.ToggleNitro());
        
        // Steering slider
        steeringSlider.onValueChanged.AddListener((value) => 
        {
            float steerValue = (value - 0.5f) * 2f; // Convert 0-1 to -1 to 1
            localPlayer?.SetMobileSteer(steerValue);
        });
        
        // Directional buttons with hold detection
        AddButtonHoldHandler(leftButton, () => localPlayer?.SetMobileSteer(-1f), () => localPlayer?.SetMobileSteer(0f));
        AddButtonHoldHandler(rightButton, () => localPlayer?.SetMobileSteer(1f), () => localPlayer?.SetMobileSteer(0f));
        AddButtonHoldHandler(accelerateButton, () => localPlayer?.SetMobileMotor(1f), () => localPlayer?.SetMobileMotor(0f));
        AddButtonHoldHandler(brakeButton, () => localPlayer?.SetMobileBrake(true), () => localPlayer?.SetMobileBrake(false));
    }
    
    void AddButtonHoldHandler(Button button, System.Action onPress, System.Action onRelease)
    {
        var handler = button.gameObject.AddComponent<ButtonHoldHandler>();
        handler.onPointerDown = onPress;
        handler.onPointerUp = onRelease;
    }
    
    void SetupRaceManagerEvents()
    {
        if (RaceManager.Instance != null)
        {
            RaceManager.Instance.OnTimerUpdate += UpdateTimer;
            RaceManager.Instance.OnLeaderboardUpdate += UpdateLeaderboard;
            RaceManager.Instance.OnRaceWinner += ShowRaceWinner;
        }
    }
    
    void Update()
    {
        UpdateRaceUI();
    }
    
    void UpdateRaceUI()
    {
        if (localPlayer == null) return;
        
        // Update speed
        speedText.text = $"{localPlayer.GetCurrentSpeed():F0} km/h";
        
        // Update nitro
        float nitroPercent = localPlayer.GetNitroPercentage();
        nitroSlider.value = nitroPercent / 100f;
        nitroPercentText.text = $"{nitroPercent:F0}%";
        
        // Update position and lap
        var playerData = RaceManager.Instance?.GetPlayerData(localPlayer.playerId);
        if (playerData != null)
        {
            positionText.text = $"Position: {playerData.position}";
            lapText.text = $"Lap: {playerData.currentLap + 1}/{RaceManager.Instance.totalLaps}";
        }
    }
    
    void UpdateTimer(float remainingTime)
    {
        int minutes = Mathf.FloorToInt(remainingTime / 60);
        int seconds = Mathf.FloorToInt(remainingTime % 60);
        timerText.text = $"{minutes:00}:{seconds:00}";
    }
    
    void UpdateLeaderboard(PlayerRaceData[] leaderboard)
    {
        // Clear existing entries
        foreach (var entry in leaderboardEntries)
        {
            Destroy(entry);
        }
        leaderboardEntries.Clear();
        
        // Create new entries
        for (int i = 0; i < leaderboard.Length && i < 8; i++) // Show top 8
        {
            GameObject entry = Instantiate(leaderboardEntryPrefab, leaderboardParent);
            var texts = entry.GetComponentsInChildren<TextMeshProUGUI>();
            
            if (texts.Length >= 3)
            {
                texts[0].text = $"{leaderboard[i].position}";
                texts[1].text = $"Player {leaderboard[i].playerId}";
                texts[2].text = $"Lap {leaderboard[i].currentLap + 1}";
            }
            
            leaderboardEntries.Add(entry);
        }
    }
    
    void ShowRaceWinner(string winnerId)
    {
        raceResultsPanel.SetActive(true);
        winnerText.text = $"Player {winnerId} Wins!";
        
        // Show final results
        var finalResults = RaceManager.Instance?.GetLeaderboard();
        if (finalResults != null)
        {
            DisplayFinalResults(finalResults);
        }
    }
    
    void DisplayFinalResults(PlayerRaceData[] results)
    {
        foreach (Transform child in resultsListParent)
        {
            Destroy(child.gameObject);
        }
        
        for (int i = 0; i < results.Length; i++)
        {
            GameObject resultEntry = Instantiate(leaderboardEntryPrefab, resultsListParent);
            var texts = resultEntry.GetComponentsInChildren<TextMeshProUGUI>();
            
            if (texts.Length >= 4)
            {
                texts[0].text = $"{i + 1}";
                texts[1].text = $"Player {results[i].playerId}";
                texts[2].text = results[i].isFinished ? $"{results[i].finishTime:F2}s" : "DNF";
                texts[3].text = $"{results[i].currentLap} laps";
            }
        }
    }
}

// 9. BUTTON HOLD HANDLER FOR MOBILE CONTROLS
using UnityEngine;
using UnityEngine.EventSystems;
using System;

public class ButtonHoldHandler : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    public Action onPointerDown;
    public Action onPointerUp;
    
    public void OnPointerDown(PointerEventData eventData)
    {
        onPointerDown?.Invoke();
    }
    
    public void OnPointerUp(PointerEventData eventData)
    {
        onPointerUp?.Invoke();
    }
}

// 10. ENHANCED NITRO PICKUP
using UnityEngine;
using System.Collections;

public class NitroPickup : MonoBehaviour
{
    [Header("Nitro Settings")]
    public float nitroAmount = 30f;
    public float respawnTime = 15f;
    public AudioClip pickupSound;
    public ParticleSystem pickupEffect;
    
    private bool isCollected = false;
    private Renderer objectRenderer;
    private Collider objectCollider;
    private AudioSource audioSource;
    
    void Start()
    {
        objectRenderer = GetComponent<Renderer>();
        objectCollider = GetComponent<Collider>();
        audioSource = GetComponent<AudioSource>();
        
        // Add glowing effect
        StartCoroutine(GlowEffect());
    }
    
    void OnTriggerEnter(Collider other)
    {
        if (isCollected) return;
        
        CarController car = other.GetComponent<CarController>();
        if (car != null && car.isLocalPlayer)
        {
            car.AddNitro(nitroAmount);
            CollectNitro();
            
            // Send pickup to network
            NetworkManager.Instance?.SendNitroPickup(transform.position, car.playerId);
        }
    }
    
    public void CollectNitro()
    {
        if (isCollected) return;
        
        isCollected = true;
        objectRenderer.enabled = false;
        objectCollider.enabled = false;
        
        // Play effects
        if (pickupSound != null && audioSource != null)
        {
            audioSource.PlayOneShot(pickupSound);
        }
        
        if (pickupEffect != null)
        {
            pickupEffect.Play();
        }
        
        // Respawn after delay
        StartCoroutine(RespawnAfterDelay());
    }
    
    IEnumerator RespawnAfterDelay()
    {
        yield return new WaitForSeconds(respawnTime);
        RespawnNitro();
    }
    
    void RespawnNitro()
    {
        isCollected = false;
        objectRenderer.enabled = true;
        objectCollider.enabled = true;
    }
    
    IEnumerator GlowEffect()
    {
        float time = 0;
        Color originalColor = objectRenderer.material.color;
        
        while (true)
        {
            if (!isCollected)
            {
                time += Time.deltaTime * 2f;
                float intensity = (Mathf.Sin(time) + 1) * 0.5f;
                Color glowColor = Color.Lerp(originalColor, Color.cyan, intensity * 0.5f);
                objectRenderer.material.color = glowColor;
            }
            yield return null;
        }
    }
}

// 11. CHECKPOINT SYSTEM WITH NETWORK SYNC
using UnityEngine;

public class Checkpoint : MonoBehaviour
{
    [Header("Checkpoint Settings")]
    public int checkpointIndex;
    public bool isFinishLine = false;
    public ParticleSystem checkpointEffect;
    
    private void OnTriggerEnter(Collider other)
    {
        CarController car = other.GetComponent<CarController>();
        if (car != null && car.isLocalPlayer)
        {
            // Trigger checkpoint effect
            if (checkpointEffect != null)
            {
                checkpointEffect.Play();
            }
            
            // Notify race manager
            RaceManager.Instance?.PlayerPassedCheckpoint(car.playerId, checkpointIndex);
        }
    }
    
    private void OnDrawGizmos()
    {
        // Visual indicator in editor
        Gizmos.color = isFinishLine ? Color.green : Color.yellow;
        Gizmos.DrawWireCube(transform.position, GetComponent<BoxCollider>().size);
        
        // Draw checkpoint number
        #if UNITY_EDITOR
        UnityEditor.Handles.Label(transform.position + Vector3.up * 2, $"CP {checkpointIndex}");
        #endif
    }
}

// 12. TRACK GENERATOR (OPTIONAL - FOR PROCEDURAL TRACKS)
using UnityEngine;
using System.Collections.Generic;

public class TrackGenerator : MonoBehaviour
{
    [Header("Track Generation")]
    public int trackLength = 20;
    public float pieceLength = 10f;
    public Transform startPosition;
    
    private List<GameObject> generatedTrack = new List<GameObject>();
    private Vector3 currentPosition;
    private Quaternion currentRotation;
    
    void Start()
    {
        GenerateTrack();
    }
    
    void GenerateTrack()
    {
        currentPosition = startPosition.position;
        currentRotation = startPosition.rotation;
        
        for (int i = 0; i < trackLength; i++)
        {
            GameObject piece = TrackPiecePool.Instance.GetTrackPiece(currentPosition, currentRotation);
            generatedTrack.Add(piece);
            
            // Calculate next position
            currentPosition += currentRotation * Vector3.forward * pieceLength;
            
            // Randomly rotate for curves
            if (Random.value < 0.3f)
            {
                float randomRotation = Random.Range(-30f, 30f);
                currentRotation *= Quaternion.Euler(0, randomRotation, 0);
            }
        }
        
        // Close the loop - connect last piece to first
        Vector3 directionToStart = (startPosition.position - currentPosition).normalized;
        currentRotation = Quaternion.LookRotation(directionToStart);
        GameObject finalPiece = TrackPiecePool.Instance.GetTrackPiece(currentPosition, currentRotation);
        generatedTrack.Add(finalPiece);
    }
}

// 13. COLYSEUS INTEGRATION EXTENSIONS
public static class NetworkExtensions
{
    // Extension methods for Colyseus integration
    public static void SendNitroPickup(this NetworkManager manager, Vector3 position, string playerId)
    {
        var data = new NitroPickupData
        {
            position = position,
            playerId = playerId,
            timestamp = System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
        };
        
        // manager.room?.Send("nitro_pickup", data);
        Debug.Log($"Player {playerId} collected nitro at {position}");
    }
    
    public static void SendLapComplete(this NetworkManager manager, string playerId, float lapTime)
    {
        var data = new LapCompleteData
        {
            playerId = playerId,
            lapTime = lapTime,
            timestamp = System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
        };
        
        // manager.room?.Send("lap_complete", data);
        Debug.Log($"Player {playerId} completed lap in {lapTime}s");
    }
}

[System.Serializable]
public class NitroPickupData
{
    public Vector3 position;
    public string playerId;
    public long timestamp;
}

[System.Serializable]
public class LapCompleteData
{
    public string playerId;
    public float lapTime;
    public long timestamp;
}