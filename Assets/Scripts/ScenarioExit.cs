using UnityEngine;
using UnityEngine.SceneManagement;

// Walking into this trigger loads the next scenario (e.g. the bar door or the end of the open street).
// Needs a trigger collider on the same object. Show or hide it with ConditionalActive.
// Coins, task results, empathy and flags carry over to the loaded scene.
[RequireComponent(typeof(Collider))]
public class ScenarioExit : MonoBehaviour{
    [SerializeField] string sceneName;

    bool loading;

    void OnTriggerEnter(Collider other){
        if(loading || other.GetComponentInParent<Player>() == null) return;

        TaskManager tasks = TaskManager.Instance;
        PlayTestLogger.Write("event", "scenario_exit", sceneName, tasks != null ? tasks.HelpedCount : 0);

        if(!Application.CanStreamedLevelBeLoaded(sceneName)){
            Debug.LogWarning("ScenarioExit: scene '" + sceneName + "' is not in Build Settings yet.");
            return;
        }
        loading = true;
        if(tasks != null) tasks.CarryToNextScene();
        SceneManager.LoadScene(sceneName);
    }
}
