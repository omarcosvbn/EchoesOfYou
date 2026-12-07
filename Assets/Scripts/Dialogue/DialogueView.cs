using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

// Dialogue box. The Canvas hierarchy lives in the scene (see Echoes > Create Dialogue System).
public class DialogueView : MonoBehaviour{
    [SerializeField] GameObject panel;
    [SerializeField] Text speakerText;
    [SerializeField] Text bodyText;
    [SerializeField] Text choicesText;

    void Awake(){
        Hide();
    }

    public void Show(string speaker, string body, List<DialogueChoice> choices, int coins){
        speakerText.text = speaker;
        bodyText.text = body;

        StringBuilder builder = new StringBuilder();
        if(choices == null || choices.Count == 0){
            builder.Append("[E] continuar");
        }else{
            for(int i = 0; i < choices.Count; i++){
                DialogueChoice choice = choices[i];
                bool affordable = coins >= choice.coinCost;
                string line = (i + 1) + ") " + choice.text;
                if(choice.coinCost > 0) line += " (" + choice.coinCost + " euro)";
                builder.AppendLine(affordable ? line : "<color=#888888>" + line + " - sem dinheiro</color>");
            }
        }
        choicesText.text = builder.ToString();
        panel.SetActive(true);
    }

    public void Hide(){
        panel.SetActive(false);
    }
}
