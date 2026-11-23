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
}

[Serializable]
public class DialogueNode{
    public string id;
    public string text;
    public string next;
    public DialogueChoice[] choices;
}

[Serializable]
public class Dialogue{
    public string id;
    public string npcId;
    public string speaker;
    public string taskId;
    public string taskState;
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

    // npc id -> dialogue: the dialogue of this NPC whose task is currently in the matching state.
    public static Dialogue FindDialogue(string npcId, Func<string, TaskState> getTaskState){
        EnsureLoaded();
        foreach(Dialogue dialogue in dialogues){
            if(dialogue.npcId != npcId) continue;
            if(string.IsNullOrEmpty(dialogue.taskId)) return dialogue;
            if(getTaskState(dialogue.taskId).ToString() == dialogue.taskState) return dialogue;
        }
        return null;
    }
}
