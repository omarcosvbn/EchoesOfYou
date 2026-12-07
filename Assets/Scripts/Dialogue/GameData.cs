using System;
using System.Collections.Generic;
using UnityEngine;

public enum TaskState{ Available, Active, Completed, Failed }

[Serializable]
public class TaskData{
    public string id;
    public string title;
    public string description;
    public float empathyIfCompleted = 1f;
    public float empathyIfFailed = 0f;
}

[Serializable]
public class DialogueChoice{
    public string text;
    public string next;
    public string action;   // "", "accept", "complete", "fail"
    public int coinCost;
    public string[] setFlags;   // "name" sets a flag, "!name" clears it
}

[Serializable]
public class DialogueNode{
    public string id;
    public string speaker;      // optional, overrides the dialogue speaker (e.g. player thoughts)
    public string text;
    public string next;
    public string[] conditions; // node is skipped (goes to next) when any condition fails
    public string action;       // runs when the node is shown: "accept", "complete", "fail"
    public string[] setFlags;
    public DialogueChoice[] choices;
}

[Serializable]
public class Dialogue{
    public string id;
    public string npcId;
    public string speaker;
    public string taskId;
    public string taskState;
    public string[] conditions; // "task:<id>:<State>", "flag:<name>", prefix "!" to negate
    public string start;
    public DialogueNode[] nodes;

    public DialogueNode GetNode(string nodeId){
        if(nodes == null || string.IsNullOrEmpty(nodeId)) return null;
        foreach(DialogueNode node in nodes){
            if(node.id == nodeId) return node;
        }
        return null;
    }
}

[Serializable]
class TaskFile{
    public TaskData[] tasks;
}

[Serializable]
class DialogueFile{
    public Dialogue[] dialogues;
}

// Loads tasks and dialogues from Resources/Data/*.json. Text lives only in those files.
public static class GameData{
    const string TasksPath = "Data/tasks";
    const string DialoguesPath = "Data/dialogues";

    static Dictionary<string, TaskData> tasks;
    static List<Dialogue> dialogues;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset(){
        tasks = null;
        dialogues = null;
    }

    static void EnsureLoaded(){
        if(tasks != null) return;

        tasks = new Dictionary<string, TaskData>();
        dialogues = new List<Dialogue>();

        TextAsset taskAsset = Resources.Load<TextAsset>(TasksPath);
        if(taskAsset == null){
            Debug.LogError("GameData: missing Resources/" + TasksPath + ".json");
        }else{
            TaskFile file = JsonUtility.FromJson<TaskFile>(taskAsset.text);
            if(file != null && file.tasks != null){
                foreach(TaskData task in file.tasks) tasks[task.id] = task;
            }
        }

        TextAsset dialogueAsset = Resources.Load<TextAsset>(DialoguesPath);
        if(dialogueAsset == null){
            Debug.LogError("GameData: missing Resources/" + DialoguesPath + ".json");
        }else{
            DialogueFile file = JsonUtility.FromJson<DialogueFile>(dialogueAsset.text);
            if(file != null && file.dialogues != null) dialogues.AddRange(file.dialogues);
        }
    }

    public static TaskData GetTask(string taskId){
        EnsureLoaded();
        if(string.IsNullOrEmpty(taskId)) return null;
        tasks.TryGetValue(taskId, out TaskData task);
        return task;
    }

    // npc id -> dialogue: the first dialogue of this NPC whose task state and conditions all match.
    public static Dialogue FindDialogue(string npcId, TaskManager taskManager){
        EnsureLoaded();
        foreach(Dialogue dialogue in dialogues){
            if(dialogue.npcId != npcId) continue;
            if(!string.IsNullOrEmpty(dialogue.taskId) && taskManager.GetState(dialogue.taskId).ToString() != dialogue.taskState) continue;
            if(!taskManager.CheckAll(dialogue.conditions)) continue;
            return dialogue;
        }
        return null;
    }
}
