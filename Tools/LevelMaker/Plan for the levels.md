# Plan for the levels

There are two versions:

- **50 levels** (branch `claude/new-look`, app 0.8.0 and 0.9.0): short, so that friends can try every mode quickly. The boss is level 50.
- **200 levels** (branch `claude/200-levels`): for everybody else. This page is about this one.

## Waves of ten

| Level of the wave | How hard |
|---|---|
| 1-2 | Easy, often with something new |
| 3-7 | Slowly harder |
| 8-9 | Really hard |
| 10 | Short, easy or a joke |

After a hard level something easy comes, so it never feels hopeless. How often a normal player should win is in `Wanted` in `Program.cs`:

| Levels | Tries to win |
|---|---|
| 1-20 | 1-2 |
| 21-100 | 2-4 |
| 101-200 | 3-6 |
| The hard ones of each wave | 6-8 |
| Bosses | about 10 |

**What the 20 bots say (`PLAYERS.md`):** the levels are much easier than this plan. 182 are easy, 17 are medium and only one is hard, and even the last boss is easy. The robot in `Solver.cs` plays one fixed plan with a shaky hand, but real players change their plan on the way. So its "win chance" makes a level look harder than it is. The next levels should be chosen with the bots.

What makes a level harder for the bots: more blue dots and more waiting spikes. More speed alone changes little.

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

## Rules for the mixes

- Never more than three levels in a row with the same mix.
- Clouds never come together with a fast road, fading spikes, hurry or crawling spikes. Hurry never comes with fading spikes. That would be unfair.
- When the levels change, `Version` in `Program.cs` goes up. Players then start again at level 1, because old stars don't fit the new levels.
- If a mix leaves no fair way to win, the level maker takes one thing away and says so. That did not happen in the last run.

How the special modes stay fair:

- Flip: every blue dot moves all spikes to the other side. They are pale and can't hurt for half a second.
- Bomb: whoever doesn't take it in time gets two more spikes, never close to the player. It is at least 42 degrees away from every blue dot.
- Crawling spike: one or two of the waiting spikes crawl, at most a quarter as fast as the ball. They turn back 35 degrees before every other spike on both sides of the line, and 30 degrees before everything to collect.
- Hurry: the fuse burns 1.3 to 1.5 times as long as the robot needs, and longer in the first hurry levels.
- Long levels: 12 to 14 dots, but only your last five spikes stay.

## Ideas that wait for later

- Prank levels that surprise the player but never cost a run: a shy dot that jumps away, a fake win, a fake spike that falls over, a wrong number.
- Two doors, only 5 taps, mud that slows the player down, a ring that shrinks.
- A daily level, and sharing a fail with a friend.
- Playing old levels again to get the stars that are missing.

Not wanted: a wall, big spikes, shields.
