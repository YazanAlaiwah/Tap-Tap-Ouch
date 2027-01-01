<img src="Assets/MyFault/Art/Icon.png" width="120" alt="The app icon: a ball with a face, poked by a spike">

# Tap Tap Ouch

A small one-tap game for phones, made with Unity. (The project folder still has the old name, MyFault.)

A ball runs round a ring by itself. Tap, and it jumps to the other side of the line, but it leaves a spike where it was. Collect all the blue dots to win. Touch a spike and you lose, and it was probably your own spike.

## What the game has

- **200 levels** in waves of ten: each wave starts easy, gets hard at the end and finishes with something short or silly. Bosses wait at 100 and 200. A level is a few seconds long and starts again at once after losing.
- **Endless mode** that brings something new every few dots.
- **A star in every level** for winning with few taps.
- **12 balls:** ten for stars, and one from each boss.
- **A present every day:** a ball you don't have yet, to play with until midnight.
- **New things on the way:** fast roads, gold dots, flipping spikes, two dots at once, bombs, a crawling spike, running dots, clouds, slow and fast, hurry, turning back, a turning screen, fading spikes, two crawling spikes, and long levels where only your last five spikes stay.
- **8 looks** that change every ten levels and come back at night, and one more for the bosses.
- **10 languages:** English, Spanish, Portuguese, Hindi, Indonesian, Russian, Arabic, Turkish, French and German. The game starts in the language of the phone.
- Works without internet. No ads, no accounts, and it collects nothing about the player.

## Play it on the computer

1. Install **Unity 6000.7.0f1** with Unity Hub. Add **Android Build Support** if you want to make the phone app.
2. Open this folder in Unity Hub.
3. Open the scene `Assets/MyFault/Scenes/Game.unity`.
4. Choose a portrait size in the Game window, for example 1080 x 2160, and press Play.

Click or press the space bar to tap. Escape is the back button of the phone.

## Make the phone app

In Unity: **File > Build Profiles > Android > Build**. It makes an APK file that you can copy to an Android phone (Android 8 or newer).

The app is signed with Unity's test key. That is fine for friends, but not for Google Play.

## Where things are

| Folder | What is inside |
|---|---|
| `Assets/MyFault/Scripts/Core` | The rules. No Unity in here, so the level maker and the tests use the same rules as the game. |
| `Assets/MyFault/Scripts/Game` | Everything you see and hear: the ring, menus, sounds, languages, saving. |
| `Assets/MyFault/Resources/levels.json` | The levels. Made by the level maker, so don't change it by hand. |
| `Assets/MyFault/Resources/texts.json` | Every text in all languages. |
| `Assets/MyFault/Art`, `Sounds`, `Fonts` | Pictures, sounds and fonts. `Balls.asset` and `Looks.asset` are the lists of balls and looks. |
| `Assets/MyFault/Tests` | Tests for the rules, the levels, the looks and the texts. |
| `Tools/LevelMaker` | Makes the levels and plays them with a robot. |
| `Tools/MusicMaker` | Makes the music. |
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
- To make the daily levels again: `dotnet run -c Release --project Tools/LevelMaker . daily`. After the game is out, only add new weeks at the end: `. daily 71` keeps the first 70.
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
- [ ] Choose the final app id. It can never change after the first upload to Google Play.
- [ ] Put a real name in "Company Name" in the Player Settings.
- [ ] Make an own signing key and keep a copy in a safe place.
- [ ] Let people who speak the languages check the texts, and look at Hindi and Arabic on a real phone.
- [ ] Check that nobody else owns the name.

## Who made what

- Sounds: [Kenney](https://www.kenney.nl), free to use (CC0). The list is in `Assets/MyFault/Sounds`.
- Fonts: Anton, Fira Sans, Khand and Lalezar, all under the SIL Open Font License. The licences are next to the fonts.
- Music, pictures, levels and code were made for this game, with a lot of help from AI.
