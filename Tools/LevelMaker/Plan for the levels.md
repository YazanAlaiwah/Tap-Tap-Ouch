# Plan for the levels

The game has 200 levels. The app that went to the friends (tag `v0.9.0`) has only 50, with the boss at 50, so that they can try every mode quickly.

## Waves of ten

| Level of the wave | How hard |
|---|---|
| 1-3 | Easy, often with something new |
| 4-7 | Medium, slowly harder |
| 8-9 | Hard |
| 10 | Short, easy or a joke |

After a hard level something easy comes, so it never feels hopeless.

Twenty bots decide how hard a level is (`Players.cs`). Everyone gets five tries, like a real player who soon gets bored. So many of them should win (`Wanted` in `Program.cs`):

| Level | At the start of the game | At the end |
|---|---|---|
| 1-10 of the game | 18 to 20 | |
| 1-3 of a wave | 19, 18, 17 | 18, 17, 17 |
| 4-7 of a wave | 14, 12, 11, 9 | 12, 10, 9, 7 |
| 8 and 9 of a wave | 5 and 4 | 3 and 2 |
| 10 of a wave | 19 | 19 |
| A level with something new | 17 | 17 |
| Bosses | 3 (level 100) | 2 (level 200) |

16 and more is easy, 6 to 15 is medium, less is hard. A level is only hard, never unfair: the robot in `Solver.cs`, who knows the way, still wins it often enough with a shaky hand (`FairHard`).

In the newest levels 91 are easy, 82 medium and 27 hard. The table is in `PLAYERS.md`.

The first 200 levels were chosen by the robot alone, and they were much too easy: for the bots 182 were easy, 17 medium and only one hard. The robot plays one fixed plan, but real players change their plan on the way.

What makes a level harder: more blue dots and more waiting spikes. More speed alone changes little. Two blue dots at once are always easy, because there is nearly always a way out.

## Something new

| Levels | New |
|---|---|
| 1-20 | Waiting spikes 4, fast road 5, gold 7, three spikes 8, two fast roads 9, flip 11, two dots 13, bomb 15, crawling spike 17 |
| 21-100 | Running dots 21, clouds 31, slow and fast 41, hurry 51, turn around 61. Then everything mixed in pairs |
| 101-160 | Turning screen 101, fading spikes 111, a very long fast road 121, two crawling spikes 131, long levels 141, a bomb after every second dot 151 |
| 161-200 | The best mixes |
| 100, 200 | Bosses. Each gives a ball that nothing else gives |

Jokes: 10, 20, 30, 40, 60, 70, 90, 130, 140, 180.

The look changes every ten levels: 1-80 by day, 81-160 the same worlds at night, 161-200 day again.

## The daily level

Seventy levels, ten whole weeks, and then they start again. Everybody gets the same one on the same day (`DailyPlan` in `Program.cs`). Monday is easy and Sunday is hard: about 15, 14, 12, 11, 10, 7 and 4 of the 20 bots win from Monday to Sunday.

- The first day is January 1, 2027, a Friday. That never changes, or two friends could get different levels on the same day.
- New weeks only go at the end. `daily 71 72 73 74 75 76 77` makes one and keeps the others.

## Rules for the mixes

- Never more than three levels in a row with the same mix.
- Clouds never come together with a fast road, fading spikes, hurry or crawling spikes. Hurry never comes with fading spikes. That would be unfair.
- When the levels change, `Version` in `Program.cs` goes up. Players then start again at level 1, because old stars don't fit the new levels.
- If a mix leaves no fair way to win, the level maker takes one thing away and says so. In the last run that happened with the levels 69, 79 and 167.

How the special modes stay fair:

- Flip: every blue dot moves all spikes to the other side. They are pale and can't hurt for half a second.
- Bomb: whoever doesn't take it in time gets two more spikes, never close to the player. It is at least 42 degrees away from every blue dot.
- Crawling spike: one or two of the waiting spikes crawl, at most a quarter as fast as the ball. They turn back 35 degrees before every other spike on both sides of the line, and 30 degrees before everything to collect.
- Hurry: the fuse burns 1.3 to 1.5 times as long as the robot needs, and longer in the first hurry levels.
- Long levels: 12 to 14 dots, but only your last five spikes stay.

## Ideas that wait for later

- Prank levels that surprise the player but never cost a run: a shy dot that jumps away, a fake win, a fake spike that falls over, a wrong number.
- Two doors, only 5 taps, mud that slows the player down, a ring that shrinks.

Not wanted: a wall, big spikes, shields.
