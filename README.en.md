# Domčeky

[Slovenčina](README.md) · [English](README.en.md) · [Čeština](README.cs.md) · [Deutsch](README.de.md)

Colorful houses on your Windows desktop where you keep your folders, files and shortcuts. “Domčeky” is Slovak for “little houses”.

![Preview](obrazky/ukazka.png)

## Download

**[Download Domceky.exe](https://github.com/gptmoje-oss/domceky/raw/main/stiahnut/Domceky.exe)** for Windows 10 and 11. There is no installer: save the file wherever you like and run it.

The app is not digitally signed, so Windows may show a warning the first time. If you would rather not trust it, build it from this code as described below.

## What it does

- **Draw a house** by dragging the mouse across an empty part of the desktop, then give it a name, a color and a shape (house, rectangle, oval, hexagon, triangle, star, heart).
- **Draw your own shape** freehand: click the pencil in the panel and trace the outline in one stroke. It is smoothed and closed for you. Icons are arranged to fit the shape; whatever does not fit goes to the next page (mouse wheel or the dots under the name).
- **Recolor folders** to match their house. The color is visible in File Explorer too.
- **Mark important folders** with a right-click as priority, in progress or final. They keep the shade of the house but get a strong outline and a badge.
- **Arrange the contents:** drag icons wherever you like inside the house and their position is remembered. Right-click to rename them or move them to the Recycle Bin.
- **Tone the houses down:** choose Solid, Translucent or Glass in the menu next to the clock or on a house.
- **Move many things at once:** select icons on the desktop and pick an existing or a new house from the menu.
- **Four languages:** Slovak, English, Czech and German. The app follows the Windows language; change it in the menu next to the clock.
- **Put everything back:** folders get their original look when you drag them out to the desktop or remove the house. Removing a house deletes nothing.

![Shapes](obrazky/tvary.png)

![Folder kinds](obrazky/druhy.png)

![Transparency](obrazky/priehladnost.png)

![Moving many items](obrazky/hromadne.png)

## How it works

The contents of a house are really moved to `%USERPROFILE%\Domceky\<house name>`, so their path changes. Don't add folders that another program refers to. The app refuses to move Windows folders (Documents, Pictures, Program Files…).

The houses are drawn by the running app. When you create the first one, it asks whether to start with Windows. Without that you won't see the houses after a restart until you start the app, but their contents stay in place.

The folder color is an icon written to the folder's `desktop.ini`. The original setting is kept and restored later.

![](obrazky/jazyky.png)

## Adding a language

All texts are in `Jazyk.cs`. Add a column to the table and the code and name of the language.

## Building

You need Windows 10 or 11 with .NET Framework 4.8. Nothing is installed: run `zostav.cmd` to get `Domceky.exe`.

On Linux, `build.sh` builds the app (Mono `mcs`) against the .NET Framework 4.8 reference assemblies. The tests are in `test/Testy.cs`. They create and delete sample folders on the desktop, so run them only in a test environment.

## License

[MIT](LICENSE)
