# Amendment of the license

DO NOT use this code, in part or in totality, to cheat, or produce code that would eventually lead to cheat.

# Download

Current version (Wilds): <b><a href="https://tanukisharp.github.io/MHWeaponUsage/download.html">0.2.0</a></b><br/>
Last modification: 2026/08/05

# Overview

This application displays the current weapon usage, for Monster Hunter: World and Wilds.

The display is based on your save files (all of them) and updated immediately when save change is detected.

For those like me who play with all weapons (or many) and want to always keep an eye on the weapon usage without always having to go to the guild card, this application is made for you.

Either you want to maintain the balance between weapons

![Balanced weapons usage](docs/screenshot03.png)

or "max" a weapon and then move on to the next, it is always very useful to have that info available all the time. Unfortunately, the game does not provide such user interface, so consider it as an additional UI to solve that problem.

If you have two monitors, you can have the application beside the game.

![Normal size app](docs/screenshot01.png)

If you have only one monitor (or if you have more than one but still don't like to have it aside) you can set it in mini-mode.

![Mini mode](docs/screenshot02.png)

# Mini-mode

To enter mini-mode, simply click the `Mini mode` button. To exit mini mode, right-click on the application bar and click the `Back to regular mode` menu.

When switching to mini-mode, the application prompts you for the save data slot to display. If you have only one, there is no prompt.

Also, in this mode, the application remains always on top of other windows, so you can have it as overlay within the game. Note that this works only with the game in windowed mode (probably), never tested in full-screen mode.

Additionally, in mini mode, you can use mouse wheel to zoom the window in and out.

# Other features

The application supports multiple user accounts, and the 3 save slots per user account.

The save data is automatically reloaded and the UI is seamlessly updated, so after each auto-save, the application will keep the display up to date.

Color code shows the less used weapon in red, and the most used weapon in green, in gradient through yellow.

## Sorting

You can sort the weapon usage in 3 different ways:
- `Tree`: Weapons are in the order you know, Great sword, Long sword, Sword and shield, etc...
- `Usage (ascending)`: Weapons are ordered from left to right, the less used to the most used
- `Usage (descending)`: Weapons are ordered from left to right, the most used to the less used

For Wilds, there is a Sub weapon sorting, with the same values as the main weapon sorting, and with an additional "Follow main" sorting, which aligns the secondary weapon sorting on the main weapon sorting.

# Thanks

v00d00y, Asterisk, Fusion, mi5hmash
