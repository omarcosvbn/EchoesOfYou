using System;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

// Writes one CSV per run: PlayTests/PlayTestAt_yyyyMMddHHmmss.csv inside Application.persistentDataPath.
// Line format: test#,posx,posz,coins,empathy,npc,datetime,event|action|state,typeof,payload...
// Commas are only used as separators, decimals use a dot, no header line.
public class PlayTestLogger : MonoBehaviour{
    public static PlayTestLogger Instance { get; private set; }

    const string TestCounterKey = "PlayTestCounter";
    const float PositionSampleInterval = 5f;

    StreamWriter writer;
    int testNumber;
    float startTime;
    float nextSample;
    string npcNear = "none";
    Player player;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Create(){
        if(Instance != null) return;
        new GameObject("PlayTestLogger").AddComponent<PlayTestLogger>();
    }

    // Safe to call from anywhere, does nothing if the logger is not running.
    public static void Write(string kind, string type, params object[] payload){
        if(Instance != null) Instance.WriteLine(kind, type, payload);
    }

    // Keeps the "npc" state variable in sync with the NPC the player can talk to.
    public static void SetNearNpc(string id, bool near){
        if(Instance == null) return;
        if(near) Instance.npcNear = id;
        else if(Instance.npcNear == id) Instance.npcNear = "none";
    }

    void Awake(){
        if(Instance != null && Instance != this){
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        testNumber = PlayerPrefs.GetInt(TestCounterKey, 0) + 1;
        PlayerPrefs.SetInt(TestCounterKey, testNumber);
        startTime = Time.realtimeSinceStartup;

        string folder = Path.Combine(Application.persistentDataPath, "PlayTests");
        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, "PlayTestAt_" + Stamp() + ".csv");
        writer = new StreamWriter(path, false, new UTF8Encoding(false)){ AutoFlush = true };
        Debug.Log("PlayTestLogger: writing " + path);

        WriteLine("event", "session_start", new object[]{ SceneManager.GetActiveScene().name });
        gameObject.AddComponent<PlayTestAudioProbe>();
    }

    void Update(){
        if(Time.unscaledTime < nextSample) return;
        nextSample = Time.unscaledTime + PositionSampleInterval;
        WriteLine("state", "position_sample", new object[0]);
    }

    void OnApplicationQuit(){
        Close();
    }

    void OnDestroy(){
        if(Instance == this) Close();
    }

    void Close(){
        if(writer == null) return;
        WriteLine("event", "session_end", new object[]{ Time.realtimeSinceStartup - startTime });
        writer.Dispose();
        writer = null;
    }

    void WriteLine(string kind, string type, object[] payload){
        if(writer == null) return;

        if(player == null) player = FindFirstObjectByType<Player>();
        Vector3 position = player != null ? player.transform.position : Vector3.zero;
        TaskManager tasks = TaskManager.Instance;

        StringBuilder line = new StringBuilder();
        line.Append(testNumber).Append(',');
        line.Append(Format(position.x)).Append(',').Append(Format(position.z)).Append(',');
        line.Append(tasks != null ? tasks.Coins : 0).Append(',');
        line.Append(Format(tasks != null ? tasks.EmpathyAverage : 0f)).Append(',');
        line.Append(npcNear).Append(',');
        line.Append(Stamp()).Append(',').Append(kind).Append(',').Append(type);
        foreach(object value in payload) line.Append(',').Append(Format(value));
        writer.WriteLine(line.ToString());
    }

    static string Stamp(){
        return DateTime.Now.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture);
    }

    static string Format(object value){
        if(value == null) return "";
        string text;
        if(value is float f) text = f.ToString("0.##", CultureInfo.InvariantCulture);
        else if(value is double d) text = d.ToString("0.##", CultureInfo.InvariantCulture);
        else text = Convert.ToString(value, CultureInfo.InvariantCulture);
        return text.Replace(',', ';').Replace('\n', ' ').Replace('\r', ' ');
    }
}
