using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Player Prefab")]
    [Tooltip("Drag your Player / XR Rig prefab from the Project folder here.")]
    public GameObject playerPrefab;

    [Header("Door Tracking")]
    // Index 0 = Door 0, Index 1 = Door 1, Index 2 = Door 2, Index 3 = Door 3, Index 4 = Door 5
    public bool[] completedDoors = new bool[5];

    [Tooltip("-1 = Starting / Reload location, 0-4 = Spawn at corresponding Door SpawnPoint")]
    public int lastDoorUsed = -1;

    [System.Serializable]
    private class SaveData
    {
        public bool[] completedDoors;
    }

    private const string SaveFileName = "savegame.json";
    private string SavePath => Path.Combine(Application.persistentDataPath, SaveFileName);

    // Snapshot of what was last written to disk, used to detect changes
    private bool[] lastSavedState;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            SceneManager.sceneLoaded += OnSceneLoaded;

            Debug.Log($"GameManager: Save path is {SavePath}");
            LoadProgress();
            lastSavedState = (bool[])completedDoors.Clone();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }
    }

    // Auto-save: detects any change to completedDoors, even direct writes from other scripts
    private void Update()
    {
        if (HasProgressChanged())
        {
            SaveProgress();
        }
    }

    // Safety net so stopping the game never loses progress
    private void OnApplicationQuit()
    {
        if (HasProgressChanged())
        {
            SaveProgress();
        }
    }

    private bool HasProgressChanged()
    {
        if (lastSavedState == null || lastSavedState.Length != completedDoors.Length) return true;

        for (int i = 0; i < completedDoors.Length; i++)
        {
            if (completedDoors[i] != lastSavedState[i]) return true;
        }
        return false;
    }

    // ---------------- Door progress API ----------------

    public bool IsDoorCompleted(int doorIndex)
    {
        return doorIndex >= 0 && doorIndex < completedDoors.Length && completedDoors[doorIndex];
    }

    /// <summary>
    /// Marks a door as completed (or not) and saves immediately if the value changed.
    /// </summary>
    public void SetDoorCompleted(int doorIndex, bool completed = true)
    {
        if (doorIndex < 0 || doorIndex >= completedDoors.Length)
        {
            Debug.LogWarning($"GameManager: Door index {doorIndex} is out of range.");
            return;
        }

        if (completedDoors[doorIndex] == completed) return;

        completedDoors[doorIndex] = completed;
        SaveProgress();
    }

    /// <summary>
    /// Checks if the first 4 doors (indices 0, 1, 2, and 3) have all been completed.
    /// </summary>
    public bool AreFirst4DoorsCompleted()
    {
        for (int i = 0; i < completedDoors.Length; i++)
        {
            if (!completedDoors[i]) return false;
        }
        return true;
    }

    /// <summary>
    /// Resets progress/last door used to restart fresh at the default starting location.
    /// </summary>
    public void RestartGame()
    {
        lastDoorUsed = -1;
        System.Array.Clear(completedDoors, 0, completedDoors.Length);
        SaveProgress(); // overwrite the save with the cleared state
        SceneManager.LoadScene("HubScene"); // Change to your Hub scene name
    }

    // ---------------- Save / Load ----------------

    public void SaveProgress()
    {
        try
        {
            string json = JsonUtility.ToJson(new SaveData { completedDoors = completedDoors });

            // Write to a temp file first so a crash mid-write can't corrupt the real save.
            string tempPath = SavePath + ".tmp";
            File.WriteAllText(tempPath, json);
            if (File.Exists(SavePath)) File.Delete(SavePath);
            File.Move(tempPath, SavePath);

            lastSavedState = (bool[])completedDoors.Clone();
        }
        catch (System.Exception e)
        {
            Debug.LogError($"GameManager: Failed to save progress: {e.Message}");
        }
    }

    private void LoadProgress()
    {
        if (!File.Exists(SavePath)) return; // first run, keep defaults

        try
        {
            string json = File.ReadAllText(SavePath);
            SaveData data = JsonUtility.FromJson<SaveData>(json);

            if (data?.completedDoors == null) return;

            // Copy over safely in case the number of doors changed between versions.
            int count = Mathf.Min(completedDoors.Length, data.completedDoors.Length);
            for (int i = 0; i < count; i++)
            {
                completedDoors[i] = data.completedDoors[i];
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"GameManager: Failed to load progress: {e.Message}");
        }
    }

    /// <summary>
    /// Wipes the save file. Also available from the component's context menu in the Inspector.
    /// </summary>
    [ContextMenu("Delete Save File")]
    public void DeleteSave()
    {
        if (File.Exists(SavePath)) File.Delete(SavePath);
    }

    // ---------------- Scene / spawning (unchanged) ----------------

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        SpawnPlayerAtDoor();
    }

    private void SpawnPlayerAtDoor()
    {
        if (playerPrefab == null)
        {
            Debug.LogError("GameManager: Player Prefab is not assigned in the Inspector!");
            return;
        }

        DoorSpawnPoint[] spawnPoints = FindObjectsOfType<DoorSpawnPoint>();
        Transform targetSpawn = null;

        // Search for the spawn point matching lastDoorUsed (-1 for start, 0 for Door 0, etc.)
        foreach (var spawn in spawnPoints)
        {
            if (spawn.doorID == lastDoorUsed)
            {
                targetSpawn = spawn.transform;
                break;
            }
        }

        // Fallback: If no matching door ID is found, default to the -1 starting spawn point
        if (targetSpawn == null && lastDoorUsed != -1)
        {
            Debug.LogWarning($"GameManager: SpawnPoint for doorID {lastDoorUsed} not found in {SceneManager.GetActiveScene().name}. Falling back to default starting spawn (-1).");
            foreach (var spawn in spawnPoints)
            {
                if (spawn.doorID == -1)
                {
                    targetSpawn = spawn.transform;
                    break;
                }
            }
        }

        // Instantiate the player prefab at the target spawn location
        if (targetSpawn != null)
        {
            Instantiate(playerPrefab, targetSpawn.position, targetSpawn.rotation);
        }
        else
        {
            Debug.LogError($"GameManager: No DoorSpawnPoint found in {SceneManager.GetActiveScene().name}!");
        }
    }
}