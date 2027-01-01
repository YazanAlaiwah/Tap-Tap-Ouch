<img src="Assets/TapTapOuch/Art/Icon.png" width="120" alt="The app icon: a ball with a face, poked by a spike">

# Tap Tap Ouch

A small one-tap game for phones, made with Unity.

A ball runs round a ring by itself. Tap, and it jumps to the other side of the line, but it leaves a spike where it was. Collect all the blue dots to win. Touch a spike and you lose, and it was probably your own spike.

## What the game has

- **200 levels** in waves of ten: each wave starts easy, gets hard at the end and finishes with something short or silly. Bosses wait at 100 and 200. A level is a few seconds long and starts again at once after losing.
- **Endless mode** that brings something new every few dots.
- **A star in every level** for winning with few taps. Old levels stay open, so a missing star can still be won.
- **A daily level** that is the same for everybody. The score is how often you say ouch before you win, and a button shares it with friends.
- **12 balls:** ten for stars, and one from each boss.
- **A present every day:** a ball you don't have yet, to play with until midnight.
- **New things on the way:** fast roads, gold dots, flipping spikes, two dots at once, bombs, a crawling spike, running dots, clouds, slow and fast, hurry, turning back, a turning screen, fading spikes, two crawling spikes, and long levels where only your last five spikes stay.
- **8 looks** that change every ten levels and come back at night, and one more for the bosses.
- **10 languages:** English, Spanish, Portuguese, Hindi, Indonesian, Russian, Arabic, Turkish, French and German. The game starts in the language of the phone.
- Works without internet. No ads, no accounts, and it collects nothing about the player.

## Play it on the computer

1. Install **Unity 6000.7.0f1** with Unity Hub. Add **Android Build Support** if you want to make the phone app.
2. Open this folder in Unity Hub.
3. Open the scene `Assets/TapTapOuch/Scenes/Game.unity`.
4. Choose a portrait size in the Game window, for example 1080 x 2160, and press Play.

Click or press the space bar to tap. On the main screen the space bar presses Play. Escape is the back button of the phone.

## Make the phone app

In Unity: **File > Build Profiles > Android > Build**. It makes an APK file that you can copy to an Android phone (Android 8 or newer).

The app is signed with Unity's test key. That is fine for friends, but not for Google Play.

## Make the web version

There is one project for the phone and for all web sites. How that works, how to add a site, and the texts for the pages are in [Publish](Publish/README.md). For now there is only itch.io.

1. Install **Web Build Support** for this Unity version with Unity Hub.
2. In Unity: **Tap Tap Ouch > Build for itch.io**. The first time takes about 20 minutes. It makes the folder `Builds/itch` and a ZIP to upload next to it.
3. To try it here, run `node Tools/WebTest/server.js` in the project folder and open http://localhost:8123. A browser can't start the game straight from the folder.
4. Afterwards choose Android again in **File > Build Profiles**.

The web version has no vibration, no level chooser for testing and no way to close the game. In a wide window the ring is much bigger and the buttons move to its sides (`WidePlace` in the scene, `ScreenFit.cs`).

When the game has a page, put its address into `Link` in the file of the site. Then it goes at the end of every shared score.

## Where things are

| Folder | What is inside |
|---|---|
| `Assets/TapTapOuch/Scripts/Core` | The rules. No Unity in here, so the level maker and the tests use the same rules as the game. |
| `Assets/TapTapOuch/Scripts/Game` | Everything you see and hear: the ring, menus, sounds, languages, saving. |
| `Assets/TapTapOuch/Resources/levels.json` | The levels. Made by the level maker, so don't change it by hand. |
| `Assets/TapTapOuch/Resources/daily.json` | The daily levels. Made by the level maker too. |
| `Assets/TapTapOuch/Resources/texts.json` | Every text in all languages. |
| `Assets/TapTapOuch/Art`, `Sounds`, `Fonts` | Pictures, sounds and fonts. `Balls.asset` and `Looks.asset` are the lists of balls and looks. |
| `Assets/TapTapOuch/Plugins/WebGL` | A little JavaScript: sharing and copying the score in a browser. |
| `Assets/WebGLTemplates/TapTapOuch` | The web page around the game, with the loading bar. |
| `Assets/TapTapOuch/Tests` | Tests for the rules, the levels, the looks and the texts. |
| `Publish` | How one project goes to many sites, which version is where, and the texts for their pages. |
| `Tools/LevelMaker` | Makes the levels and plays them with a robot. |
| `Tools/MusicMaker` | Makes the music. |
| `Tools/WebTest` | A small server to try the web version on this computer. |
| `Builds` | The finished apps. Not saved in git. |

## Make the levels again

You need the .NET SDK. Run this in the project folder:

```
dotnet run -c Release --project Tools/LevelMaker
```

It takes some hours on a fast computer, so start it and do something else. For every level it tries many ideas, lets a robot and twenty bots play them, and keeps the one that is as hard as we want. It writes `levels.json`, the robot's answers for the tests, and a table of all levels in `Tools/LevelMaker/LEVELS.md`.

- What each level has in it and how hard it should be is at the top of `Tools/LevelMaker/Program.cs`.
- To only look at levels 21 to 40 without saving: `dotnet run -c Release --project Tools/LevelMaker . 21 40`
- To make only levels 21 and 40 again and keep all others: `dotnet run -c Release --project Tools/LevelMaker . remake 21 40`
- To make the daily levels again: `dotnet run -c Release --project Tools/LevelMaker . daily`. After the game is out, only add new weeks at the end: `. daily 71 72 73 74 75 76 77` makes only these days.
- When levels change, make `Version` in `Program.cs` one higher. Players then start again at level 1.

## Test how hard the levels are

Twenty different bots, from beginners to really good players, get five tries at every level:

```
dotnet run -c Release --project Tools/LevelMaker . players
```

It takes about 15 minutes and writes the table `Tools/LevelMaker/PLAYERS.md`. Two numbers at the end test only those levels: `. players 21 40`. If 16 or more of the 20 win, a level is easy, from 6 it is medium, and below that it is hard.

The bots see only what is on the screen, react late, tap a bit too early or too late, and learn from their tries. They are still only bots, so let real people play too.

## Run the tests

In Unity: **Window > General > Test Runner > EditMode > Run All**.

The tests also play every level with the robot's answers, so they show if a change in the rules breaks a level.

## Add a text

Use `Words.Get("The English text")` in the code and add a row with all 10 languages to `texts.json`. A test fails if a text is missing or not used any more.

## Before the game goes public

- [ ] Take out the level chooser in the settings. It is only for testing (`TestLevels.cs`).
- [ ] Check the app id, `com.taptapouch.game`. It can never change after the first upload to Google Play.
- [ ] Put a real name in "Company Name" in the Player Settings.
- [ ] Make an own signing key and keep a copy in a safe place.
- [ ] Let people who speak the languages check the texts, and look at Hindi and Arabic on a real phone.
- [ ] Check that nobody else owns the name.

## Who made what

- Sounds: [Kenney](https://www.kenney.nl), free to use (CC0). The list is in `Assets/TapTapOuch/Sounds`.
- Fonts: Anton, Fira Sans, Khand and Lalezar, all under the SIL Open Font License. The licences are next to the fonts.
- Code, pictures, music and texts were made for this game with the help of generative AI: Claude, by Anthropic. The levels come from the level maker in this repo, which is a normal algorithm. The game itself has no AI in it, and it is not connected with or endorsed by Anthropic.
