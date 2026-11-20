using System.Collections;
using System.Collections.Generic;
using System.Linq;
using SafeTouch.AR;
using SafeTouch.Data;
using SafeTouch.UI;
using UnityEngine;

namespace SafeTouch.Lessons
{
    /// <summary>
    /// Lesson 2, Safe or Unsafe? (FR4, FR5), answered by moving in the room.
    /// Each scenario card floats above the guide, and three colours lie on
    /// the floor behind them: green Safe, yellow Uncomfortable, red Unsafe.
    /// The child moves the guide onto a colour (drags them, or taps the
    /// colour and the guide walks there). Stepping on it says "You picked:
    /// Unsafe" and a ring fills; staying there confirms the choice, and the
    /// card flies into the colour. Then the guide walks home for the next
    /// card. Every answer is saved for the pre/post evaluation.
    ///
    /// Before each question a short 3D story plays (ScenarioStories): the
    /// child watches the situation happen, and can watch it again. After each
    /// card the child says how Keza feels (happy, uh-oh or scared). After an
    /// unsafe or uncomfortable card, the child chooses what Keza does next
    /// and helps the safe choice play out. Only the sorting answer is saved.
    ///
    /// Each age group plays its own deck (ScenarioManager), and ages 9 to 11
    /// play it differently: "Spot the Red Flag". While the story plays they
    /// tap Red flag! the moment something feels wrong, and a red flag goes up
    /// over the warning sign. After sorting, instead of the feelings step,
    /// they name the trick: a secret, a gift, a stranger, pressure, or none.
    /// </summary>
    public class ScenarioLesson : LessonBase
    {
        static readonly string[] Letters = { "A", "B", "C" };
        // Behind the guide (180 = far side), where the prompt card can't cover them;
        // Safe on the left of the screen, Unsafe on the right.
        static readonly float[] BasketAngles = { 222f, 180f, 138f };
        const float BasketRadius = 0.6f, BasketSize = 0.34f;
        const float ConfirmSeconds = 1.2f;   // standing on a colour this long chooses it

        readonly List<GameObject> baskets = new List<GameObject>();
        readonly List<Vector3> basketSpots = new List<Vector3>();
        readonly List<Color> basketColors = new List<Color>();
        readonly List<string> basketNames = new List<string>();
        readonly List<GameObject> flyingCards = new List<GameObject>();
        GameObject card, picked, fillRing;
        ScenarioStories stories;
        Vector3 home, lastGuidePosition;
        int candidate = -1;
        float stillSince;
        bool answering, flagSpotted;
        int correct;

        public override int Level { get { return 2; } }

        protected override void OnBegin()
        {
            correct = 0;
            int difficulty = Older ? 2 : 1;
            game.Scenarios.LoadScenarios(difficulty);
            home = keza.transform.position;
            if (stories == null) stories = gameObject.AddComponent<ScenarioStories>();
            stories.Setup(game, keza, (label, color, role) => Spawn(label, color, 1f, 0f, role));
            stories.Ask = (heading, body) => { Prompt(heading, body); TouchHint(""); };   // the words are in the question at the top
            BuildBaskets();
            TouchHint(T("scenario.touch.step", "Move {0} onto a colour."));
            ShowCard();
        }

        protected override void OnEnd()
        {
            answering = false;
            if (stories != null) stories.Clear();
            if (game.AR.Stage != null) game.AR.Stage.ClearStoryTime();   // back to the day, or the night the child chose
            foreach (var b in baskets) if (b != null) Destroy(b);
            baskets.Clear();
            basketSpots.Clear();
            basketColors.Clear();
            basketNames.Clear();
            ClearPick();
            if (card != null) Destroy(card);
            // A card still flying into its colour when the child leaves would stay in the room.
            foreach (var f in flyingCards) if (f != null) Destroy(f);
            flyingCards.Clear();
        }

