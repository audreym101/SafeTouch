using System;
using System.Collections.Generic;
using SafeTouch.AR;
using SafeTouch.Core;
using SafeTouch.UI;
using SafeTouch.Voice;
using UnityEngine;

namespace SafeTouch.Lessons
{
    /// <summary>
    /// Shared behaviour for the 3D lessons: header, prompt card,
    /// narration, spawned figures and clean-up when the child exits.
    /// </summary>
    public abstract class LessonBase : MonoBehaviour
    {
        protected GameManager game;
        protected ARCharacter keza;
        readonly List<ARFigure> figures = new List<ARFigure>();

        public abstract int Level { get; }
        public bool Running { get; private set; }

        /// <summary>Raised with (score, maximum score) when the lesson ends normally.</summary>
        public event Action<int, int> Completed;

        public void Begin(GameManager gameManager)
        {
            game = gameManager;
            keza = game.AR.Character;
            Running = true;
            game.AR.ClearMovable();
            game.AR.Touch.DragEnabled = true;
            game.AR.Touch.Tapped += HandleTap;
            TouchHint(T("touch.hint", "Tap {0} to say hi. Drag people to move them."));
            OnBegin();
        }

        void HandleTap(ARTap tap)
        {
            if (!Running) return;
            if (choice != null && choice.HandleTap(tap)) return;
            if (!OnTap(tap)) game.AR.DefaultTap(tap);
        }

        ChoiceCircles choice;

        /// <summary>
        /// Asks a question whose answers are places on the floor around the
        /// guide, each with a solid coloured sign (see ChoiceCircles). The card
        /// shows the same answers as big buttons in the same colours; a button
        /// sends the guide walking onto its answer. The arrow buttons appear
        /// too, to walk the guide there.
        /// </summary>
        protected void ChooseInRoom(string heading, string body, params PromptOption[] options)
        {
            if (!Running) return;   // a walk that ends after the child left must not put answers in the room
            ClearChoice();
            if (choice == null) choice = gameObject.AddComponent<ChoiceCircles>();
            choice.enabled = true;
            choice.Show(game, keza, options);
            var buttons = new PromptOption[choice.Count];
            for (int i = 0; i < buttons.Length; i++) buttons[i] = choice.ButtonFor(i);
            game.UI.Lesson.ShowPrompt(heading, body, buttons);   // not Prompt: that would clear the answers just shown
            MovePad(true);
            TouchHint(T("choice.touch", "Move {0} onto your answer."));
        }

        void ClearChoice()
        {
            if (choice == null || !choice.Active) return;
            choice.Clear();
            MovePad(false);
        }

        /// <summary>Shows or hides the arrow buttons that walk the guide.</summary>
        protected void MovePad(bool show)
        {
            game.UI.Lesson.ShowMovePad(show);
        }

        /// <summary>
        /// A tap in the room: a person, a floor point, a letter or a body dot.
        /// Return true when the lesson used it; otherwise Keza says hello or
        /// the floor ripples.
        /// </summary>
        protected virtual bool OnTap(ARTap tap) { return false; }

        /// <summary>The small line above the card that says what touching the room does now ({0} is the guide's name).</summary>
        protected void TouchHint(string text)
        {
            game.UI.Lesson.SetTouchHint(string.Format(text, Localization.CharacterName));
        }

        /// <summary>Stops the lesson and removes everything it placed in the room.</summary>
        public void End()
        {
            if (!Running) return;
            Running = false;
            game.AR.Touch.Tapped -= HandleTap;
            game.AR.Touch.EndManipulate();
            game.AR.Touch.DragEnabled = true;
            if (choice != null) choice.Clear();
            MovePad(false);
            StopAllCoroutines();
            game.UI.Lesson.HideVoice();
            if (game.Voice != null) game.Voice.Stop();   // the microphone is never left open after a lesson
            foreach (var f in figures) if (f != null) Destroy(f.gameObject);
            figures.Clear();
            game.AR.ClearMovable();
            if (keza != null) keza.ClearProps();
            OnEnd();
        }

        protected abstract void OnBegin();
        protected virtual void OnEnd() { }

        protected void Finish(int score, int max)
        {
            End();
            if (Completed != null) Completed(score, max);
        }

        protected string Title
        {
            get { return LessonInfo.For(Level).Title(Older); }
        }

        protected void Header(string step)
        {
            game.UI.Lesson.SetHeader(Title, step);
        }

        /// <summary>A card with words (and buttons, if any). Any answer circles in the room are taken away.</summary>
        protected void Prompt(string heading, string body, params PromptOption[] options)
        {
            if (!Running) return;
            ClearChoice();
            game.UI.Lesson.ShowPrompt(heading, body, options);
        }

