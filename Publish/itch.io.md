# The page on itch.io

Build it with **Tap Tap Ouch > Build for itch.io** and upload the ZIP from `Builds`.

| Field | What to fill in |
|---|---|
| Title | Tap Tap Ouch |
| Short description | One tap. One spike. And it was your own. |
| Kind of project | HTML |
| Pricing | No payments |
| Upload | The ZIP, with "This file will be played in the browser" |
| Embed options | Embed in page, 960 x 600, "Mobile friendly" with any orientation, "Fullscreen button" on |
| Genre | Action |
| Tags | one-button, casual, arcade, difficult, minimalist, 2d, singleplayer, funny |
| Generative AI disclosure | Yes: Graphics, Sound, Text & Dialog, Code |
| Languages | English, Spanish, Portuguese, Hindi, Indonesian, Russian, Arabic, Turkish, French, German |
| Inputs | Mouse, Keyboard, Touchscreen |

## Description

> A little ball runs round a ring. Tap, and it jumps to the other side of the line. But every tap leaves a spike behind, and sooner or later you come round again.
>
> Collect all the blue dots and don't hit your own spikes. That's it. It sounds easy.
>
> - 200 levels, a few seconds each, with two bosses
> - A daily level that is the same for everybody, to compare with friends
> - Endless mode
> - 12 balls to unlock
> - 10 languages
>
> **How to play:** click, tap or press the space bar.
>
> Made with the help of generative AI: the code, the pictures, the music and the texts were made with Claude, an AI by Anthropic. The sound effects are by Kenney (CC0), and the fonts are open source. The game itself has no AI in it. It is not connected with or endorsed by Anthropic.

## After the first upload

Put the address of the page into `Link` in `Assets/TapTapOuch/Scripts/Game/Sites/ItchSite.cs`. Then it goes at the end of every shared score in the next version:

```csharp
public override string Link => "https://your-name.itch.io/tap-tap-ouch";
```
