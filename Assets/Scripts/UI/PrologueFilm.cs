using UnityEngine;
using UnityEngine.Video;

// Satu gambar prolog: gambar diam, atau klip dari Resources/Prologue/Anim yang diputar sekali ke RenderTexture.
// Frame pertama disiapkan lebih dulu lalu ditahan, jadi potongan gambar tidak pernah menampilkan layar kosong.
// Bila klip tidak bisa diputar, gambar diam dari Resources/Prologue yang dipakai.
public sealed class PrologueFilm
{
    private readonly GameObject host;
    private VideoPlayer player;
    private VideoClip clip;
    private bool playing, disposed;

    public string Name { get; }
    public Texture Texture { get; private set; }
    public bool Ready { get; private set; }
    public bool Failed { get; private set; }
    public bool Moving => player && Ready;

    public PrologueFilm(string name, bool clip, Transform parent) {
        Name = name;
        if (!clip) { Failed = true; return; }
        host = new GameObject("Film " + name);
        host.transform.SetParent(parent, false);
        ResourceRequest request = Resources.LoadAsync<VideoClip>("Prologue/Anim/" + name);
        request.completed += _ => Prepare(request.asset as VideoClip);
    }

    private void Prepare(VideoClip loaded) {
        if (disposed || !loaded) { Failed = true; return; }
        clip = loaded;
        Texture = new RenderTexture((int)clip.width, (int)clip.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) {
            name = Name, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp
        };
        player = host.AddComponent<VideoPlayer>();
        player.playOnAwake = false;
        player.source = VideoSource.VideoClip;
        player.clip = clip;
        player.isLooping = false;
        player.audioOutputMode = VideoAudioOutputMode.None;
        player.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;   // permainan sedang dijeda
        player.renderMode = VideoRenderMode.RenderTexture;
        player.targetTexture = (RenderTexture)Texture;
        player.sendFrameReadyEvents = true;
        player.frameReady += FirstFrame;
        player.errorReceived += (_, message) => {
            Debug.LogWarning("Animasi prolog " + Name + ": " + message);
            Failed = true;
        };
        player.Play();
    }

    private void FirstFrame(VideoPlayer source, long frame) {
        source.sendFrameReadyEvents = false;
        source.frameReady -= FirstFrame;
        Ready = true;
        if (!playing) { source.Pause(); }
    }

    public void Play() {
        if (playing) { return; }
        playing = true;
        if (Moving) { player.Play(); }
    }

    public void UseStill(Texture2D still) {
        ReleaseVideo();
        Texture = still;
        Ready = true;
    }

    private void ReleaseVideo() {
        if (player) {
            player.Stop();
            player.targetTexture = null;
            Object.Destroy(player);
            player = null;
        }
        if (Texture is RenderTexture target) {
            target.Release();
            Object.Destroy(target);
            Texture = null;
        }
        if (clip) { Resources.UnloadAsset(clip); }
        clip = null;
    }

    public void Dispose() {
        if (disposed) { return; }
        disposed = true;
        ReleaseVideo();
        if (Texture) { Resources.UnloadAsset(Texture); }
        Texture = null;
        if (host) { Object.Destroy(host); }
    }
}
