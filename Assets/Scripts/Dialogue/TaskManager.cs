using System;
using System.Collections.Generic;
using UnityEngine;

public class TaskManager : MonoBehaviour{
    public static TaskManager Instance { get; private set; }

    [SerializeField] int coins = 3;

    [Header("Karma (decides the next scenario)")]
    [SerializeField] string lastTaskId = "task_lost_dog";
    [SerializeField] int helpsForGoodKarma = 2;

    readonly Dictionary<string, TaskState> states = new Dictionary<string, TaskState>();
    readonly List<float> empathyResults = new List<float>();
    readonly HashSet<string> flags = new HashSet<string>();

    public event Action<string, TaskState> TaskChanged;

    // What the next scene inherits (coins, task results, empathy, flags). Set by CarryToNextScene().
    class Snapshot{
        public int coins;
        public Dictionary<string, TaskState> states;
        public List<float> empathyResults;
        public HashSet<string> flags;
    }
    static Snapshot carried;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetCarried(){
        carried = null;
    }

    public int Coins => coins;

    // How many tasks the player completed (helped) so far.
    public int HelpedCount { get {
        int count = 0;
        foreach(TaskState state in states.Values){
            if(state == TaskState.Completed) count++;
        }
        return count;
    } }

    // Karma is only decided once the last task is finished (completed or failed).
    public bool KarmaDecided => IsFinished(lastTaskId);
    public bool GoodKarma => HelpedCount >= helpsForGoodKarma;

    // Average of all finished tasks (design pillar: the average decides the next scenario).
    public float EmpathyAverage { get {
        if(empathyResults.Count == 0) return 0f;
        float sum = 0f;
        foreach(float value in empathyResults) sum += value;
        return sum / empathyResults.Count;
    } }

    void Awake(){
        // Only one TaskManager per scene. The one from the previous scene may still exist for a frame while loading.
        if(Instance != null && Instance != this && Instance.gameObject.scene == gameObject.scene){
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if(carried != null){
            coins = carried.coins;
            foreach(KeyValuePair<string, TaskState> pair in carried.states) states[pair.Key] = pair.Value;
            empathyResults.AddRange(carried.empathyResults);
            flags.UnionWith(carried.flags);
            carried = null;
            PlayTestLogger.Write("state", "carried_over", coins, HelpedCount, EmpathyAverage);
        }
    }

    void OnDestroy(){
        if(Instance == this) Instance = null;
    }

    // Called right before loading the next scenario so its TaskManager starts with this state.
    public void CarryToNextScene(){
        carried = new Snapshot{
            coins = coins,
            states = new Dictionary<string, TaskState>(states),
            empathyResults = new List<float>(empathyResults),
            flags = new HashSet<string>(flags)
        };
    }

    public bool HasFlag(string flag){
        return flags.Contains(flag);
    }

    // "name" sets the flag, "!name" clears it.
    public void ApplyFlags(string[] changes){
        if(changes == null) return;
        foreach(string change in changes){
            if(string.IsNullOrEmpty(change)) continue;
            bool clear = change.StartsWith("!");
            string flag = clear ? change.Substring(1) : change;
            bool changed = clear ? flags.Remove(flag) : flags.Add(flag);
            if(changed) PlayTestLogger.Write("state", "flag", flag, !clear);
        }
    }

    // Conditions: "task:<id>:<State>", "flag:<name>" or "karma:good" / "karma:bad", prefix "!" to negate.
    // "karma:good" and "karma:bad" are both false until the last task is finished.
    public bool Check(string condition){
        if(string.IsNullOrEmpty(condition)) return true;
        bool negate = condition.StartsWith("!");
        if(negate) condition = condition.Substring(1);

        bool result = false;
        string[] parts = condition.Split(':');
        if(parts[0] == "flag" && parts.Length == 2){
            result = HasFlag(parts[1]);
        }else if(parts[0] == "task" && parts.Length == 3){
            result = GetState(parts[1]).ToString() == parts[2];
        }else if(parts[0] == "karma" && parts.Length == 2 && (parts[1] == "good" || parts[1] == "bad")){
            result = KarmaDecided && GoodKarma == (parts[1] == "good");
        }else{
            Debug.LogWarning("TaskManager: unknown condition '" + condition + "'");
        }
        return negate ? !result : result;
    }

    public bool CheckAll(string[] conditions){
        if(conditions == null) return true;
        foreach(string condition in conditions){
            if(!Check(condition)) return false;
        }
        return true;
    }

    public TaskState GetState(string taskId){
        return states.TryGetValue(taskId, out TaskState state) ? state : TaskState.Available;
    }

    public void Accept(string taskId){
        if(GetState(taskId) != TaskState.Available) return;
        SetState(taskId, TaskState.Active);
    }

    public void Complete(string taskId, int coinCost){
        if(IsFinished(taskId)) return;
        int coinsBefore = coins;
        coins = Mathf.Max(0, coins - coinCost);
        PlayTestLogger.Write("state", "coins", coinsBefore, coins);
        RecordEmpathy(taskId, true);
        SetState(taskId, TaskState.Completed);
    }

    public void Fail(string taskId){
        if(IsFinished(taskId)) return;
        RecordEmpathy(taskId, false);
        SetState(taskId, TaskState.Failed);
    }

    bool IsFinished(string taskId){
        TaskState state = GetState(taskId);
        return state == TaskState.Completed || state == TaskState.Failed;
    }

    void RecordEmpathy(string taskId, bool completed){
        TaskData task = GameData.GetTask(taskId);
        if(task == null) return;
        float averageBefore = EmpathyAverage;
        empathyResults.Add(completed ? task.empathyIfCompleted : task.empathyIfFailed);
        PlayTestLogger.Write("state", "empathy_avg", taskId, averageBefore, EmpathyAverage);
    }

    void SetState(string taskId, TaskState state){
        states[taskId] = state;
        PlayTestLogger.Write("event", "task_" + (state == TaskState.Active ? "accepted" : state.ToString().ToLowerInvariant()), taskId, coins);
        if(taskId == lastTaskId && IsFinished(taskId)){
            PlayTestLogger.Write("event", "karma_decided", GoodKarma ? "good" : "bad", HelpedCount, EmpathyAverage);
        }
        TaskChanged?.Invoke(taskId, state);
        Debug.Log("Task " + taskId + " -> " + state + " | coins: " + coins + " | empathy avg: " + EmpathyAverage);
    }
}
