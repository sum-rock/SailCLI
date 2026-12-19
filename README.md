# SailCLI

<!-- prettier-ignore -->
> [!IMPORTANT]
> **AI Disclosure**
>
> As a modern software engineer, I embrace the tools available to me to
> continually refine my craft and produce high-quality work efficiently and
> effectively. AI is one of those tools. I use it to interrogate existing code,
> assist in authoring new code, explore alternative approaches, and critically
> evaluate solutions. The engineering decisions, direction, and responsibility
> for the resulting work remain my own.

SailCLI adds an in-game command console to **Sailwind**. Check your position,
strike every sail on your boat, compare prices across ports, instantly move to a
specified trade office, or change the wind.

**A note about NANDCommand.**
[NANDCommand](https://github.com/NANDbrew/NANDCommand) is the usual choice for
console commands in Sailwind. Since it's the community favorite, you probably
want to use NANDCommand instead. But if you're looking for something different,
give this a try! I have my own weird preferences about how commands should read
and behave, so I built SailCLI independently of NANDCommand’s code. The commands
don’t map one-to-one.

## Getting started

1. With BepInEx installed for Sailwind, place `SailCLI.dll` in
   `Sailwind/BepInEx/plugins/`.
2. Start Sailwind and load a save. Press the backquote key (<kbd>&#96;</kbd>,
   usually shared with <kbd>~</kbd>) to open or close the console.
3. Type `help` and press <kbd>Enter</kbd>. Scroll with <kbd>↑</kbd> and
   <kbd>↓</kbd>. Type `clear` to erase the console history.

<a href="images/sailcli.png"><img src="images/sailcli.png" width="800" alt="SailCLI help menu over a sailboat at sunset in Sailwind"></a>

Try these commands to find your position, look up a port and check the route.
Run each line separately.

```text
player get coords
world list ports
player get heading port Gold Rock City
player get distance port Gold Rock City
```

## Command reference

[Player](#player) · [Boats](#boats) · [Time and weather](#time-and-weather) ·
[Lists and trade](#lists-and-trade) · [CSV exports](#csv-exports)

Commands are case-insensitive. Replace `<required>` values, omit `[optional]`
arguments when you want the default and choose one option separated by `|`.
Leave out the brackets. For example, `boat set water 20%` sets the selected
boat’s bilge to 20% of capacity, while `boat set water 20` sets it to 20 units.

### Player

#### Navigation

| Command                                       | Effect                                                       |
| --------------------------------------------- | ------------------------------------------------------------ |
| `player get coords`                           | Show latitude and longitude.                                 |
| `player get distance <type> <target>`         | Show distance from you in game miles and degrees.            |
| `player get heading <type> <target>`          | Show the compass bearing from you to the target.             |
| `player moveto island <island id>`            | Move to the island’s trade office. The island must have one. |
| `player moveto boat <boat id>`                | Board a boat by its numeric ID.                              |
| `player moveto object <object id>`            | Move to an object from `world list objects`.                 |
| `player moveto coords <latitude> <longitude>` | Move to decimal coordinates.                                 |
| `player moveto up [meters]`                   | Move straight up to get unstuck. Defaults to 5 meters.       |

For distance and heading, use `island` or `object` with an ID, `boat` with an ID
or unique name, or `port` with an ID or full name. Port names can contain
spaces. For both player and boat moves, enter latitude first (26 to 46), then
longitude (−12 to 32). Use a decimal point for fractions.

#### Needs and movement

| Command                                                 | Effect                                                                                              |
| ------------------------------------------------------- | --------------------------------------------------------------------------------------------------- |
| `player get needs`                                      | Show hunger, sleep, thirst, food and sleep debt, protein and vitamins.                              |
| `player set needs <hunger\|sleep\|thirst\|all> <0-100>` | Set one need or all three to a whole percentage.                                                    |
| `player set needs decay <on\|off>`                      | Pause or resume needs updates. Turning them off also pauses sleep recovery and the eating cooldown. |
| `player set walkspeed <multiplier>`                     | Set a positive walking speed multiplier. Use `1` for normal speed.                                  |

For example, `player set needs all 100` fills hunger, sleep and thirst. It
leaves debts, protein and vitamins unchanged.

#### Money and reputation

| Command                                 | Effect                                                   |
| --------------------------------------- | -------------------------------------------------------- |
| `player give money <currency> <amount>` | Add a positive whole amount to your balance.             |
| `player set money <currency> <amount>`  | Replace the balance with a whole amount of zero or more. |
| `player give rep <region> <amount>`     | Add a positive whole number of reputation points.        |
| `player set level <region> <0-10>`      | Set reputation to the threshold for a regional level.    |

Use `lions`, `dragons`, `crowns` or `gold` for currency and `alankh`, `emerald`
or `aestrin` for region. For example, `player give money dragons 50` adds 50
dragons. `player set money dragons 50` leaves you with exactly 50.

#### Items and food

| Command                      | Effect                                                          |
| ---------------------------- | --------------------------------------------------------------- |
| `player get weight`          | Weigh the held item. For crates, show empty and loaded weights. |
| `player cook food`           | Cook the food in your hand.                                     |
| `player smoke food`          | Smoke the food in your hand if it can be smoked.                |
| `world find item <text>`     | Search item names and internal prefab names for a matching ID.  |
| `world spawn item <item id>` | Spawn an item at the crosshair.                                 |

### Boats

Use `world list boats` to find an ID. Where you see `[boat]`, you can use an ID
or a unique single-word name such as `cog`. Omit it to select your current boat
or the last one you were aboard. Where you see `[boat id]`, use a numeric ID or
omit it to select the current boat.

#### Moving boats

| Command                                                     | Effect                                                                                                 |
| ----------------------------------------------------------- | ------------------------------------------------------------------------------------------------------ |
| `boat moveto island [boat id] <island id>`                  | Dock at the selected island.                                                                           |
| `boat moveto shipyard [boat id] <island id>`                | Move to the selected island’s shipyard.                                                                |
| `boat moveto player [boat]`                                 | Bring the boat to your position on the water and place you on deck. Leave your current boat first.     |
| `boat moveto coords [boat] <latitude> <longitude> [nearby]` | Move to coordinates. Add `nearby` to include other owned boats within 100 meters of the selected boat. |

For example, `boat moveto coords cog 32 4.5 nearby` moves the cog and nearby
owned boats together. If a boat is moored or otherwise blocked, SailCLI cancels
the group move and identifies the blocked boat.

#### Sails, propulsion and condition

| Command                               | Effect                                                                                |
| ------------------------------------- | ------------------------------------------------------------------------------------- |
| `boat sails set`                      | Unfurl all sails on your current boat.                                                |
| `boat sails strike`                   | Furl all sails on your current boat.                                                  |
| `boat set drive <speed>`              | Use W/S for forward and reverse while holding the wheel. Set speed to `0` to disable. |
| `boat get damage [boat]`              | Show hull damage as a percentage.                                                     |
| `boat set damage [boat] <0-100>`      | Set hull damage. Use `0` to repair the hull.                                          |
| `boat get water [boat]`               | Show bilge water and capacity.                                                        |
| `boat set water [boat] <amount>`      | Set bilge water in units or as a percentage. A full bilge can sink the boat.          |
| `boat set owned [boat] <true\|false>` | Grant or remove ownership.                                                            |
| `world set damage <on\|off>`          | Enable or disable impact damage and daily wear for all boats.                         |

### Time and weather

Use `timescale` to change the day and night cycle. Use `gamespeed` to change the
speed of the entire simulation.

| Command                                                | Effect                                                                                       |
| ------------------------------------------------------ | -------------------------------------------------------------------------------------------- |
| `world get time`                                       | Show local and global time.                                                                  |
| `world set time <0-23>`                                | Set the global hour on the current day. Use a whole number.                                  |
| `world set timescale raw <value>`                      | Set game hours per real second.                                                              |
| `world set timescale ratio <value>`                    | Set game seconds per real second. A ratio of `60` advances one game minute per second.       |
| `world set timescale percent <value>`                  | Set a percentage of the default day rate. Use `200` for twice the normal rate.               |
| `world set timescale auto`                             | Restore the original day rate.                                                               |
| `world set gamespeed <multiplier>`                     | Use a value above 0 and up to 100. Use `1` for normal speed.                                 |
| `world get region`                                     | Show the current weather and port regions.                                                   |
| `world set weather <clear\|cloudy\|rain\|storm\|auto>` | Hold a weather preset. Use `auto` to return to automatic weather.                            |
| `world set wind direction <0-359>`                     | Set the direction apparent wind comes from. North is 0°, east 90°, south 180° and west 270°. |
| `world set wind speed <knots>`                         | Hold a nonnegative wind speed for 90 seconds.                                                |
| `world set wind speed <calm\|breeze\|gale\|storm>`     | Hold 0, 10, 35 or 50 knots respectively for 90 seconds.                                      |

### Lists and trade

| Command                   | Effect                                                                                    |
| ------------------------- | ----------------------------------------------------------------------------------------- |
| `world list boats`        | Find boat names and IDs for boarding, moving and inspecting boats.                        |
| `world list islands`      | Find island IDs, trade offices and shipyards. An `x` means present and `?` means unknown. |
| `world list ports`        | Find port IDs and names for navigation and trade.                                         |
| `world list regions`      | Show port regions and their IDs.                                                          |
| `world list objects`      | Show occupied object IDs and names.                                                       |
| `world list items`        | Show item IDs, display names and prefab names.                                            |
| `world list sails`        | Show sail IDs and names.                                                                  |
| `world get price <good>`  | Compare one good’s buy and sell prices across ports.                                      |
| `world get prices <port>` | List goods and their buy and sell prices at one port.                                     |
| `world respawn shops`     | Refill sold or empty slots in loaded shops within 28 game miles.                          |

Use `world get price north fish` to compare ports or
`world get prices Gold Rock City` to inspect one market. Prices use internal
game values. A dash in the buy column means the good is unavailable to buy. Both
commands accept names or IDs. Trade good IDs can differ from the item IDs used
for spawning.

### CSV exports

Each export writes a timestamped CSV file under `Documents/SailCLI` and prints
the full path in the console.

| Command                     | Contents                                                                              |
| --------------------------- | ------------------------------------------------------------------------------------- |
| `world export boats`        | Boat IDs, prices, mass, durability and bilge specifications.                          |
| `world export parts [boat]` | Part options, installed parts, costs and mass. Omit the boat to export **all boats**. |
| `world export islands`      | Coordinates, port IDs, trade offices and shipyard availability.                       |
| `world export objects`      | Occupied object IDs, names and positions.                                             |
| `world export items`        | Item IDs, names, mass, value, category and buoyancy.                                  |
| `world export food`         | Food properties, nutrition, portions and spoilage.                                    |
