using UnityEngine;

namespace DenekMenuKit
{
    // 41PlayLab: oyun içi sesler. Oyun koduna dokunmadan karakteri dışarıdan izler ve sesleri çalar.
    // MenuyeDonOtomatik bunu Level ile başlayan her sahneye kendisi ekler; sahneye elle eklemek gerekmez.
    // Sesler: Assets/DenekSesler/Resources/Denek/sfx/  (seviyeler: Assets/DenekSesler/SES_BILGI.md)
    //
    //  adım / zıplama / iniş  -> karakterin Rigidbody2D hızından anlaşılır
    //  ölüm                   -> karakter Animator'ındaki "isDead" parametresinden; yakında "Acid" adlı nesne varsa asit sesi
    //  kazanma                -> karakter "Exit" adlı nesneye değince kapı + başarı
    //  render                 -> PlaybackState.SetPlaying(true) çağrıldığında
    //  ortam                  -> sürekli laboratuvar döngüsü
    public class OyunSesleri : MonoBehaviour
    {
        [Header("Adım")]
        [Tooltip("Yürürken iki adım sesi arası (sn)")]
        public float adimAraligi = 0.25f;
        [Tooltip("Bu yatay hızın üstünde yürüyor sayılır")]
        public float yurumeEsigi = 0.3f;

        [Header("Nesne adları")]
        public string cikisAdi = "Exit";
        public string asitAdi = "Acid";

        AudioSource amb, oneShot, result, delayed;
        AudioClip[] steps; AudioClip zipla, inis, render, kapi, basari, asit, hata, lab;

        IPlayerActor player; Rigidbody2D body; Animator anim; bool animHasDead;
        Collider2D cikis;

        bool grounded = true, oldu, kazandi;
        int yerKareleri; float havadaSure, adimSayac; int sonAdim = -1;

        static AudioClip L(string n) => Resources.Load<AudioClip>("Denek/sfx/" + n);
        static float V(int kanal) => MenuSettings.Vol(kanal);

        void Awake()
        {
            steps = new[] { L("adim_1"), L("adim_2"), L("adim_3"), L("adim_4"), L("adim_5"), L("adim_6") };
            zipla = L("zipla"); inis = L("inis"); render = L("render_baslat");
            kapi = L("kapi_acilis"); basari = L("basari"); asit = L("asit"); hata = L("hata_guc_kesildi");
            lab = L("ortam_lab_loop");

            amb = Kaynak(true, false); oneShot = Kaynak(false, false);
            result = Kaynak(false, true); delayed = Kaynak(false, true);
            if (lab != null) { amb.clip = lab; amb.Play(); }
        }

        AudioSource Kaynak(bool loop, bool ignorePause)
        {
            var a = gameObject.AddComponent<AudioSource>();
            a.playOnAwake = false; a.loop = loop; a.spatialBlend = 0f; a.ignoreListenerPause = ignorePause;
            return a;
        }

        void OnEnable()
        {
            PlaybackState.OnPlayingChanged += OynatmaDegisti;
            PlaybackState.OnReset += Sifirla;
        }

        void OnDisable()
        {
            PlaybackState.OnPlayingChanged -= OynatmaDegisti;
            PlaybackState.OnReset -= Sifirla;
        }

        void OnDestroy() { AudioListener.pause = false; }

        void OynatmaDegisti(bool oynuyor)
        {
            if (oynuyor && render != null) { oneShot.pitch = 1f; oneShot.PlayOneShot(render, 0.14f * V(MenuSettings.Sfx)); }
        }

        void Sifirla()
        {
            oldu = false; kazandi = false;
            result.Stop(); delayed.Stop();
        }

        bool Bul()
        {
            if (player != null && (player as Object) != null) return true;
            foreach (var mb in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
            {
                if (mb is IPlayerActor p && mb.isActiveAndEnabled && p.Body != null)
                {
                    player = p; body = p.Body;
                    anim = mb.GetComponentInChildren<Animator>();
                    animHasDead = false;
                    if (anim != null)
                        foreach (var prm in anim.parameters)
                            if (prm.name == "isDead" && prm.type == AnimatorControllerParameterType.Bool) animHasDead = true;
                    var go = GameObject.Find(cikisAdi);
                    cikis = go != null ? go.GetComponentInChildren<Collider2D>() : null;
                    return true;
                }
            }
            return false;
        }

        void Update()
        {
            amb.volume = 0.045f * V(MenuSettings.Ambience);
            AudioListener.pause = !PlaybackState.IsPlaying && MenuSettings.PauseAudio;

            if (!Bul()) return;

            // ---- ölüm ----
            bool olu = animHasDead && anim.GetBool("isDead");
            if (olu && !oldu) Olum();
            oldu = olu;
            if (olu) return;

            // ---- kazanma ----
            if (!kazandi && cikis != null && cikis.OverlapPoint(body.position))
            {
                kazandi = true;
                if (kapi != null) result.PlayOneShot(kapi, 0.34f * V(MenuSettings.Sfx));
                if (basari != null) { delayed.clip = basari; delayed.volume = 0.17f * V(MenuSettings.Sfx); delayed.PlayDelayed(1.4f); }
            }

            // ---- yer / zıplama / iniş ----
            Vector2 v = body.linearVelocity;
            if (Mathf.Abs(v.y) < 0.05f) yerKareleri++; else yerKareleri = 0;
            bool simdiYerde = yerKareleri >= 2;

            if (grounded && !simdiYerde && v.y > 0.5f)
                Cal(zipla, 0.12f, MenuSettings.Steps, 0.04f);

            if (!grounded && simdiYerde && havadaSure > 0.15f)
                Cal(inis, 0.06f, MenuSettings.Steps, 0.04f);

            if (simdiYerde) havadaSure = 0f; else havadaSure += Time.deltaTime;
            grounded = simdiYerde;

            // ---- adım ----
            bool yuruyor = grounded && !player.IsDashing && Mathf.Abs(v.x) > yurumeEsigi;
            if (yuruyor)
            {
                adimSayac -= Time.deltaTime;
                if (adimSayac <= 0f)
                {
                    adimSayac = adimAraligi;
                    int i = Random.Range(0, steps.Length);
                    if (i == sonAdim) i = (i + 1) % steps.Length;
                    sonAdim = i;
                    Cal(steps[i], 0.12f * Random.Range(0.85f, 1f), MenuSettings.Steps, 0.05f);
                }
            }
            else adimSayac = 0.05f;   // yürümeye başlayınca ilk adım hemen gelsin
        }

        void Olum()
        {
            bool asitte = false;
            foreach (var c in Physics2D.OverlapCircleAll(body.position, 0.8f))
                if (c != null && c.gameObject.name.ToLowerInvariant().Contains(asitAdi.ToLowerInvariant())) { asitte = true; break; }

            if (asitte && asit != null) result.PlayOneShot(asit, 0.35f * V(MenuSettings.Sfx));
            if (hata != null)
            {
                delayed.clip = hata; delayed.volume = 0.25f * V(MenuSettings.Sfx);
                delayed.PlayDelayed(asitte ? 0.5f : 0.05f);
            }
        }

        void Cal(AudioClip c, float temel, int kanal, float pitch)
        {
            if (c == null) return;
            oneShot.pitch = 1f + Random.Range(-pitch, pitch);
            oneShot.PlayOneShot(c, temel * V(kanal));
        }
    }
}
