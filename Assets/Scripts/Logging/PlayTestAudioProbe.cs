using System.Collections.Generic;
using UnityEngine;

// Playtest logging only: watches every AudioSource in the scene without touching the audio code.
// Logs sound_start / sound_stop when a source starts or stops playing, and sound_near / sound_far
// when the player enters or leaves NearRadius of a playing 3D source.
// Category = Audio Mixer group name (Music, Ambience, Interaction...), or the GameObject name when there is no group.
// Limit: PlayOneShot clips are not visible from the source, so those show the source's GameObject name instead of the clip.
public class PlayTestAudioProbe : MonoBehaviour{
    const float RefreshInterval = 1f;
    const float NearRadius = 5f;

    class SourceState{
        public bool playing;
        public bool near;
        public bool spatial;
        public string clip = "none";
        public string category = "none";
    }

    readonly Dictionary<AudioSource, SourceState> sources = new Dictionary<AudioSource, SourceState>();
    readonly List<AudioSource> gone = new List<AudioSource>();
    Transform player;
    float nextRefresh;

    void Update(){
        if(player == null){
            Player found = FindFirstObjectByType<Player>();
            if(found != null) player = found.transform;
        }

        if(Time.unscaledTime >= nextRefresh){
            nextRefresh = Time.unscaledTime + RefreshInterval;
            foreach(AudioSource source in FindObjectsByType<AudioSource>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)){
                if(!sources.ContainsKey(source)) sources[source] = new SourceState();
            }
        }

        gone.Clear();
        foreach(KeyValuePair<AudioSource, SourceState> pair in sources){
            AudioSource source = pair.Key;
            SourceState state = pair.Value;
            bool alive = source != null;
            bool playing = alive && source.isPlaying;
            float distance = alive && player != null ? Vector3.Distance(player.position, source.transform.position) : 0f;

            if(playing && !state.playing){
                state.clip = source.clip != null ? source.clip.name : source.name;
                state.category = source.outputAudioMixerGroup != null ? source.outputAudioMixerGroup.name : source.gameObject.name;
                state.spatial = source.spatialBlend > 0.5f;
                PlayTestLogger.Write("event", "sound_start", state.clip, state.category, state.spatial ? 1 : 0, distance);
            }else if(!playing && state.playing){
                if(state.near){
                    state.near = false;
                    PlayTestLogger.Write("event", "sound_far", state.clip, state.category, distance);
                }
                PlayTestLogger.Write("event", "sound_stop", state.clip, state.category, state.spatial ? 1 : 0, distance);
            }
            state.playing = playing;

            if(playing && state.spatial && player != null){
                bool near = distance < NearRadius;
                if(near != state.near){
                    state.near = near;
                    PlayTestLogger.Write("event", near ? "sound_near" : "sound_far", state.clip, state.category, distance);
                }
            }

            if(!alive) gone.Add(source);
        }

        foreach(AudioSource source in gone) sources.Remove(source);
    }
}
