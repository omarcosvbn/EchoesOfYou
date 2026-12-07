using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Starts a dialogue when the player presses E near an interactable Npc and runs it node by node.
// Keys: E = interact / continue, 1-9 = pick a choice.
public class DialogueRunner : MonoBehaviour{
    public static event Action DialogueEnded;

    [SerializeField] DialogueView view;
    [SerializeField] Player player;

    Npc[] npcs;
    Dialogue current;
    DialogueNode node;
    readonly List<DialogueChoice> options = new List<DialogueChoice>();

    // Playtest logging only.
    float dialogueStartedAt;
    float optionsShownAt;
    int nodesRead;

    void Start(){
        npcs = FindObjectsByType<Npc>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        if(player == null) player = FindFirstObjectByType<Player>();
    }

    void Update(){
        Keyboard keyboard = Keyboard.current;
        if(keyboard == null) return;

        if(current == null){
            if(keyboard.eKey.wasPressedThisFrame) TryStart();
            return;
        }

        if(options.Count == 0){
            if(keyboard.eKey.wasPressedThisFrame){
                PlayTestLogger.Write("action", "continue", node.id);
                ShowNode(node.next);
            }
            return;
        }

        for(int i = 0; i < options.Count && i < 9; i++){
            if(keyboard[Key.Digit1 + i].wasPressedThisFrame){
                Choose(i);
                return;
            }
        }
    }

    void TryStart(){
        Npc npc = null;
        foreach(Npc candidate in npcs){
            if(candidate == null || !candidate.isActiveAndEnabled || !candidate.IsInteractable) continue;
            if(npc == null || candidate.DistanceToPlayer < npc.DistanceToPlayer) npc = candidate;
        }

        if(npc != null){
            PlayTestLogger.Write("action", "interact", npc.Id);
            Dialogue dialogue = GameData.FindDialogue(npc.Id, TaskManager.Instance);
            if(dialogue == null){
                Debug.LogWarning("No dialogue for npc id '" + npc.Id + "'");
                return;
            }

            current = dialogue;
            dialogueStartedAt = Time.unscaledTime;
            nodesRead = 0;
            PlayTestLogger.Write("event", "dialogue_start", npc.Id, dialogue.id, dialogue.taskState);
            if(player != null) player.enabled = false;
            ShowNode(dialogue.start);
            return;
        }

        PlayTestLogger.Write("action", "interact", "none");
    }

    void ShowNode(string nodeId){
        TaskManager tasks = TaskManager.Instance;
        node = current.GetNode(nodeId);
        // Skip nodes whose conditions fail (e.g. lines that only exist after another task).
        int guard = 0;
        while(node != null && !tasks.CheckAll(node.conditions) && guard++ < 64){
            node = current.GetNode(node.next);
        }
        if(node == null){
            End();
            return;
        }

        RunAction(node.action, 0);
        tasks.ApplyFlags(node.setFlags);

        options.Clear();
        if(node.choices != null) options.AddRange(node.choices);

        nodesRead++;
        PlayTestLogger.Write("event", "dialogue_node", node.id);
        if(options.Count > 0){
            optionsShownAt = Time.unscaledTime;
            PlayTestLogger.Write("event", "dialogue_options_shown", node.id, options.Count);
        }
        string speaker = string.IsNullOrEmpty(node.speaker) ? current.speaker : node.speaker;
        view.Show(speaker, node.text, options, tasks.Coins);
    }

    void Choose(int index){
        DialogueChoice choice = options[index];
        string action = string.IsNullOrEmpty(choice.action) ? "none" : choice.action;
        PlayTestLogger.Write("action", "choice_selected", node.id, index, action, choice.coinCost, Time.unscaledTime - optionsShownAt);

        TaskManager tasks = TaskManager.Instance;
        if(tasks.Coins < choice.coinCost){
            PlayTestLogger.Write("event", "choice_blocked", node.id, index, choice.coinCost);
            return;
        }

        RunAction(choice.action, choice.coinCost);
        tasks.ApplyFlags(choice.setFlags);
        ShowNode(choice.next);
    }

    void RunAction(string action, int coinCost){
        TaskManager tasks = TaskManager.Instance;
        switch(action){
            case "accept": tasks.Accept(current.taskId); break;
            case "complete": tasks.Complete(current.taskId, coinCost); break;
            case "fail": tasks.Fail(current.taskId); break;
        }
    }

    void End(){
        PlayTestLogger.Write("event", "dialogue_end", current.npcId, nodesRead, Time.unscaledTime - dialogueStartedAt);
        current = null;
        node = null;
        options.Clear();
        view.Hide();
        if(player != null) player.enabled = true;
        DialogueEnded?.Invoke();
    }
}
