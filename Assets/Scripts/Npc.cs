using UnityEngine;

public class Npc : MonoBehaviour{
    [SerializeField] string id;
    [SerializeField] Sprite image;
    [SerializeField] Transform player;
    [SerializeField] float imageScale = 1f;
    [SerializeField] float interactionDistance = 3f;

    public string Id => id;
    public bool IsInteractable { get; private set; }
    public float DistanceToPlayer { get; private set; }

    GameObject interactable;

    void Start(){
        interactable = transform.Find("Interactable").gameObject;
        interactable.SetActive(false);
    }

    // A hidden NPC (e.g. by ConditionalActive) must not stay interactable.
    void OnDisable(){
        if(!IsInteractable) return;
        IsInteractable = false;
        PlayTestLogger.SetNearNpc(id, false);
        PlayTestLogger.Write("event", "npc_out_of_range", id, 0f);
    }

    void Update(){
        Vector3 direction = player.position - transform.position;
        direction.y = 0f;

        if(direction.sqrMagnitude > 0f){
            transform.rotation = Quaternion.LookRotation(direction);
        }

        float distance = direction.magnitude;
        DistanceToPlayer = distance;
        bool wasInteractable = IsInteractable;
        IsInteractable = distance < interactionDistance && CanSeePlayer(direction, distance);

        if(IsInteractable != wasInteractable){
            PlayTestLogger.SetNearNpc(id, IsInteractable);
            PlayTestLogger.Write("event", IsInteractable ? "npc_in_range" : "npc_out_of_range", id, distance);
        }

        interactable.SetActive(IsInteractable);
    }

    // Line of sight cast at the player's height, so short NPCs (like Hex) aren't blocked by curbs or low geometry.
    bool CanSeePlayer(Vector3 direction, float distance){
        Vector3 origin = transform.position;
        origin.y = player.position.y;
        if(!Physics.Raycast(origin, direction.normalized, out RaycastHit hit, distance + 0.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)){
            return false;
        }
        return hit.transform == player || hit.transform.IsChildOf(player);
    }
}