        void BuildBaskets()
        {
            Color[] colors = { Theme.Safe, Theme.Caution, Theme.Unsafe };
            // The colours use the cards' own answer words, so they match the language.
            var first = game.Scenarios.Current;
            string[] names = first != null
                ? new[] { first.optionA, first.optionB, first.optionC }
                : new[] { "Safe", "Uncomfortable", "Unsafe" };
            for (int i = 0; i < 3; i++)
            {
                var spot = game.AR.PointAroundCharacter(BasketRadius, BasketAngles[i]);
                var basket = ARFx.FloorQuad("Sort " + names[i], ARFx.SoftDot, Theme.WithAlpha(colors[i], 0.8f), BasketSize);
                basket.transform.position = spot + Vector3.up * 0.005f;
                var ring = ARFx.FloorQuad("Ring", ARFx.Ring, colors[i], BasketSize * 1.15f);
                ring.transform.position = spot + Vector3.up * 0.006f;
                ring.transform.SetParent(basket.transform, true);
                FxAnimator.Pulse(ring);
                // The middle colour is straight behind the guide: its word stands above her head (at 0.34 her head
                // hid "Uncomfortable"), which also keeps the three words apart.
                var label = ARFx.Label(names[i], spot + Vector3.up * (i == 1 ? 0.66f : 0.2f), colors[i], 0.9f);
                label.transform.SetParent(basket.transform, true);
                if (game.AR.AnchorRoot != null) basket.transform.SetParent(game.AR.AnchorRoot, true);
                baskets.Add(basket);
                basketSpots.Add(spot);
                basketColors.Add(colors[i]);
                basketNames.Add(names[i]);
            }
        }

        void ShowCard()
        {
            var s = game.Scenarios.Current;
            if (s == null) { Finish(0, 0); return; }
            Header(string.Format(T("scenario.step", "Card {0} of {1}"), game.Scenarios.CurrentIndex + 1, game.Scenarios.Count));
            if (s.audioClip != null) game.Audio.PlayVoice(s.audioClip);
            if (stories.Has(s.scenarioId)) PlayStory(s);
            else AskQuestion(s);
        }

        /// <summary>The card's 3D story; the question comes when it ends, or at once with Skip.</summary>
        void PlayStory(Data.Scenario s)
        {
            answering = false;
            SetBaskets(false);
            if (card != null) Destroy(card);
            TouchHint("");
            flagSpotted = false;
            Coroutine run = null;
            System.Action skip = () =>
            {
                if (run != null) StopCoroutine(run);
                AskQuestion(s);
            };
            WatchPrompt(s, skip);
            run = StartCoroutine(StoryThenQuestion(s));
        }

        /// <summary>Ages 6 to 8: watch, or skip. Ages 9 to 11: also a Red flag! button, for the moment something feels wrong.</summary>
        void WatchPrompt(Data.Scenario s, System.Action skip)
        {
            var skipButton = new PromptOption(T("story.skip", "Skip"), Theme.Card, skip);
            if (!Older || flagSpotted)
            {
                Prompt(s.title, flagSpotted ? T("redflag.spotted", "Red flag spotted!") : T("story.watch", "Watch what happens."), skipButton);
                return;
            }
            Prompt(s.title, T("redflag.watch", "Watch. Tap Red flag! when something feels wrong."),
                new PromptOption(T("redflag.button", "Red flag!"), Theme.Unsafe, () => RedFlag(s, skip)), skipButton);
        }

        /// <summary>Right after the warning sign shows, a red flag goes up over it; too early, the child keeps watching.</summary>
        void RedFlag(Data.Scenario s, System.Action skip)
        {
            if (!Running || flagSpotted) return;
            if (!stories.RedFlagUp)
            {
                game.Audio.PlaySFX("tap");
                game.UI.ShowToast(T("redflag.notyet", "Not yet. Keep watching!"));
                return;
            }
            flagSpotted = true;
            stories.PlantFlag();
            game.Audio.PlaySFX("correct");
            game.UI.ShowToast(T("redflag.spotted", "Red flag spotted!"));
            WatchPrompt(s, skip);
        }

        IEnumerator StoryThenQuestion(Data.Scenario s)
        {
            yield return stories.Play(s.scenarioId, home);
            if (Running) AskQuestion(s);
        }

        void AskQuestion(Data.Scenario s)
        {
            if (answering) return;
            // Some stories end with the guide standing where a colour is (the tickling story left her on
            // "Uncomfortable"), so the question opened with an answer already half chosen. She walks home first.
            if (BasketAt(keza.transform.position, BasketSize * 0.75f) >= 0)
            {
                keza.WalkTo(home, () => { if (Running) AskQuestion(s); });
                return;
            }
            SetBaskets(true);
            TouchHint(T("scenario.touch.step", "Move {0} onto a colour."));

            // The card floats over the guide's home spot, in the room.
            if (card != null) Destroy(card);
            card = ARFx.Label(s.title, home + Vector3.up * 0.95f, Theme.Primary, 1f);
            if (game.AR.AnchorRoot != null) card.transform.SetParent(game.AR.AnchorRoot, true);

            // Just the question: the answer is a place in the room, not a button.
            if (stories.Has(s.scenarioId))
                Prompt(s.title, s.GetQuestion(), new PromptOption(T("story.again", "Watch again"), Theme.Card, () => WatchAgain(s)));
            else
                Prompt(s.title, s.GetQuestion());
            lastGuidePosition = keza.transform.position;
            stillSince = Time.time;
            candidate = -1;
            answering = true;
        }

