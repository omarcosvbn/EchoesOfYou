using UnityEngine;
using UnityEngine.Serialization;

// Hex: barks from where he is (3D sound on his AudioSource) from the moment he appears until he follows,
// then follows the player while the "dog_following" flag is set,
// alternating two walk sprites while moving and going back to his idle sprite when he stops.
public class DogFollower : MonoBehaviour{
    [Header("Bark (volume and 3D range are on the AudioSource)")]
    [SerializeField, FormerlySerializedAs("appearSound")] AudioClip barkSound;
    [SerializeField] float pauseBetweenBarks = 1.5f;

    [Header("Follow")]
    [SerializeField] Transform player;
    [SerializeField] string followFlag = "dog_following";
    [SerializeField] float followDistance = 1.2f;
    [SerializeField] float moveSpeed = 4f;

    [Header("Animation")]
    [SerializeField] Sprite walkFrame1;
    [SerializeField] Sprite walkFrame2;
    [SerializeField] float frameTime = 0.15f;
    [SerializeField] bool invertFlip;

    AudioSource audioSource;
    bool barking;
    float barkTimer;

    SpriteRenderer spriteRenderer;
    Sprite idleSprite;
    bool idleFlipX;
    float frameTimer;
    bool onSecondFrame;

    void Awake(){
        audioSource = GetComponent<AudioSource>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        idleSprite = spriteRenderer.sprite;
        idleFlipX = spriteRenderer.flipX;

        ConditionalActive visibility = GetComponent<ConditionalActive>();
        if(visibility != null) visibility.Shown += StartBarking;
    }

    void OnDestroy(){
        ConditionalActive visibility = GetComponent<ConditionalActive>();
        if(visibility != null) visibility.Shown -= StartBarking;
    }

    public void StartBarking(){
        barking = true;
        barkTimer = 0f;
        PlayTestLogger.Write("event", "dog_barking_start", name);
    }

    void UpdateBarking(bool following){
        if(!barking) return;

        if(following){
            barking = false;
            PlayTestLogger.Write("event", "dog_barking_stop", name);
            return;
        }

        if(audioSource == null || barkSound == null) return;

        barkTimer -= Time.deltaTime;
        if(barkTimer > 0f) return;

        audioSource.PlayOneShot(barkSound);
        barkTimer = barkSound.length + pauseBetweenBarks;
    }

    void Update(){
        TaskManager tasks = TaskManager.Instance;
        bool following = tasks != null && player != null && tasks.HasFlag(followFlag);
        UpdateBarking(following);

        Vector3 toPlayer = following ? player.position - transform.position : Vector3.zero;
        toPlayer.y = 0f;

        if(!following || toPlayer.magnitude <= followDistance){
            SetIdle();
            return;
        }

        Vector3 step = toPlayer.normalized * moveSpeed * Time.deltaTime;
        if(step.magnitude > toPlayer.magnitude - followDistance){
            step = toPlayer.normalized * (toPlayer.magnitude - followDistance);
        }
        transform.position += step;

        Animate(step);
    }

    void Animate(Vector3 step){
        if(walkFrame1 == null || walkFrame2 == null) return;

        frameTimer += Time.deltaTime;
        if(frameTimer >= frameTime){
            frameTimer = 0f;
            onSecondFrame = !onSecondFrame;
        }
        spriteRenderer.sprite = onSecondFrame ? walkFrame2 : walkFrame1;

        // Face the walking direction as the player sees it.
        float side = Vector3.Dot(step, player.right);
        if(Mathf.Abs(side) > 0.0001f){
            spriteRenderer.flipX = (side > 0f) != invertFlip;
        }
    }

    void SetIdle(){
        frameTimer = 0f;
        onSecondFrame = false;
        if(spriteRenderer.sprite != idleSprite) spriteRenderer.sprite = idleSprite;
    }
}
