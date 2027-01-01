# DayNight

A BepInEx mod for School of Dragons that adds day and night. The daytime maps slowly get dark, the sky and the ground turn orange when the sun sets, and in the morning it all comes back. It also has its own sky with a sun, a moon, stars, aurora and thin clouds.

Fire, lamps and glowing dragons stay bright at night.

## Install

1. You need BepInEx 5 installed in the game folder.
2. Put `DayNight.dll` in `BepInEx/plugins`.
3. Start the game and press **F9**.

## What's in the window

- **Enabled** turns the mod on or off. Off puts the normal day back.

The **Time** tab:

- **Clock** makes the time go by itself and shows it under your dragon's energy bar.
- **Time** lets you pick the hour.
- **Day length** is how long a whole day takes, from 1 to 60 minutes. It starts at 20.
- **Sunset** is how orange it gets in the morning and evening.
- **Night** sets how dark it is by hand. It only works with Clock off.

The **Sky** tab:

- **New sky** turns the sky on or off. Off brings back the game's own sky.
- **Low, Medium, High** is how smooth the aurora is. Pick Low on a weak computer. Testing feature.
- **Aurora color** changes the color of the aurora. Pick one of the four sets, then move the slider.
- **Shooting stars per minute** is how many of them fly by. 0 turns them off.
- The other sliders are for the aurora, Milky Way, stars, moon, sun and clouds. The strength of the aurora is saved for each map.

It starts to get dark at 18:00, full night is from 21:00 to 3:00 and the day is back at 6:00.

Your settings are saved in `BepInEx/config/vision009crash.daynight.cfg`. You can change the key there too.

## Good to know

- Only you see it, nothing changes for other players.
- It works on 25 outdoor maps, like the School, Berk, Wilderness and the open ocean. Maps that are always night get the new sky and the clock, but they stay dark all the time. Caves and interiors stay as they were.
- The clock starts at 12:00 every time you start the game.