        void WatchAgain(Data.Scenario s)
        {
            if (!answering) return;
            answering = false;
            ClearPick();
            stories.Clear();
            keza.WalkTo(home, () => { if (Running) PlayStory(s); });
        }

        void SetBaskets(bool show)
        {
            foreach (var b in baskets) if (b != null) b.SetActive(show);
        }

        /// <summary>Tapping a colour sends the guide walking onto it.</summary>
        protected override bool OnTap(ARTap tap)
        {
            if (stories != null && stories.HandleTap(tap)) return true;   // taking Keza to a safe grown-up
            if (!answering || !tap.hasFloor) return false;
            int i = BasketAt(tap.floor, BasketSize * 0.75f);
            if (i < 0) return false;
            keza.WalkTo(basketSpots[i], null);
            return true;
        }

        int BasketAt(Vector3 point, float reach)
        {
            for (int i = 0; i < basketSpots.Count; i++)
                if (Vector3.ProjectOnPlane(point - basketSpots[i], Vector3.up).magnitude <= reach) return i;
            return -1;
        }

        void Update()
        {
            if (!Running || !answering || keza == null) return;

            // Has the guide moved this frame? Standing still on a colour is what confirms it.
            if ((keza.transform.position - lastGuidePosition).sqrMagnitude > 0.00002f) stillSince = Time.time;
            lastGuidePosition = keza.transform.position;

            int on = BasketAt(keza.transform.position, BasketSize * 0.55f);
            if (on != candidate)
            {
                candidate = on;
                ClearPick();
                if (on >= 0) StepOn(on);
                else TouchHint(T("scenario.touch.step", "Move {0} onto a colour."));
            }
            if (candidate < 0) return;

            // The ring fills while the guide stands on the colour.
            float t = Mathf.Clamp01((Time.time - stillSince) / ConfirmSeconds);
            if (fillRing != null) fillRing.transform.localScale = Vector3.one * Mathf.Lerp(0.2f, 1f, t) * BasketSize * 1.3f;
            if (t >= 1f) Answer(Letters[candidate]);
        }

        /// <summary>"You picked: Unsafe" - said and shown as soon as the guide steps on a colour.</summary>
        void StepOn(int i)
        {
            game.Audio.PlaySFX("tap");
            string line = string.Format(T("scenario.picked", "You picked: {0}"), basketNames[i]);
            TouchHint(line + "  " + T("scenario.stay", "Stay to choose it."));
            // Above the guide's head and name, where the guide can't cover it.
            picked = ARFx.Label(line, basketSpots[i] + Vector3.up * 0.88f, basketColors[i], 1.1f);
            // The card's title floats at the same height over the guide's home: "You picked: Uncomfortable" was
            // drawn over "Too much tickling". The title rests while the pick is shown (the card at the top has it).
            if (card != null) card.SetActive(false);
            fillRing = ARFx.FloorQuad("Choosing", ARFx.Ring, Color.white, BasketSize * 0.3f);
            fillRing.transform.position = basketSpots[i] + Vector3.up * 0.008f;
            if (game.Reader != null) game.Reader.SpeakIfAuto(line);
        }

        void ClearPick()
        {
            if (picked != null) Destroy(picked);
            if (fillRing != null) Destroy(fillRing);
            picked = fillRing = null;
            if (card != null) card.SetActive(true);
        }

        void Answer(string letter)
        {
            if (!answering) return;
            answering = false;
            if (card != null) card.SetActive(true);   // it flies into the chosen colour
            var s = game.Scenarios.Current;
            bool right = game.Scenarios.CheckAnswer(letter);
            if (right) correct++;
            game.Progress.RecordScenario(s, letter, right);

            int index = System.Array.IndexOf(Letters, letter);
            ClearPick();
            if (card != null && index >= 0)
            {
                flyingCards.Add(card);
                StartCoroutine(Drop(card, basketSpots[index], right));
            }
            else if (card != null) Destroy(card);
            card = null;
            if (right) keza.Bounce();

            string message = s.GetFeedback(Older, T("deeper", "Think deeper:"));
            if (!right)
                message = string.Format(T("scenario.answer", "The answer is: {0}."), s.GetOptionText(s.correctAnswer)) + " " + message;
            Feedback(right, message, () => { if (Older) AskTrick(s); else AskFeeling(s); });
        }

