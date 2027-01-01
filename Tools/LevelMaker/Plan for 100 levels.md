# Plan for 100 levels and more (for later)

The game has 50 levels for now, so that friends can try every mode quickly:

| Levels | What they are |
|---|---|
| 1-5 | Easy |
| 6-10 | Medium, still without modes. 8 is a joke level |
| 11-40 | Something new every two or three levels: fast road 11, gold 13, flip 15, shield dot 16, two dots 17, bomb 19, running dots 21, clouds 23, slow and fast 26, hurry 28, turn around 30, turning screen 32, fading spikes 35, a very long fast road 38. 27 is a joke level |
| 41-49 | Everything mixed. 49 has a shield dot, right before the boss |
| 50 | The boss |

When the game grows to 100 levels, and later to 1000:

- One boss every 100 levels: 100, 200, 300 and so on. The boss at 50 is only for the version with 50 levels.
- A joke level about every 20 levels. Ideas: "Remember level 1?", "Do nothing. Again.", "Do nothing. Last time. Promise."
- A shield dot at least every 9 levels, and one right before a boss.
- Never more than three levels in a row with the same mix.
- When the levels change, `Version` in `Program.cs` goes up. Players then start again at level 1, because old stars don't fit the new levels.

Clouds never come together with a fast road or fading spikes, and hurry never with clouds or fading spikes: that would be unfair.

How the three newest modes stay fair:

- Flip: every blue dot moves all spikes to the other side. They are pale and can't hurt for half a second.
- Bomb: whoever doesn't take it in time gets two more spikes, never close to the player. It is at least 42 degrees away from every blue dot.
- Hurry: the fuse burns 1.3 to 1.5 times as long as the robot needs, and 1.7 times in the first hurry level. A shield brings 40 % of the time back.

Ideas that wait for later:

- Prank levels that surprise the player but never cost a run: a shy dot that jumps away, a fake win, a fake spike that falls over, a wrong number.
- A crawling spike, two doors, only 5 taps, mud that slows the player down, a ring that shrinks.
- A daily level, and sharing a fail with a friend.
- An ad for one more shield. `Progress.AddShield` is ready for it, and the place is where the "Use shield" button is.

Not wanted: a wall, big spikes.
