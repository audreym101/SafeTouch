using System;
using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Android;
#endif

namespace SafeTouch.Voice
{
    /// <summary>Android's answer to the microphone question.</summary>
    public enum MicrophoneAnswer
    {
        Granted,
        Denied,      // "Don't allow": Android may ask again next time
        Blocked,     // "Don't allow" for good: only the phone's settings can allow it now
        Dismissed    // the question was closed without an answer (tapped away, or the app was left)
    }

    /// <summary>
    /// Opens the phone's microphone only while a lesson is listening for the
    /// child's "NO" and hands the samples to the analyser. Audio lives in a
    /// one-second loop that is overwritten as it goes. Only a spoken NO is ever
    /// kept, cut out by VoiceCoach and saved on this phone by NoRecorder when
    /// the parent allows it (consent terms 1.6); nothing is ever sent (NFR1,
    /// Law N° 058/2021).
    /// </summary>
    public class MicrophoneInput : MonoBehaviour
    {
        /// <summary>16 kHz is plenty for a child's voice and keeps the pitch maths cheap.</summary>
        public const int PreferredRate = 16000;

        /// <summary>Samples handed on per read. GetData wraps around the end of the loop.</summary>
        const int Block = 512;

        /// <summary>Remembers that Android was told "Don't ask again": only the phone's settings can allow it now.</summary>
        const string BlockedKey = "safetouch.mic.blocked";

        /// <summary>
        /// No sound for this long after opening means the microphone did not really start. That happens on
        /// some Android phones when it is opened straight after the permission question, and after the app
        /// was in the background: it is closed and opened again.
        /// </summary>
        const float SilentStartSeconds = 1f;
        const int MaxRestarts = 3;

        AudioClip loop;
        string device;
        int readPosition;
        readonly float[] block = new float[Block];
        bool capturing;          // asked to capture (stays true while the app is in the background)
        float startedAt;
        bool soundArrived;
        int restarts;

        /// <summary>Raised when the microphone was open but can't be opened again (e.g. its permission was taken away).</summary>
        public event Action Lost;

        /// <summary>Raised with new samples (buffer, count) on the main thread. The buffer is reused.</summary>
        public event Action<float[], int> SamplesReady;

        public int SampleRate { get; private set; }

        public bool IsCapturing { get { return loop != null && Microphone.IsRecording(device); } }

        /// <summary>
        /// True when the phone has a microphone. On Android the list of microphones can be empty until the
        /// child's grown-up has allowed the app to use it, so before that every phone counts as having one:
        /// the permission is asked when a lesson first listens, and StartCapture checks for a real one.
        /// Without this, a lesson could quietly show the NO button and never listen at all.
        /// </summary>
        public static bool HasDevice
        {
            get
            {
#if UNITY_ANDROID && !UNITY_EDITOR
                if (!Permission.HasUserAuthorizedPermission(Permission.Microphone)) return true;
#endif
                return Microphone.devices.Length > 0;
            }
        }

        /// <summary>True once the app may use the microphone (always in the Editor).</summary>
        public static bool Authorized
        {
            get
            {
#if UNITY_ANDROID && !UNITY_EDITOR
                bool allowed = Permission.HasUserAuthorizedPermission(Permission.Microphone);
                if (allowed && Blocked) PlayerPrefs.DeleteKey(BlockedKey);   // allowed in the phone's settings since
                return allowed;
#else
                return true;
#endif
            }
        }

        /// <summary>True when Android will no longer ask: the microphone must be allowed in the phone's settings.</summary>
        public static bool Blocked { get { return PlayerPrefs.GetInt(BlockedKey, 0) == 1; } }

        /// <summary>
        /// Asks Android for the microphone the first time a lesson needs it.
        /// If the answer is no, the lessons keep their tap buttons instead.
        /// </summary>
        public static void RequestPermission(Action<MicrophoneAnswer> answered)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (Permission.HasUserAuthorizedPermission(Permission.Microphone)) { answered(MicrophoneAnswer.Granted); return; }
            var callbacks = new PermissionCallbacks();
            callbacks.PermissionGranted += _ =>
            {
                Core.AppSession.PermissionAnswered();
                PlayerPrefs.DeleteKey(BlockedKey);
                Log("the microphone was allowed");
                answered(MicrophoneAnswer.Granted);
            };
            callbacks.PermissionDenied += _ =>
            {
                Core.AppSession.PermissionAnswered();
                Log("the microphone was not allowed");
                answered(MicrophoneAnswer.Denied);
            };
            callbacks.PermissionDeniedAndDontAskAgain += _ =>
            {
                Core.AppSession.PermissionAnswered();
                PlayerPrefs.SetInt(BlockedKey, 1);
                PlayerPrefs.Save();
                Log("the microphone was not allowed, and Android won't ask again");
                answered(MicrophoneAnswer.Blocked);
            };
            // Unity 6: the question was closed without Allow or Don't allow. Without this, the lesson
            // waited for an answer that never came and the voice card stayed on "Get ready...".
            callbacks.PermissionRequestDismissed += _ =>
            {
                Core.AppSession.PermissionAnswered();
                Log("the microphone question was closed without an answer");
                answered(MicrophoneAnswer.Dismissed);
            };
            Core.AppSession.PermissionAsked();   // the question pauses the app: that is not the parent leaving
            Log("asking Android for the microphone");
            Permission.RequestUserPermission(Permission.Microphone, callbacks);
#else
            answered(HasDevice ? MicrophoneAnswer.Granted : MicrophoneAnswer.Denied);
#endif
        }

