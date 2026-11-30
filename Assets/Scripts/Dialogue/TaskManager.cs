using System;
using System.Collections.Generic;
using UnityEngine;

public class TaskManager : MonoBehaviour{
    public static TaskManager Instance { get; private set; }

    [SerializeField] int coins = 3;

    readonly Dictionary<string, TaskState> states = new Dictionary<string, TaskState>();
    readonly List<float> empathyResults = new List<float>();

    public event Action<string, TaskState> TaskChanged;

    public int Coins => coins;

    // Average of all finished tasks (design pillar: the average decides the next scenario).
    public float EmpathyAverage { get {
        if(empathyResults.Count == 0) return 0f;
        float sum = 0f;
        foreach(float value in empathyResults) sum += value;
        return sum / empathyResults.Count;
    } }

    void Awake(){
        if(Instance != null && Instance != this){
            Destroy(gameObject);
            return;
        }
        Instance = this;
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
        TaskChanged?.Invoke(taskId, state);
        Debug.Log("Task " + taskId + " -> " + state + " | coins: " + coins + " | empathy avg: " + EmpathyAverage);
    }
}
