using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Starts a dialogue when the player presses E near an interactable Npc and runs it node by node.
// Keys: E = interact / continue, 1-9 = pick a choice.
public class DialogueRunner : MonoBehaviour{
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
        npcs = FindObjectsByType<Npc>(FindObjectsSortMode.None);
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
        foreach(Npc npc in npcs){
            if(npc == null || !npc.IsInteractable) continue;

            PlayTestLogger.Write("action", "interact", npc.Id);
            Dialogue dialogue = GameData.FindDialogue(npc.Id, TaskManager.Instance.GetState);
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
        node = current.GetNode(nodeId);
        if(node == null){
            End();
            return;
        }

        options.Clear();
        if(node.choices != null) options.AddRange(node.choices);

        nodesRead++;
        PlayTestLogger.Write("event", "dialogue_node", node.id);
        if(options.Count > 0){
            optionsShownAt = Time.unscaledTime;
            PlayTestLogger.Write("event", "dialogue_options_shown", node.id, options.Count);
        }
        view.Show(current.speaker, node.text, options, TaskManager.Instance.Coins);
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

        switch(choice.action){
            case "accept": tasks.Accept(current.taskId); break;
            case "complete": tasks.Complete(current.taskId, choice.coinCost); break;
            case "fail": tasks.Fail(current.taskId); break;
        }
        ShowNode(choice.next);
    }

    void End(){
        PlayTestLogger.Write("event", "dialogue_end", current.npcId, nodesRead, Time.unscaledTime - dialogueStartedAt);
        current = null;
        node = null;
        options.Clear();
        view.Hide();
        if(player != null) player.enabled = true;
    }
}
