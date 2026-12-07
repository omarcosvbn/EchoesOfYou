using System;
using UnityEngine;

// Shows this GameObject only while all its conditions are true.
// Checked when the scene starts and after every dialogue ends.
// Conditions use the same syntax as dialogues: "task:<id>:<State>", "flag:<name>", prefix "!" to negate.
public class ConditionalActive : MonoBehaviour{
    [SerializeField] string[] conditions;

    // Raised when the object is shown after having been hidden (not at scene start).
    public event Action Shown;

    void Awake(){
        DialogueRunner.DialogueEnded += Refresh;
    }

    void Start(){
        Refresh();
    }

    void OnDestroy(){
        DialogueRunner.DialogueEnded -= Refresh;
    }

    void Refresh(){
        TaskManager tasks = TaskManager.Instance;
        if(tasks == null) return;

        bool visible = tasks.CheckAll(conditions);
        if(gameObject.activeSelf == visible) return;

        gameObject.SetActive(visible);
        PlayTestLogger.Write("event", visible ? "npc_shown" : "npc_hidden", name);
        if(visible) Shown?.Invoke();
    }
}
