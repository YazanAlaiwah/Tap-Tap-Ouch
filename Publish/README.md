# Publishing Tap Tap Ouch

One repo, one Unity project and one branch (`main`) for every place where the game is published. The levels, the looks and the rules are the same everywhere. Only a few small things are different for each place, and they have a fixed home:

| What | Where |
|---|---|
| How the game behaves there: vibration, closing, sharing, later ads | `Assets/TapTapOuch/Scripts/Game/Sites`, one small file for each place |
| How it is built | `Assets/Settings/Build Profiles`, one profile for each web site |
| The button that builds it | the menu **Tap Tap Ouch** in Unity (`SiteBuilds.cs`) |
| The page: text, tags, answers to the questions of the site | this folder, one page for each place |
| The finished files | `Builds`, not saved in git |

Why not one repo for each site? Every fix and every new level would have to be copied by hand, and soon every site would have another game.

## What is where

| Place | Page | Version there | Status |
|---|---|---|---|
| itch.io | [itch.io.md](itch.io.md) | none yet | Ready to upload |
| Google Play | none yet | none yet | Needs a signing key, 12 testers for 14 days, and the list "Before the game goes public" in the main README |
| CrazyGames | none yet | none yet | Needs their SDK. Ads only count from their Full Launch on |

Fill in the version after every upload.

## A new version

1. Work on a branch, run the tests, and put it into `main`.
2. Make the version number higher in the Player Settings.
3. Build for every place where the new version should go.
4. Upload, fill in the table above, and mark the commit: `git tag v0.10.0`

## A new web site

1. Add a file next to `ItchSite.cs`, for example `CrazyGamesSite : WebSite`. It only says what is different there.
2. Copy the build profile `itch.io`, give it the name of the site, and add a scripting define such as `SITE_CRAZYGAMES`.
3. Choose the new class with that define in `Site.cs`.
4. Add a menu entry in `SiteBuilds.cs`.
5. If the site has an SDK, put it into a folder with its own assembly definition that only compiles with that define. Then no other version carries it along.
6. Add a page for it in this folder and a row to the table.

## Two working folders

Changing Unity between Android and web takes long. So it helps to have the same repo in two folders, one that stays on Android and one that stays on web:

```
git worktree add ../Tap-Tap-Ouch-web
```

## What to say about AI

Say it wherever a site asks, and always the truth. This text fits everywhere:

> Made with the help of generative AI: the code, the pictures, the music and the texts were made with Claude, an AI by Anthropic. The sound effects are by Kenney (CC0), and the fonts are open source. The game itself has no AI in it. It is not connected with or endorsed by Anthropic.

- Only the name in a normal sentence. Anthropic doesn't allow its names or logos without permission, or anything that sounds like a partnership ([trademark guidelines](https://www.anthropic.com/legal/trademark-guidelines)). So no logo, no badge, and not in the name of the game. For more than that, ask marketing@anthropic.com.
- The levels were made by our own level maker. That is a normal algorithm and not generative AI.

| Place | What they want (looked up on January 1, 2027) |
|---|---|
| itch.io | The question "Generative AI disclosure" on the edit page. It is only a must for asset packs, but they ask everybody to answer. Yes, with all four: Graphics, Sound, Text & Dialog, Code |
| Google Play | Nothing for a game that was only made with AI. Their AI rules are for apps that make things with AI for the player |
| CrazyGames | Nothing found in their requirements |
| Y8, GameDistribution, Kongregate | They want to know it. Look at the upload form again, because their help pages could not be read |