        // ---- Ages 9 to 11: what's the trick? ----

        static readonly string[] Tricks = { "secret", "gift", "stranger", "pressure", "none" };

        /// <summary>
        /// "What's the trick?" The child names the warning sign in the story (or sees there is none), so they can
        /// spot it in real life. Three answers: the right one, "No trick" (or another trick on a safe card) and one
        /// more. Practice only: not saved.
        /// </summary>
        void AskTrick(Data.Scenario s)
        {
            if (!Running) return;
            SetBaskets(false);
            if (card != null) Destroy(card);
            TouchHint("");
            string right = TrickOf(s);
            var picks = new List<string> { right, right == "none" ? Tricks[Random.Range(0, 4)] : "none" };
            picks.Add(Tricks.Where(t => !picks.Contains(t)).OrderBy(t => Random.value).First());
            Prompt(T("trick.question", "What's the trick?"), s.title,
                Shuffle(picks.Select(t => new PromptOption(TrickLabel(t), TrickColour(t), () => ChoseTrick(s, t, right))).ToArray()));
        }

        static string TrickOf(Data.Scenario s)
        {
            if (!string.IsNullOrEmpty(s.trick) && System.Array.IndexOf(Tricks, s.trick) >= 0) return s.trick;
            return s.correctAnswer == "A" ? "none" : "secret";
        }

        void ChoseTrick(Data.Scenario s, string chosen, string right)
        {
            if (chosen != right)
            {
                Feedback(false, T("trick.again", "Look again: what did they ask for, or offer?"), () => AskTrick(s));
                return;
            }
            Feedback(true, TrickWhy(right), () => ActItOut(s));
        }

        static string TrickLabel(string trick)
        {
            switch (trick)
            {
                case "secret": return T("card.trick.secret", "A secret");
                case "gift": return T("card.trick.gift", "A gift");
                case "stranger": return T("card.trick.stranger", "A stranger");
                case "pressure": return T("card.trick.pressure", "Pressure");
                default: return T("card.trick.none", "No trick");
            }
        }

        // One colour per kind of trick, the same on every card, so the colour never gives the answer away.
        static Color TrickColour(string trick)
        {
            switch (trick)
            {
                case "secret": return Theme.Hex("#7A5CC7");
                case "gift": return Theme.Hex("#C77A1E");
                case "stranger": return Theme.Primary;
                case "pressure": return Theme.Hex("#2BA3A0");
                default: return Theme.Safe;
            }
        }

        static string TrickWhy(string trick)
        {
            switch (trick)
            {
                case "secret": return T("trick.secret.why", "A secret! Safe people never ask you to hide touching, photos or gifts. Tell a grown-up.");
                case "gift": return T("trick.gift.why", "A gift with a catch! Presents that come with a secret or a favour are a trick.");
                case "stranger": return T("trick.stranger.why", "A stranger! Someone you don't know, online or in person, never asks you to come, send or show.");
                case "pressure": return T("trick.pressure.why", "Pressure! \"You must\" and \"just a little\" push you. Your body, your choice.");
                default: return T("trick.none.why", "No trick here. They asked first, and you could say no.");
            }
        }

        /// <summary>
        /// "How does Keza feel?" Happy, uneasy or scared. Safe touch feels good; an "uh-oh" feeling inside
        /// is the body's warning, the first sign that something is not right. Practice only: not saved.
        /// </summary>
        void AskFeeling(Data.Scenario s)
        {
            if (!Running) return;
            SetBaskets(false);
            if (card != null) Destroy(card);
            TouchHint("");   // the colours are gone: "move onto a colour" no longer applies
            bool safe = s.correctAnswer == "A";
            Prompt(string.Format(T("feel.question", "How does {0} feel?"), GuideName), s.title,
                new PromptOption(T("feel.happy", "Happy"), Theme.Safe, () => Felt(s, 0, safe)),
                new PromptOption(T("feel.uneasy", "Uh-oh"), Theme.Caution, () => Felt(s, 1, safe)),
                new PromptOption(T("feel.scared", "Scared"), Theme.Unsafe, () => Felt(s, 2, safe)));
        }

