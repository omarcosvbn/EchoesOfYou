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
            if(keyboard.eKey.wasPressedThisFrame) ShowNode(node.next);
            return;
        }

        for(int i = 0; i < options.Count && i < 9; i++){
            if(keyboard[Key.Digit1 + i].wasPressedThisFrame){
                Choose(options[i]);
                return;
            }
        }
    }

    void TryStart(){
        foreach(Npc npc in npcs){
            if(npc == null || !npc.IsInteractable) continue;

            Dialogue dialogue = GameData.FindDialogue(npc.Id, TaskManager.Instance.GetState);
            if(dialogue == null){
                Debug.LogWarning("No dialogue for npc id '" + npc.Id + "'");
                return;
            }

            current = dialogue;
            if(player != null) player.enabled = false;
            ShowNode(dialogue.start);
            return;
        }
    }

    void ShowNode(string nodeId){
        node = current.GetNode(nodeId);
        if(node == null){
            End();
            return;
        }

        options.Clear();
        if(node.choices != null) options.AddRange(node.choices);
        view.Show(current.speaker, node.text, options, TaskManager.Instance.Coins);
    }

    void Choose(DialogueChoice choice){
        TaskManager tasks = TaskManager.Instance;
        if(tasks.Coins < choice.coinCost) return;

        switch(choice.action){
            case "accept": tasks.Accept(current.taskId); break;
            case "complete": tasks.Complete(current.taskId, choice.coinCost); break;
            case "fail": tasks.Fail(current.taskId); break;
        }
        ShowNode(choice.next);
    }

    void End(){
        current = null;
        node = null;
        options.Clear();
        view.Hide();
        if(player != null) player.enabled = true;
    }
}