        /// <summary>
        /// The question is answered: its buttons and its answers in the room go, so a second tap (or walking the
        /// guide onto another answer while the next person walks up) can't score twice or start the next step twice.
        /// </summary>
        protected void ClearAnswers()
        {
            ClearChoice();
            game.UI.Lesson.ClearAnswers();
        }

        /// <summary>
        /// Asks the child to say NO out loud and coaches how it sounded
        /// (loud, steady pitch, short). Without a microphone, or with voice
        /// switched off by a parent, it shows a NO button instead. After "Not
        /// now" on the microphone card, the voice card still opens: it says the
        /// microphone is off and offers the NO button or "Use my voice".
        /// done gets the best try, or null when the child tapped.
        /// </summary>
        protected void SayNo(string heading, string body, string buttonLabel, Action<NoRating> done)
        {
            if (game.Voice != null && (game.Voice.Available || game.Voice.CanAskAgain))
            {
                game.UI.Lesson.ShowVoice(heading, body, game.Voice, rating =>
                {
                    if (!Running) return;
                    game.Progress.RecordNo(rating);
                    done(rating);
                });
                return;
            }
            Prompt(heading, body, new PromptOption(buttonLabel, Theme.Unsafe, () => done(null)));
        }

        /// <summary>
        /// Before the first spoken NO, the child says "Hello Keza!" in their
        /// everyday voice so the coach can compare against it. Skipped when
        /// voice is off, already done this session, or the child taps Skip.
        /// </summary>
        protected void WarmUpVoice(Action next)
        {
            var voice = game.Voice;
            if (voice == null || !voice.Available || voice.Settings.calibrated) { next(); return; }

            Prompt(T("voice.warmup.title", "Warm up your voice"),
                T("voice.warmup.body", "Say \"Hello Keza!\" in your everyday voice, so Keza knows how you sound."),
                new PromptOption(T("voice.warmup.skip", "Skip"), Theme.Card, () => { voice.Stop(); next(); }));
            voice.ListenToTalkingVoice(heard =>
            {
                if (!Running) return;
                if (heard) keza.Bounce();
                Prompt(heard ? T("voice.warmup.thanks", "Hello to you too!") : T("voice.warmup.missed", "That's okay!"),
                    T("voice.warmup.next", "Now let's practise a strong NO."),
                    new PromptOption(T("continue", "Continue"), Theme.Primary, next));
            });
        }

        /// <summary>True for the 9 to 11 age group, who get the extra "think deeper" steps.</summary>
        protected bool Older
        {
            get { return game.Progress.GetData().ageGroup == "9-11"; }
        }

        protected static string T(string key, string english)
        {
            return Localization.T(key, english);
        }

        /// <summary>Plays a narration clip, e.g. "bubble_intro" plays bubble_intro_en or bubble_intro_rw.</summary>
        protected void Narrate(string clipKey)
        {
            if (string.IsNullOrEmpty(clipKey)) return;
            game.Audio.PlayVoice(clipKey + "_" + Localization.Language);
        }

        /// <summary>
        /// Places a person in the room. role ("parent", "mum", a trusted-adult id...)
        /// picks a matching model when there is one. They can be dragged unless a
        /// lesson says otherwise (SetMovable).
        /// </summary>
        protected ARFigure Spawn(string label, Color color, float radius, float angle, string role = null)
        {
            var f = game.AR.SpawnFigure(label, color, radius, angle, role);
            figures.Add(f);
            return f;
        }

        /// <summary>The guide's name: the one the child typed, or "Keza".</summary>
        protected static string GuideName
        {
            get { return Localization.CharacterName; }
        }

        /// <summary>Removes the figures this lesson placed, before a new round.</summary>
        protected void ClearFigures()
        {
            foreach (var f in figures) if (f != null) Destroy(f.gameObject);
            figures.Clear();
            game.AR.ClearMovable();
        }

        /// <summary>
        /// "That's right!" or "Let's think again", then next. With a next step the question is over and its
        /// answers are taken away; with none (null) the child tries the same question again.
        /// </summary>
        protected void Feedback(bool correct, string message, Action next)
        {
            if (!Running) return;   // e.g. Keza finished walking to a helper after the child left the lesson
            if (next != null) ClearAnswers();
            game.UI.ShowFeedback(
                correct ? T("feedback.correct", "That's right!") : T("feedback.tryagain", "Let's think again"),
                message, correct ? FeedbackTone.Correct : FeedbackTone.TryAgain,
                next == null ? (Action)null : () => { if (Running) next(); });
            if (correct && keza != null) keza.Bounce();
        }

        /// <summary>Shuffles answer buttons so the right answer is not always first.</summary>
        protected static PromptOption[] Shuffle(params PromptOption[] options)
        {
            for (int i = options.Length - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                var tmp = options[i];
                options[i] = options[j];
                options[j] = tmp;
            }
            return options;
        }
    }
}
