# SafeTouch

**An Android app with a 3D guide character that teaches children aged 6 to 11 in Rwanda how to recognise personal boundaries, spot unsafe situations and get help from a trusted adult.**

SafeTouch is a 3D character app. Keza, a friendly 3D guide, appears straight away in her own 3D world: a park with a house, trees and people, and a classroom for school stories. The phone's camera is never used. With Keza the child works through four short lessons:
- the personal space bubble
- safe-or-unsafe scenario cards, each played out first as a short 3D story (a car pulls up and a stranger offers sweets...), then acted out: the child chooses what Keza does and watches the safe choice happen
- the STOP response (Say no, Tell, Openly explain, Protect yourself)
- building a "helping hand" of trusted adults

Two games then bring the lessons back. The **Memory Quest** has three rounds: match pairs, find the helpers, and a timed chase. In **Bubble Guard**, the child says NO to unsafe requests. Children 9 to 11 get deeper content throughout.

A parent consents first, confirming by an emailed code. A grown-ups area, behind a check, gives parents and teachers conversation guides, warning signs and Rwandan helplines. Everything runs in English or Kinyarwanda. The lessons work offline, and the child's progress stays on the phone.

| | |
|---|---|
| **Walkthrough video (final app)** | <https://drive.google.com/file/d/1SoHVzVPsv8q6HQRLMEX3PHhbqoZdXk-n/view?usp=drive_link> |
| **SafeTouch APK (Android app)** | <https://drive.google.com/file/d/12Cbt06qKZ_DRtT6pSSkuKyoJXDvrN-z4/view?usp=drive_link> |
| **Slides** | <https://docs.google.com/presentation/d/11pZDm7RtZP0jWIlbLVvvXbUxQKte1ffR/edit?usp=sharing&ouid=108856344753909988670&rtpof=true&sd=true> |
| **Earlier walkthrough, part 1** | <https://drive.google.com/file/d/150w3CpT56D7EQpa-0JFLTIietCD34cpX/view?usp=sharing> |
| **Earlier walkthrough, part 2** | <https://drive.google.com/file/d/1JzQpt8upAtpz01TeV0gTMEao6Yh_i4RG/view?usp=sharing> |
| **Technical report (PDF)** | <https://drive.google.com/file/d/1EdFF53G_4J6cSFVvZaDhoYj14elDZ1CL/view?usp=sharing> |
| **GitHub repository** | <https://github.com/audreym101/SafeTouch> (branch `audrey`) |
| **Earlier demo (initial build)** | <https://youtu.be/FnD_9e-jiUc> |
| **Figma prototype** | [Open in Figma](https://www.figma.com/proto/LGF1ZxkHqCZH1Lswr6zrMm/Untitled?page-id=1%3A1521&node-id=1-2914&p=f&viewport=165%2C-166%2C0.17&t=y4xb4JWYI30hmsgq-1&scaling=min-zoom&content-scaling=fixed&starting-point-node-id=1%3A2890&show-proto-sidebar=1) |
| **Platform** | Android 8.0+ (API 26), ARM64, OpenGL ES 3. No camera, ARCore or Google Play Services for AR needed |
| **Built with** | Unity 6 LTS (3D, Input System, uGUI), C#; Node.js + Express API on Render with MongoDB Atlas |

---

## Contents

1. [Scope alignment: planned and built](#1-scope-alignment-planned-and-built)
2. [Technical requirements](#2-technical-requirements)
3. [Install and run](#3-install-and-run)
4. [How it works](#4-how-it-works)
5. [Testing and results](#5-testing-and-results)
6. [Performance and compatibility](#6-performance-and-compatibility)
7. [Code quality, OOP and algorithms](#7-code-quality-oop-and-algorithms)
8. [Repository structure](#8-repository-structure)
9. [Designs](#9-designs)
10. [Assets, hardware and deployment](#10-assets-hardware-and-deployment)
11. [Privacy and child safety](#11-privacy-and-child-safety)
12. [Panel feedback and what changed](#12-panel-feedback-and-what-changed)

---

## 1. Scope alignment: planned and built

FR and NFR numbers are the requirements in the approved proposal (§3.3).

| Planned feature | Intended purpose | Current status | Evidence |
|---|---|---|---|
| **FR1** Detect a horizontal surface through the camera | Put Keza on a floor so the lesson happens in a real-looking space | **Changed: replaced by the 3D world** (see *Scope changes*). Keza stands on the floor of her own 3D park, so no surface has to be found | `AR/Stage3D.cs`, [docs/3d-mode.md](docs/3d-mode.md) |
| **FR2** Place the character and move it | Let the child act out each situation | **Completed.** Keza appears at once on the playground. She and the visitors can be dragged, tapped or walked with arrow buttons. **+ / −** and pinch make her bigger or smaller | `ARManager.PlaceGuide()`, `ARManager.ChangeSize()`, `AR/ARTouch.cs`, `UI/SizeButtons.cs` |
| **FR3** Personal space bubble with 3 zones | Show "too close" as distance: red 0.3 m, yellow 0.6 m, green 0.9 m | **Completed.** Visitors walk in and the child decides what Keza does. A body map names every part on a clothed character: gentle words for 6 to 8 (private parts, bottom), the proper names for 9 to 11 (vulva and vagina or penis and testicles, breasts, buttocks and anus). Then a **Find it!** round asks the child to tap them | `Lessons/PersonalSpaceBubbleLesson.cs`, `AR/BodyMap.cs` |
| **FR4** Scenario cards with answer selection | Practise telling safe, uncomfortable and unsafe apart | **Completed.** 19 cards in two decks that share no cards: 9 for ages 6 to 8 and 10 for ages 9 to 11. Four happen after dark (late after school, lost at the market, someone following, a video call at night). Ages 9 to 11 play the deck as *Spot the Red Flag*: they tap the moment something feels wrong, then name the trick. Each card first plays as a 3D story with Keza; the child says how Keza feels (happy, uh-oh or scared), and unsafe and uncomfortable cards end with acting out the safe choice, taking Keza to Mum themselves ([docs/scenario-stories.md](docs/scenario-stories.md)). Answers are glowing circles on the floor | `Lessons/ScenarioLesson.cs`, `Lessons/ScenarioStories.cs`, `Lessons/ChoiceCircles.cs`, `Resources/Content/scenarios.json` |
| **FR5** Feedback and explanations | Correct gently, never shame | **Completed.** Every answer is explained; ages 9 to 11 also get *Think deeper* | `ScenarioLesson.cs`, `UIManager.ShowFeedback()` |
| **FR6** Interactive STOP framework | Rehearse the response in the body, not only read it | **Completed.** The child collects the S-T-O-P letters around Keza, then acts out each step | `Lessons/StopFrameworkLesson.cs`, `Lessons/LetterHunt.cs` |
| **FR7** Trusted adults placed in AR | Help the child name who to tell | **Completed, in 3D.** Pick 2 to 8 roles, which stand in an arc around Keza in her 3D world | `Lessons/TrustedAdultsLesson.cs`, `UI/Screens/AdultsScreen.cs` |
| **FR8** Progress saved locally | Keep progress without an account | **Completed.** Unlocks, stars, badges, best scores and scenario answers are saved as JSON in `PlayerPrefs`. **My badges** shows them like a game's trophy room: a rank that grows with each lesson (Bubble Buddy, Brave Voice... or Boundary Keeper, STOP Pro... for 9 to 11), a journey path with stars on each stop, a shelf of gold medals and the child's records | `Managers/ProgressManager.cs`, `Data/Progress.cs`, `UI/Screens/BadgesScreen.cs` |
| **FR9** Parent and teacher resources | Support the conversation at home and school | **Completed.** Grown-up check, talk guides, warning signs, helplines, the child's answers | `UI/Screens/ParentGateScreen.cs`, `ParentScreen.cs` |
| **FR10** English and Kinyarwanda | Reach children in their first language | **Partial.** The whole app switches, but the Kinyarwanda is a first draft that a native speaker and the content experts must check | `Core/Localization.cs`, `Resources/Content/*_rw.json`, `Tests/EditMode/LocalisationTests.cs` |
| **NFR1** No identifying data about the child | Child protection, Rwanda's Law N° 058/2021 | **Completed.** Only an age band, an optional first name or nickname, and roles are kept, all on the phone. No photo or location is kept. The only sound kept is a few recordings of the child's spoken NO, on the phone only, never sent, which the parent can switch off or delete (consent terms 1.6) | `Data/Progress.cs`, `Voice/NoRecorder.cs`, `backend/src/validate.js` |
| **NFR2** Android 8.0+ | Run on phones families already own | **Completed.** Every lesson runs in the 3D world on any Android 8.0+ phone (64-bit, OpenGL ES 3); no ARCore phone is needed | `Editor/SafeTouchSetup.cs`, `AR/Stage3D.cs` |
| **NFR4 / NFR5** Child-friendly, not frightening | Keep the experience safe and fun | **Completed.** Large targets, calm colours, no buzzers; being "caught" only explains and replays | `UI/Theme.cs`, `UI/Decor.cs` |
| **NFR6** Easy exit from any screen | The child can always stop | **Completed.** A Back button on every screen returns to where the child came from; the Android back key works too | `UIScreen.StandardColumn()`, `UIManager.CameFrom()` |
| Parental consent and verification *(added)* | A parent agrees before first use and keeps a copy of what they agreed | **Completed.** Terms, four agreements and contact details. The API emails a 6-digit code and a copy of the full terms. Withdrawing deletes everything | `UI/Screens/ConsentScreen.cs`, `Services/ConsentService.cs`, `backend/src/consent.js`, `mailer.js`, [docs/consent.md](docs/consent.md) |
| Parent login and email change *(added)* | Keep the parent area for parents; recover a lost email | **Completed.** Login code by email (and SMS if switched on). The email can be changed from the login screen, and the code goes to the new address | `UI/Screens/LoginScreen.cs`, `ChangeEmailScreen.cs`, [docs/login.md](docs/login.md) |
| Voice coach: saying NO out loud *(added)* | Practise a loud, firm NO with instant feedback | **Completed.** Loud, steady and short, 0 to 3 stars and one tip. No speech recognition. Before the microphone is first used, Keza explains why in a card with a microphone picture, then Android asks | `Scripts/Voice/`, `UI/VoicePanel.cs`, `GameManager.ExplainMicrophone`, [docs/voice-coach.md](docs/voice-coach.md) |
| My NO: practise, hear it, see what you achieved *(added)* | Children rehearse a firm NO whenever they like, and the child and the parent can hear and see it growing | **Completed.** A **My NO** tile on the menu. The child practises with the voice coach, sees their record, 3-star NOs and NOs said, a bar chart of how their NO has grown with the PASS line, eight goals (First NO to Mighty NO), and plays back their first, best and newest NOs. Parents hear the first, best and latest in Grown-ups › My child and can delete them or switch recording off. Recordings stay on the phone and are never sent. Consent terms 1.6 | `UI/Screens/MyNoScreen.cs`, `UI/NoClipRow.cs`, `Voice/NoRecorder.cs`, `Voice/Analysis/NoJournal.cs`, [docs/voice-coach.md](docs/voice-coach.md#my-no-practice-achievements-and-recordings) |
| Memory Quest and Bubble Guard games *(added)* | Recall instead of re-reading, and keep children coming back | **Completed.** The Memory Quest has three rounds: match the pairs, find your helper, and the safe places chase. Its "build STOP" round was taken out because it repeated lesson 3. Bubble Guard visitors bring their trick (sweets, money, a lost puppy, a car pulling up, a phone), and every NO names the trick. Ages 9 to 11 get 12 visitors and more tricks | `Lessons/ReviewLesson.cs`, `Lessons/BubbleGuardGame.cs`, [docs/bubble-guard.md](docs/bubble-guard.md) |
| Kids' menu, cartoons, music and letter size *(added)* | Make the app easy to find your way in, and inviting | **Completed.** Menu hub, round fonts, generated music and pop sounds, three letter sizes, read-aloud. On the lesson map, ages 6 to 8 see a cartoon animal on each lesson; ages 9 to 11 see a mission-badge emblem instead (a target, a magnifying glass, a STOP sign, two people, a star, a shield) | `UI/Screens/MenuScreen.cs`, `UI/Decor.cs`, `Managers/AudioManager.cs`, `UI/TextSize.cs`, `Voice/ReadAloud.cs`, [docs/menu-and-sound.md](docs/menu-and-sound.md) |
| Keza's look (six skin tones) | Children see someone like themselves | **Completed** | `AR/SkinToneApplier.cs`, `Shaders/SkinTone.shader`, [docs/skin-tones.md](docs/skin-tones.md) |
| Girl or boy helper *(added)* | Boys see a helper like them too | **Completed.** The child picks Keza (a girl) or Ganza (a boy) on the name screen or in Keza's look; consent terms 1.4. Both are lifelike children on the same model, in everyday clothes, with Ganza's hair cut short | `Editor/SafeTouchCharacters.cs` (`BuildHelpers`), `UI/Screens/NameScreen.cs`, [docs/skin-tones.md](docs/skin-tones.md) |
| Solid answer choices *(added)* | Children see their options clearly | **Completed.** When Keza must choose (what should Keza do?), each answer is a coloured pad with a solid sign (A, B, big white words), and the card shows the same answers as big buttons in the same colours. Every button in the app has a solid darker edge | `Lessons/ChoiceCircles.cs`, `UI/UIFactory.cs` |
| Room for the people *(added)* | The 3D people are the focus, not the cards | **Completed.** The lesson screen is split: the question at the top in a speech bubble with a "?", the answers at the bottom as big buttons side by side, each with its letter in a white circle, and the middle left free for the people. The tools are round picture buttons (read aloud, day or night, move, closer, further) | `UI/Screens/LessonScreen.cs`, `UI/Icons.cs` |
| Natural, easy movement *(added)* | Children move people easily, and people move like people | **Completed.** Keza, Ganza and the classmate step with their legs and swing their arms; everyone turns smoothly and eases in and out of a walk. The child drags a person, twists two fingers to turn them, or uses the move pad (hold an arrow to keep walking, turn buttons). A swipe on the grass swings the camera around. People walk the park's paths in the background | `AR/WalkCycle.cs`, `AR/ARFigure.cs`, `AR/ARTouch.cs`, `AR/Stage3D.cs`, [docs/3d-mode.md](docs/3d-mode.md) |
| NO power meter *(added)* | Children learn to say NO loudly and firmly | **Completed.** When the child says NO out loud, a big "NO power" bar rises with their voice and shows a number from 0 to 100. Reaching the PASS line (a firm, strong voice) passes; quieter tries are asked to try again, louder. A white mark holds the loudest point of each try, and a gold mark shows the child's record, their loudest NO ever, with a cheer for a new record. Only the number is kept, never the sound; parents see it in Grown-ups › My child. Consent terms 1.5 | `UI/VoicePanel.cs`, `Voice/Analysis/NoRating.cs` (`Power`), `Managers/ProgressManager.cs` (`RecordNoPower`), [docs/consent.md](docs/consent.md) |
| Two paths, two sets of modules *(added)* | A child who grows from 6 to 11 learns the same ideas without repeating the same lessons | **Completed.** Each lesson has an Explorer module (6-8: short, few words) and a Guardian module (9-11: more detail), each with its own name, content and way of playing: tap the zones or **drag people into them**; feel the story or **spot the red flag and name the trick**; collect the STOP letters or **match moments to the steps**; fill the helping hand or **build a safety network** with one helper outside the family and the words to say. Scenario cards and Bubble Guard visitors come in separate decks | `Lessons/*.cs` (`Older`), `Core/LessonInfo.cs` (`Title`), [docs/age-paths.md](docs/age-paths.md) |
| Day and night *(added)* | Children practise being safe after dark too | **Completed.** A moon button turns the park to night: moon and stars, street lamps, a soft light on the play area. Three new cards happen after dark and bring the night themselves, such as not getting into a stranger's car when late after school. Nothing is saved | `AR/Stage3D.cs`, `Lessons/ScenarioStories.cs`, [docs/scenario-stories.md](docs/scenario-stories.md) |
| Lifelike characters for ages 9 to 11 *(added)* | Older children take the lessons more seriously with characters who look like them | **Completed for the people.** Six scanned, real-looking people are the 9 to 11 visitors and strangers. The helpers stay Keza and Ganza until girl and boy models are downloaded | `Editor/SafeTouchScenery.cs`, `Editor/SafeTouchCharacters.cs` (`BuildOlder`), `AR/ARManager.cs` (`SetAgeGroup`) |
| Cinematic 3D world *(added)* | A world that looks real holds attention and makes the situations feel true | **Completed, not yet tried on a phone.** A real sky, soft shadows, a film colour grade, a park with a house, pine trees and people, a classroom for school stories, and a camera that jolts and moves in at the key moments | `AR/Stage3D.cs`, `AR/CinematicLook.cs`, [docs/3d-mode.md](docs/3d-mode.md) |
| Optional anonymous progress sync | Totals for the evaluation | **Completed, off by default.** Only a grown-up can switch it on | `Services/CloudSyncService.cs`, `backend/src/app.js` |
| Recorded Kinyarwanda narration | Children who cannot read yet | **Partial.** The phone's own text-to-speech reads English. Kinyarwanda voices are missing on most phones | `Voice/ReadAloud.cs`, [docs/assets.md](docs/assets.md) |
| Expert content review and pilot with children | Validate the content and measure learning | **In progress.** After ethics approval, 13 parents and guardians in Kigali answered the questionnaire (13 to 16 November 2026), and two children tried the app with a parent watching. The children's pre- and post-assessment, the System Usability Scale and the expert content review are still to be done | [docs/deployment-plan.md](docs/deployment-plan.md), report Appendix E |

Paths in the Evidence column are under `Assets/SafeTouch/Scripts/` unless they start with `backend/` or `docs/`.

**Scope changes and why**

- **AR was replaced by a 3D world.**
  - Problem: finding a floor first was the slowest and least reliable step for young children. ARCore needs a textured, well-lit surface and an ARCore phone, and children waited on a grid before anything happened.
  - Now: SafeTouch is a 3D character app. Keza appears at once in her own 3D world, with no camera, which is the easiest way for young children to interact. The lessons keep their true distances (the 0.3, 0.6 and 0.9 m bubble zones), so the learning design of FR1 to FR7 is unchanged.
  - The AR code (camera mode, floor scanning, ARCore and AR Foundation) was removed, so the app no longer asks for the camera, and it runs on any Android 8.0+ phone (NFR2).
- **The Memory Quest lost its "build STOP" round,** which repeated lesson 3. It now has three rounds.
- **Parental consent and login were added.** The ethics review needs informed consent from a parent, and a record of what the parent agreed to. That required the backend.
- **Voice, games and the kids' menu were added** to give young children more reasons to come back, and a simpler way to find their way around without reading much.

## 2. Technical requirements

| Part | Version used | Notes |
|---|---|---|
| Unity Editor | **6000.0.58f1** (Unity 6 LTS) | Android Build Support with OpenJDK, Android SDK and NDK |
| Input System | 1.11.2 | Touch, pinch, Android back key |
| uGUI | 2.0.0 | Every screen is built in code (`UIFactory`) |
| Render pipeline | Built-in | Lightest option for low-end phones |
| Node.js | 20 or newer (22 LTS in CI) | The API |
| Express / MongoDB driver | 4.21 / 6.21 | API framework and database |
| MongoDB Atlas | M0 free tier | Consents and optional progress |
| Hosting | Render (free plan) | Deploys automatically from branch `audrey` |
| Email | Brevo or Resend (`MAIL_PROVIDER`; `console` prints emails in development) | Consent and login codes |

**Hardware**

- **Laptop:** Windows 10/11 or macOS 13+, 8 GB RAM (16 GB recommended), and about 25 GB free disk.
- **Phone:** Android 8.0+ on ARM64 (64-bit), with OpenGL ES 3. No ARCore or camera is needed.
  - The phone needs a microphone for the voice coach. It is optional: a NO button always works.

## 3. Install and run

### 3.1 Just try the app (no Unity needed)

1. Download the APK [from Google Drive](https://drive.google.com/file/d/12Cbt06qKZ_DRtT6pSSkuKyoJXDvrN-z4/view?usp=drive_link), or download [`releases/SafeTouch-android.zip`](https://github.com/audreym101/SafeTouch/raw/audrey/releases/SafeTouch-android.zip) (about 47 MB) from this repository and unzip it.
2. Copy the APK to an Android 8.0+ phone.
3. Open it on the phone and allow installing from this source when Android asks. Nothing else needs installing.

### 3.2 Set up the development environment

1. **Install Unity Hub** from <https://unity.com/download> and sign in with a free Unity Personal licence.
2. In Unity Hub > **Installs** > **Install Editor**, choose **6000.0.58f1** (Unity 6 LTS) and tick these modules:
   * **Android Build Support**, with **OpenJDK** and **Android SDK & NDK Tools** underneath
   * **Visual Studio Code** or **Visual Studio Community**
3. **Install Git** (<https://git-scm.com/downloads>) and, for the API, **Node.js 22 LTS** (<https://nodejs.org>).
4. **Prepare the phone:**
   * Turn on Developer options (Settings > About phone > tap *Build number* 7 times).
   * Then turn on **USB debugging**.

### 3.3 Open, build and run the Unity project

```bash
git clone https://github.com/audreym101/SafeTouch.git
cd SafeTouch
git checkout audrey
```

1. Unity Hub > **Projects** > **Add** > **Add project from disk** > choose the `SafeTouch` folder.
   * The first open imports the packages in `Packages/manifest.json`, which takes a few minutes.
   * If Unity asks to enable the new Input System backends and restart, click **Yes**.
2. Run **SafeTouch > 1. Configure Android Settings**. It sets:
   * the app id `com.alu.safetouch`
   * minimum API 26, IL2CPP ARM64, OpenGL ES 3, portrait
3. **File > Build Profiles** > **Android** > **Switch Platform**.
4. *(Recommended)* Run **SafeTouch > 4. Build Character Prefabs From Models**. It turns the FBX files in `Assets/SafeTouch/Models` into Keza, the adults and the scenery.
5. Run **SafeTouch > 2. Build SafeTouch Scene**. It creates `Assets/SafeTouch/Scenes/SafeTouch.unity` with the camera rig and every manager, and adds the scene to the build.
6. **Run it:**
   * **In the Editor:** press **Play**. Keza appears on the 3D playground, just as on a phone. For phone screen sizes, use **Window > General > Device Simulator** (a Samsung Galaxy A70 profile is in `Assets/SafeTouch/Devices`).
   * **On the phone:** connect it by USB, then **File > Build Profiles > Android > Build And Run**.
7. *(Optional)* **Lifelike characters for ages 9 to 11:** put downloaded models in `Assets/SafeTouch/Models/Ages 9-11` ("girl" and "boy" in the names for the helpers) and run **SafeTouch > 8. Make Ages 9-11 Characters From Downloaded Models**. See [docs/skin-tones.md](docs/skin-tones.md#ages-9-to-11-their-own-more-lifelike-characters).
8. *(Already done in the repository)* **The 3D world:** after changing a model in `Models/forest-house`, `Models/school-classroom` or `Models/lowpoly-people`, run **SafeTouch > 9. Build 3D World From Downloaded Models**. It rebuilds the park pieces, the classroom and the scanned people, and makes the people the 9 to 11 visitors. See [docs/3d-mode.md](docs/3d-mode.md#the-cinematic-look).

### 3.4 Run the API

```bash
cd backend
npm install
npm test          # 71 tests
npm start         # http://localhost:3000; in-memory store, emails printed to the console
```

**To use MongoDB and real email:** copy `.env.example` to `.env.local` and set these values:
- `MONGODB_URI`
- `MAIL_PROVIDER`, `MAIL_API_KEY` and `MAIL_FROM`

The live API runs on Render from branch `audrey`; [docs/mongodb.md](docs/mongodb.md) explains the setup. In Unity, set **Base Url** on the **Consent Service** and **Cloud Sync Service** components to the Render address.

## 4. How it works

![Architecture](docs/designs/system/architecture.png)

- **Unity app (C#):**
  - `GameManager` runs the flow (consent, age, menu, lessons).
  - `UIManager` shows one `UIScreen` at a time.
  - `ARManager` (the name from the class diagram) puts Keza and each lesson's people in the 3D world, which `Stage3D` builds.
  - Each lesson is a `LessonBase`.
  - Content (scenarios, terms, strings, games) is JSON in `Resources/Content`, so experts can correct the wording without touching code.
- **API (Node.js + Express):**
  - `consent.js` handles the consent and login flows.
  - `validate.js` checks every request.
  - `mailer.js` sends the emails.
  - `store.js` keeps the data in MongoDB Atlas, or in memory for tests.
- **How the two talk (frontend ↔ backend):**
  1. The parent fills in the consent form.
  2. `ConsentService` posts it as JSON, with the full terms the parent read, to `POST /api/consent`.
  3. The API validates it and creates a 6-digit code. It stores only a SHA-256 hash of the code.
  4. The API emails the code and a copy of the consent.
  5. The app sends the code to `POST /api/consent/verify`.
  - Offline, the consent waits on the phone and is sent when the API can be reached.
  - Login (`/api/consent/login`) and the email change (`/api/consent/email`) work the same way.

| Feature | Technical logic |
|---|---|
| Keza's 3D world | `Stage3D` builds the park (sky, lawn, trees, house, people walking) and places a virtual camera 4 m from Keza, looking down 14°. The lessons place people around her in metres, so the distances are true |
| Bigger / smaller | The camera moves closer or further (0.6× to 3.2×) instead of scaling Keza, so the 0.3 / 0.6 / 0.9 m bubble zones stay true distances. A swipe on the grass swings the camera around her |
| Bubble zones | The distance from Keza to each visitor on the floor plane is compared with the three zone radii (`ARManager.ZoneOf`) |
| Voice coach | 1. Microphone frames are measured for loudness. 2. A pitch is found for each frame with YIN. 3. A segmenter finds the word against the room's noise level. 4. `NoCoach` gives 0 to 3 stars. 5. Just the NO is cut from a 4-second ring and kept on the phone as a WAV; `NoJournal` keeps the first, the best and the 8 newest and deletes the rest |
| Progress | One `Progress` object is serialised to JSON in `PlayerPrefs`; lessons unlock in order |
| Language | `Localization` loads `strings_en.json` or `strings_rw.json` and falls back to English for a missing key |

## 5. Testing and results

| Strategy | Why it was chosen | How it was done | Results | What changed afterwards |
|---|---|---|---|---|
| **Unit testing** (Unity Test Framework, EditMode) | The voice analysis is maths a person cannot check by watching the screen | 62 NUnit test cases. They feed **synthetic voices** with a known answer (tones, harmonics, noise, silence, at 16 and 44.1 kHz) to `PitchDetector` (10), `UtteranceSegmenter` (9) and `NoCoach` (15), check the voice maths (4), check every Kinyarwanda string (10), and check that My NO keeps only the recordings it should (14) | **62 / 62 pass** in the Test Runner (Unity 6000.0.58f1); the first 46 also pass in 0.8 s in batch mode | A rising "no?" now gets its own tip, and every voice rule has a test that keeps it working |
| **Integration / API testing** (`node:test`) | The consent flow touches validation, storage, email and security together | 71 tests start the real Express app on a random port with an in-memory store and call it over HTTP. They cover the happy path and the error cases: wrong code, too many tries, expired code, rate limits, bad input, HTML in names, withdrawal. GitHub Actions runs them on every push (`.github/workflows/backend.yml`) | **71 / 71 pass** | Unity's `JsonUtility` sends `[]` and `""` for empty values, which the API refused; validation now accepts them, with a test. The email change sent the code to the old address; fixed, with tests |
| **Compatibility testing** (screen sizes) | Children use whatever phone or tablet the family has | **SafeTouch > 7. Render Screens On Phones And Tablets** renders every screen on 5 devices: Samsung A70 (20:9), a 16:9 phone, a 720p phone, a 4:3 tablet and a 16:10 tablet. It reports text that overflows or overlaps | **0 layout problems** on all 5 ([docs/designs/devices](docs/designs/devices)) | The renders showed the size buttons on every screen and scenery hidden in portrait; both were fixed |
| **User testing** (parents and guardians) | The people the app is for must find it useful and appropriate | A questionnaire for parents and guardians in Kigali, after ethics approval. Some answered after a demonstration, and two after their child tried the app with them | **13 responses** (13 to 16 November 2026); the seven who had seen the app rated each part (report Section 4.5.7 and Appendix E). Testing with children is still going on | The children's pre- and post-assessment results will be added to the report's Table 4.4 when the sessions are done |
| **Functional and device testing** (on a phone) | Touch, performance and the microphone only behave truly on real hardware | The APK was installed on the developer's Android phone and every lesson was played. (That earlier build also had a camera mode, since removed: see *Scope changes*) | Shown in the walkthrough video | Bugs found on the phone were fixed: the email-change code went to the old address, and a parent had to log in again after a quick trip to the mail app (there is now a 5-minute grace). Keza drifting in the camera picture is gone with the camera mode |

**Different inputs and how the system responds** (each case is covered by an automated test or shown in the video)

| Input | Response |
|---|---|
| Wrong consent or login code | "That code is not right." and the number of tries left; after 5 tries a new code is needed (HTTP 429) |
| Code older than 24 h (consent) or 10 min (login) | "This code has expired. Ask for a new code." (HTTP 410) |
| More than one login code a minute, or 10 a day | Refused until the wait is over |
| Invalid email, phone without a country code, a missing agreement | The form shows which field to fix (HTTP 400) |
| Unknown email at login | The same reply as a known one and no email, so nobody can test which emails are registered |
| No internet when consenting | The consent is kept on the phone and sent later; the child can start at once |
| Microphone refused | Keza's card explains first; if the answer is no, every lesson uses a NO button instead |
| Background noise only, or silence | No pitch is found and no NO is counted |
| A quiet or rising "no?" | One or two stars, and a tip such as "Nearly there! Just a little louder." |
| Android back key, or Back on any screen | Returns to the screen the child came from |

## 6. Performance and compatibility

**How the app is kept light for low-end phones**
- Built-in render pipeline and unlit shaders.
- Cartoons, icons, floor zones and effects are drawn in code, with no large textures.
- Music and sound effects are made in code on a background thread at start-up, so there are no audio files.
- One scene, and every screen is built once at start and then reused.
- The APK download is 54 MB; once installed, the app takes about 400 MB on the phone, most of it the 3D models and scenery.

**Software environments checked**

| Environment | Version | What was checked |
|---|---|---|
| Unity Editor on Windows 11 | 6000.0.58f1 | Compiles with no errors; EditMode tests; screen renders |
| Android | 8.0 (API 26) minimum, ARM64 | Build settings and the installed APK |
| Node.js, Windows | 24.11 | 71 API tests |
| Node.js, Ubuntu (GitHub Actions) | 22 LTS | 71 API tests on every push |
| Render and MongoDB Atlas | Free plan, M0 | Live consent, login and email-change flows |

**Measured results (Samsung Galaxy A70)**

| Measure | Result | How it was measured |
|---|---|---|
| APK download size | 54 MB (47 MB zipped) | File size of the build |
| Installed size | About 400 MB | Android Settings › Apps › SafeTouch, on the phone |
| Battery use during a full test session | 3% (about 135 mAh of 4,500 mAh) | On the phone |
| Frame rate | Mostly under 16 ms per frame (about 60 FPS), with short spikes up to about 33 ms (30 FPS) | Unity Profiler in the Editor |
| Memory (total PSS) | About 276 to 294 MB during 5 minutes of My Space Bubble | `adb shell dumpsys meminfo com.alu.safetouch` on the phone |

**To measure on another phone:** for FPS, use the Unity Profiler over USB (**Development Build** + **Autoconnect Profiler**); for memory, `adb shell dumpsys meminfo com.alu.safetouch`.

## 7. Code quality, OOP and algorithms

**Object-oriented design**

| Principle | Where |
|---|---|
| **Abstraction** | `LessonBase` (abstract `Level`, `OnBegin`; virtual `OnEnd`, `OnTap`) and `UIScreen` (abstract `Name`, `BuildContent`; virtual `OnShow`, `ShowsCamera`) state what a lesson or a screen is, not how |
| **Inheritance** | 6 lessons and games extend `LessonBase`; 24 screens extend `UIScreen` |
| **Naming** | The `AR` folder and the `AR*` class names (`ARManager`, `ARFigure`...) keep the names of the class diagram in the approved proposal. Since the scope change they hold the 3D world and its people, and no AR code |
| **Polymorphism** | `GameManager` starts any `LessonBase` the same way, and `UIManager` keeps a `List<UIScreen>` and shows any of them by name. On the backend, `MemoryStore` and `MongoStore` have the same methods and are swapped by one setting; email providers are swapped the same way |
| **Encapsulation** | `ProgressManager` is the only class that reads or writes saved progress; `ConsentService` is the only one that talks to the consent API; screen roots have `private set` |
| **Separation of concerns and modularity** | Folders by role (`AR`, `Core`, `Data`, `Lessons`, `Managers`, `Services`, `UI`, `Voice`). The voice analysis is its own assembly (`SafeTouch.Voice.Analysis.asmdef`) with no dependency on the game, so it is tested alone. Content is in JSON, not in code. Editor tools are in `Editor/` and never ship in the app |
| **Reusable components** | `UIFactory` (buttons, labels, rows, cards), `Theme` (colours, sizes, the style guide in code), `Decor` (cartoons), `Motion` (squish, bob), `ChoiceCircles` and `LetterHunt` (shared by several lessons) |

**Algorithms and custom solutions**

| Problem | Solution | Code |
|---|---|---|
| Find the pitch of a child's voice | YIN pitch detection (de Cheveigné and Kawahara, 2002): difference function, cumulative mean normalisation, absolute threshold, parabolic interpolation; 75 to 1000 Hz for children's voices | `Voice/Analysis/PitchDetector.cs` |
| Find where a spoken word starts and ends in any room | A noise floor that follows the room, with separate start and stop thresholds (hysteresis), so one phone works in a quiet bedroom and a busy classroom | `Voice/Analysis/UtteranceSegmenter.cs` |
| Judge *how* NO was said, not which word | Three checks (loud against the room, steady or falling pitch, 1 to 2 syllables), a star each, and one tip for the weakest | `Voice/Analysis/NoCoach.cs` |
| A living 3D world on low-end phones | Scenery from a few shared models, people who walk the paths far behind the lesson, at most three pixel lights at night, and a film grade in one pass | `AR/Stage3D.cs`, `AR/CinematicLook.cs` |
| Make Keza bigger without breaking the lesson distances | Move the camera closer or further instead of scaling her | `ARManager.ChangeSize`, `Stage3D.Zoom` |
| Music and sounds with no audio files | Additive synthesis of marimba, chords, beat and shaker into one seamless loop, on a background thread | `Managers/AudioManager.cs` |
| An app icon with no image files | Signed distance fields for the shield, hand and heart, with 4 × 4 supersampling for smooth edges | `Editor/SafeTouchAppIcon.cs` |
| One layout for every screen shape | Scale factor chosen from the 1080 × 1920 design, plus safe-area padding | `UI/ResponsiveCanvas.cs` |
| Safe one-time codes | `crypto.randomInt`, only a SHA-256 hash is stored, `timingSafeEqual` comparison, 5 tries per code, expiry and rate limits | `backend/src/consent.js` |

**Conventions**
- C# follows .NET naming: PascalCase for types and members, camelCase for fields, and one class per file named after it. Every class has a `<summary>` saying what it is for.
- JavaScript uses CommonJS modules, one concern per file.
- Feature notes are in [docs/](docs).
- Commits are small, with messages that say what changed for the user.

## 8. Repository structure

```
SafeTouch/
├── Assets/SafeTouch/
│   ├── Scripts/
│   │   ├── Core/        GameManager (app flow), AppSession, Localization, LessonInfo
│   │   ├── AR/          The 3D world (names from the class diagram): ARManager (characters, size), Stage3D (the park),
│   │   │                ARTouch, ARFx, ARCharacter, ARFigure, BodyMap, SkinToneApplier, WalkCycle, CinematicLook
│   │   ├── Lessons/     LessonBase + 4 lessons + ReviewLesson (Memory Quest) + BubbleGuardGame,
│   │   │                ChoiceCircles, LetterHunt
│   │   ├── Managers/    ProgressManager, ScenarioManager, AudioManager
│   │   ├── Services/    ConsentService, CloudSyncService, ApiAddress
│   │   ├── Data/        Progress, Scenario, TrustedAdult, Badge, SkinTone, ConsentRecord, ContentLibrary
│   │   ├── UI/          UIManager, UIScreen, UIFactory, Theme, Decor, Motion, TextSize, SizeButtons,
│   │   │                ResponsiveCanvas, VoicePanel, NoClipRow; Screens/ (24 screens)
│   │   └── Voice/       MicrophoneInput, VoiceCoach, NoRecorder, ReadAloud;
│   │                    Analysis/ (own assembly): PitchDetector, FrameAnalyzer, UtteranceSegmenter, NoCoach,
│   │                    SampleRing, Wav, NoJournal
│   ├── Editor/          SafeTouch menu: project setup, scene builder, character prefabs, screen renders, app icon
│   ├── Tests/EditMode/  Unity unit tests (voice analysis, localisation)
│   ├── Resources/       Content/ (JSON lessons, terms, strings in EN and RW), Fonts/
│   ├── Models/          FBX models (Keza, adults, scenery)
│   ├── Shaders/         Skin Tone shader
│   └── Icons/           App icon layers
├── backend/
│   ├── src/             app, consent, validate, mailer, sms, store, server
│   └── test/            71 API tests
├── docs/                Feature notes, designs, device renders, prototype, deployment plan
├── Packages/            Unity package list
├── ProjectSettings/     Unity project settings
└── .github/workflows/   API tests on every push
```

## 9. Designs

**Figma:** the Figma prototype is built from [`docs/designs/figma`](docs/designs/figma/README.md): 31 editable screens, 75 wired taps, colour and text styles, the navigation map and the placement plan. A one-click plugin builds it in the Figma desktop app.

The browser version ([`docs/prototype/index.html`](docs/prototype/index.html)) shows every screen, the interaction flow, where objects are placed around Keza, and the style guide. The screenshots below come from it and show the **design stage, when the app was planned as AR**: the "Find the floor" step and the camera views were replaced by the 3D world (see *Scope changes*), and the Memory Quest's "Build STOP" round was later taken out. **The screens of the current app**, rendered from Unity on five devices, are in [docs/designs/devices](docs/designs/devices) (for example the [Samsung A70](docs/designs/devices/samsung-a70.png)).

### Interaction flow

| | | | |
|---|---|---|---|
| ![Splash](docs/designs/screens/01-splash.png) | ![Age group](docs/designs/screens/02-age-group.png) | ![Lesson map](docs/designs/screens/03-lesson-map.png) | ![Find the floor](docs/designs/screens/04-find-the-floor.png) |
| Splash and language | Age group only | Lesson map (hub) | Find the floor (FR1, replaced by the 3D world) |
| ![Bubble zones](docs/designs/screens/05-bubble-zones.png) | ![Stranger](docs/designs/screens/07-bubble-stranger.png) | ![Correct](docs/designs/screens/08-feedback-correct.png) | ![Complete](docs/designs/screens/09-lesson-complete.png) |
| Bubble zones (FR3) | Someone new comes close | Feedback | Lesson complete |
| ![Scenario](docs/designs/screens/10-scenario-card.png) | ![Try again](docs/designs/screens/11-scenario-try-again.png) | ![STOP](docs/designs/screens/12-stop-say-no.png) | ![Protect](docs/designs/screens/13-stop-protect.png) |
| Scenario card (FR4) | Gentle correction (FR5) | STOP: Say no (FR6) | STOP: Protect yourself |
| ![Pick adults](docs/designs/screens/14-pick-trusted-adults.png) | ![Adults around Keza](docs/designs/screens/15-trusted-adults-ar.png) | ![Badges](docs/designs/screens/16-badges.png) | ![Gate](docs/designs/screens/17-grown-up-check.png) |
| Pick trusted adults (FR7) | Helping hand around Keza | Badges (FR8) | Grown-up check |
| ![Talk](docs/designs/screens/18-parent-talk.png) | ![Help](docs/designs/screens/19-parent-get-help.png) | ![Settings](docs/designs/screens/20-parent-settings.png) | ![Zone info](docs/designs/screens/06-bubble-zone-info.png) |
| Parent guides (FR9) | Rwandan helplines | Language, sync, reset | Zone explanation |

**Ages 9 to 11, move buttons and the Memory Quest**

| | | | |
|---|---|---|---|
| ![Move buttons](docs/designs/screens/07-bubble-stranger.png) | ![Online](docs/designs/screens/21-bubble-online-9-11.png) | ![Keep telling](docs/designs/screens/22-stop-keep-telling-9-11.png) | ![Match](docs/designs/screens/23-memory-match.png) |
| Move buttons and zone label | My bubble online (9 to 11) | Keep telling (9 to 11) | Memory Quest: match the pairs |
| ![A match](docs/designs/screens/24-memory-a-match.png) | ![Build STOP](docs/designs/screens/25-build-stop.png) | ![Blocks](docs/designs/screens/26-stop-blocks-flying.png) | ![Helpers](docs/designs/screens/27-helping-hand.png) |
| A match and its reminder | Build STOP (round since removed) | Letters fly above Keza | Helpers come back |
| ![Pick a place](docs/designs/screens/28-pick-a-place.png) | ![Chase](docs/designs/screens/29-safe-places-chase.png) | ![Stars](docs/designs/screens/30-chase-stars.png) | ![Certificate](docs/designs/screens/31-certificate.png) |
| Pick home, school or playground | Timed chase | Time and stars | I remember! certificate |

### Navigation map

![Navigation map](docs/designs/navigation-map.png)

### Virtual object placement

Where people and props stand around Keza, in metres. Drawn for the AR plan; the 3D world uses the same distances.

| Top view | Side view |
|---|---|
| ![Top view](docs/designs/ar-placement-top.png) | ![Side view](docs/designs/ar-placement-side.png) |

### Style guide

![Style guide](docs/designs/style-guide.png)

### System design (from the proposal)

| Architecture | Class diagram |
|---|---|
| ![Architecture](docs/designs/system/architecture.png) | ![Class diagram](docs/designs/system/class-diagram.png) |
| **Data model (ERD)** | **Use cases** |
| ![ERD](docs/designs/system/ERD.png) | ![Use cases](docs/designs/system/use-cases.png) |

8-week timeline: [docs/designs/system/timeline.png](docs/designs/system/timeline.png)


## 10. Assets, hardware and deployment

- **Assets** ([docs/assets.md](docs/assets.md)), with the source, licence and reason for each:
  - Keza and the adults: Mixamo / Quaternius CC0 models.
  - Fonts: Andika and Sniglet (SIL Open Font License, in [docs/fonts](docs/fonts)).
  - Generated in code: the music, sound effects, cartoons, floor zones and app icon.
  - Content: JSON, ready for expert review.
- **Hardware** ([docs/hardware.md](docs/hardware.md)):
  - The touch screen drives every choice: tap, drag, twist and pinch in the 3D world.
  - The microphone is opened only while Keza listens for the child's NO.
  - The laptop runs the whole flow in the Unity Editor.
- **Deployment** ([docs/deployment-plan.md](docs/deployment-plan.md)):
  - **App:** a signed APK is installed by hand for the evaluation sessions in Kigali; Google Play internal testing comes after the capstone, under the Families policy.
  - **API:** deployed automatically from branch `audrey` to Render, with MongoDB Atlas ([docs/mongodb.md](docs/mongodb.md)).

## 11. Privacy and child safety

- **What the app keeps about the child:** an age band, an optional first name or nickname for the guide, the roles the child picks (never names of people), and how strong their spoken NOs were, with recordings of a few of them (just the word). Everything stays on the phone. No photo or location is kept, and nothing else the child says.
- **What the parent gives:** name, phone, email and country, with their agreement, only to verify the consent (Law N° 058/2021, Article 9). These are kept apart from the child's progress and deleted when the consent is withdrawn ([docs/consent.md](docs/consent.md)).
- **The microphone** opens only while Keza listens for a NO, after a card that explains why and what is kept, and Android's own question. Loudness, pitch and length are measured. Only the spoken NO itself is kept: the first, the best and the 8 newest, in the app's private storage on the phone, so the child and parent can hear it grow. It is never sent, and no speech recognition runs. Parents can switch recording off or delete the recordings (consent terms 1.6, [docs/voice-coach.md](docs/voice-coach.md#privacy-nfr1-law-n-0582021)).
- **The camera** is never used: Keza lives in her own 3D world, so the app does not ask for camera permission.
- **Anonymous sync** is off by default, and only a grown-up can switch it on. Switching it off deletes the server copy.
- **The content:** scenario wording is non-graphic, and every answer ends by pointing the child to a trusted adult. All content is reviewed by child-protection experts before any child uses the app.
- **What it is not:** SafeTouch is an educational tool. It does not diagnose, investigate or replace child-protection services.

## 12. Panel feedback and what changed

The defence panel's feedback, and where each point stands in the code and the report. The full explanation is in Appendix A of the final report.

| Panel feedback | What was done | Status |
|---|---|---|
| Replace news sources and 2005 references with recent peer-reviewed research | The report's problem statement and literature review now use recent peer-reviewed studies and national surveys | **Done** (report) |
| Show how SafeTouch builds on modern child-safety tools and the Rwandan context | A new report section (2.6.2) shows what SafeTouch takes from current tools (Safe City, the Chinese Doll programme, a Tanzanian game, behavioural skills training) and lists the Rwandan content: Kinyarwanda, Keza and Ganza, IZU volunteers among the trusted adults, greeting an elder politely, a nurse at the health centre, and Rwandan helplines | **Done** (report) |
| Make each objective SMART | Each objective is now one goal with its own measurable target | **Done** (report) |
| Add an audio or chat feature for deeper explanations and follow-up questions | Read-aloud already reads every card, and 9 to 11 year olds get *Think deeper*. An "Ask Keza" helper that explains each answer and offers follow-up questions is designed (report Recommendation 7) | **Planned**, not yet in the app |
| Scale the maths security check with age | The grown-up check is a sum written in words (`UI/Screens/ParentGateScreen.cs`). A harder question for the Guardian module (9 to 11), with a new question after every wrong answer, is designed (report Recommendation 6) | **Planned**, not yet in the app |
| Present pre- and post-intervention data | The pre- and post-assessment sheet is ready (report Appendix C.1), and 13 parent responses are reported. The children's sessions are still going on, so Table 4.4 shows what exists so far and no numbers were estimated | **In progress** |
| Start every major topic on a new page | Every chapter, the references and each appendix start on a new page | **Done** (report) |

---

*Capstone project, African Leadership University. Supervisor: Tunde Isiaq Gbadamosi.*
