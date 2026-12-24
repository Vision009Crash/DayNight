# DayNight

A BepInEx mod for School of Dragons that adds day and night. The daytime maps slowly get dark, the sky and the ground turn orange when the sun sets, and in the morning it all comes back.

Fire, lamps and glowing dragons stay bright at night.

## Install

1. You need BepInEx 5 installed in the game folder.
2. Put `DayNight.dll` in `BepInEx/plugins`.
3. Start the game and press **F9**.

## What's in the window

- **Enabled** turns the mod on or off. Off puts the normal day back.
- **Clock** makes the time go by itself.
- **Time** lets you pick the hour.
- **Day length** is how long a whole day takes, from 1 to 60 minutes. It starts at 20.
- **Sunset** is how orange it gets in the morning and evening.
- **Night** sets how dark it is by hand. It only works with Clock off.

It starts to get dark at 18:00, full night is from 21:00 to 3:00 and the day is back at 6:00.

Your settings are saved in `BepInEx/config/vision009crash.daynight.cfg`. You can change the key there too.

## Good to know

- Only you see it, nothing changes for other players.
- It works on 25 outdoor maps, like the School, Berk, Wilderness and the open ocean. Maps that are always night, caves and interiors stay as they were.
- The clock starts at 12:00 every time you start the game.