        /// <summary>Keza shows the feeling; then a word on why, and on to acting it out.</summary>
        void Felt(Data.Scenario s, int feeling, bool safe)
        {
            bool happy = feeling == 0;
            keza.SayFor(happy ? T("feel.happy.say", "I feel happy!")
                : feeling == 1 ? T("feel.uneasy.say", "I have an uh-oh feeling...")
                : T("feel.scared.say", "I feel scared!"), game.AR.OpaqueMaterial, 3f);
            if (happy)
            {
                keza.Bounce();
                ARFx.Burst(keza.transform.position + Vector3.up * 0.45f, Theme.Sun);
            }
            else FxAnimator.Shake(keza.gameObject);

            if (happy == safe)
            {
                game.Audio.PlaySFX("correct");
                string why = safe
                    ? T("feel.safe.right", "Yes! This touch feels good: {0} feels happy and safe.")
                    : T("feel.unsafe.right", "Yes. That uh-oh feeling inside is your body's warning. Always listen to it!");
                Prompt(string.Format(T("feel.question", "How does {0} feel?"), GuideName), string.Format(why, GuideName),
                    new PromptOption(T("continue", "Continue"), Theme.Primary, () => ActItOut(s)));
                return;
            }
            string note = safe
                ? T("feel.safe.think", "Here {0} likes it and feels safe. But if a touch ever feels wrong, that feeling matters.")
                : T("feel.unsafe.think", "Even when it starts as fun, a game or a treat, deep inside {0} has an uh-oh feeling. Listen to it!");
            Feedback(false, string.Format(note, GuideName), () => AskFeeling(s));
        }

        /// <summary>After an unsafe or uncomfortable card: what should Keza do now? The safe choice plays out.</summary>
        void ActItOut(Data.Scenario s)
        {
            if (!Running) return;
            var act = stories.ActFor(s.scenarioId);
            if (act == null) { NextCard(); return; }
            SetBaskets(false);
            if (card != null) Destroy(card);
            // Back to the middle first, so the two choices lie around Keza where the story happened.
            keza.WalkTo(home, () =>
            {
                if (!Running) return;
                ChooseInRoom(string.Format(act.question, GuideName), s.title, Shuffle(
                    new PromptOption(act.right, Theme.Safe, () => ActRight(act)),
                    new PromptOption(act.wrong, Theme.Caution, () => Feedback(false, act.wrongNote, null))));   // null: the same two answers stay to try again
            });
        }

        void ActRight(ScenarioStories.ActOut act)
        {
            keza.Stop();
            Prompt(string.Format(T("story.act.watch", "Watch {0}!"), GuideName), act.right);
            if (!act.sayNo) { StartCoroutine(PlayThenPraise(act)); return; }
            // Saying NO out loud first, like Keza, with the voice coach (or a NO button).
            WarmUpVoice(() => SayNo(T("story.say_no.title", "Say NO!"),
                T("story.say_no.body", "Say NO out loud, in a strong voice, like you mean it."),
                T("story.say_no.button", "NO!"),
                rating =>
                {
                    Prompt(string.Format(T("story.act.watch", "Watch {0}!"), GuideName), act.right);
                    StartCoroutine(PlayThenPraise(act));
                }));
        }

        IEnumerator PlayThenPraise(ScenarioStories.ActOut act)
        {
            yield return act.play();
            if (!Running) yield break;
            Feedback(true, act.praise, NextCard);
        }

        /// <summary>The card flies into the chosen colour and bursts there.</summary>
        IEnumerator Drop(GameObject flying, Vector3 spot, bool right)
        {
            var start = flying.transform.position;
            var end = spot + Vector3.up * 0.05f;
            var startScale = flying.transform.localScale;
            for (float t = 0f; t < 1f && flying != null; t += Time.deltaTime * 2.2f)
            {
                flying.transform.position = Vector3.Lerp(start, end, Mathf.SmoothStep(0f, 1f, t)) + Vector3.up * Mathf.Sin(t * Mathf.PI) * 0.12f;
                flying.transform.localScale = startScale * Mathf.Lerp(1f, 0.3f, t);
                yield return null;
            }
            if (flying == null) yield break;
            ARFx.Burst(end, right ? Theme.Sun : Theme.Caution);
            flyingCards.Remove(flying);
            Destroy(flying);
        }

        /// <summary>The guide walks home, then the next card appears.</summary>
        void NextCard()
        {
            stories.Clear();
            if (game.Scenarios.IsLast)
            {
                Finish(correct, game.Scenarios.Count);
                return;
            }
            game.Scenarios.Next();
            TouchHint(T("scenario.touch.step", "Move {0} onto a colour."));
            keza.WalkTo(home, () => { if (Running) ShowCard(); });
        }
    }
}