        /// <summary>A line in the log (logcat on the phone, filter "SafeTouch"), so a microphone problem can be traced.</summary>
        public static void Log(string message)
        {
            Debug.Log("[SafeTouch] Voice: " + message);
        }

        /// <summary>Opens this app's page in the phone's settings, where a grown-up can allow the microphone.</summary>
        public static void OpenAppSettings()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                Core.AppSession.PermissionAsked();   // leaving for the settings is not the parent leaving SafeTouch
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var uriClass = new AndroidJavaClass("android.net.Uri"))
                using (var uri = uriClass.CallStatic<AndroidJavaObject>("parse", "package:" + Application.identifier))
                using (var intent = new AndroidJavaObject("android.content.Intent", "android.settings.APPLICATION_DETAILS_SETTINGS", uri))
                {
                    intent.Call<AndroidJavaObject>("addFlags", 0x10000000);   // FLAG_ACTIVITY_NEW_TASK
                    activity.Call("startActivity", intent);
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("SafeTouch: could not open the app's settings: " + e.Message);
            }
#endif
        }

        /// <summary>Opens the default microphone. Returns false if the phone has none.</summary>
        public bool StartCapture()
        {
            if (IsCapturing) return true;
            restarts = 0;
            capturing = Open();
            return capturing;
        }

        bool Open()
        {
            if (!HasDevice) { Log("no microphone on this phone"); return false; }
            // On Android the list can still be empty just after the permission was given: null is the phone's own microphone.
            var devices = Microphone.devices;
            device = devices.Length > 0 ? devices[0] : null;

            int min, max;
            Microphone.GetDeviceCaps(device, out min, out max);
            SampleRate = min == 0 && max == 0 ? PreferredRate : Mathf.Clamp(PreferredRate, min, max);

            loop = Microphone.Start(device, true, 1, SampleRate);
            if (loop == null)
            {
                Log("the microphone could not be opened (" + (device ?? "default") + ")");
                return false;
            }
            SampleRate = loop.frequency;
            readPosition = 0;
            startedAt = Time.unscaledTime;
            soundArrived = false;
            Log("listening on " + (device ?? "the default microphone") + " at " + SampleRate + " Hz");
            return true;
        }

        void Close()
        {
            if (loop == null) return;
            Microphone.End(device);
            Destroy(loop);
            loop = null;
        }

        /// <summary>Reads whatever the microphone wrote since last frame, in fixed blocks.</summary>
        void Update()
        {
            if (!capturing) return;
            if (!IsCapturing) { Reopen("the microphone stopped"); return; }
            int writePosition = Microphone.GetPosition(device);
            if (writePosition < 0) return;
            int available = writePosition - readPosition;
            if (available < 0) available += loop.samples;
            if (available > 0) soundArrived = true;
            else if (!soundArrived && Time.unscaledTime - startedAt > SilentStartSeconds) { Reopen("no sound from the microphone"); return; }
            // A listener can stop the microphone while it hears a block (the NO was heard): loop is then gone.
            while (available >= Block && loop != null)
            {
                loop.GetData(block, readPosition);
                readPosition = (readPosition + Block) % loop.samples;
                available -= Block;
                if (SamplesReady != null) SamplesReady(block, Block);
            }
        }

        /// <summary>Closes and opens the microphone again, a few times at most; then gives up and says so.</summary>
        void Reopen(string why)
        {
            Close();
            if (restarts < MaxRestarts)
            {
                restarts++;
                Log(why + ": opening it again (" + restarts + ")");
                if (Open()) return;
            }
            Log(why + ": giving up");
            capturing = false;
            if (Lost != null) Lost();
        }

        /// <summary>Closes the microphone; the phone's recording indicator goes off.</summary>
        public void StopCapture()
        {
            capturing = false;
            Close();
        }

        void OnDisable()
        {
            StopCapture();
        }

        /// <summary>
        /// The microphone is closed while the app is in the background, and opened again when the child comes
        /// back to a lesson that is still listening.
        /// </summary>
        void OnApplicationPause(bool paused)
        {
            if (!capturing) return;
            if (paused) { Close(); return; }
            restarts = 0;
            if (!Open()) Reopen("the microphone could not be opened again");
        }
    }
}
