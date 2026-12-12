# Wagenheimer Debug Kit

[![Buy Me a Coffee](https://img.shields.io/badge/Buy%20Me%20a%20Coffee-FFDD00?style=flat&logo=buymeacoffee&logoColor=000000)](https://buymeacoffee.com/wagenheimer)

One floating **DEBUG n** button for the whole game. Tapping it lists every debug overlay; each opens in the
same window (back, zoom, maximize, drag, safe area). **Hide all until restart** clears the screen.

## Install

```json
"com.wagenheimer.debugkit": "https://github.com/wagenheimer/UnityDebugKit.git#v1.0.0"
```

The other `com.wagenheimer.*` packages show their overlays only when this package is installed. Without it
they compile and run normally, with no debug overlay.

## Your own page

```csharp
using Wagenheimer.DebugKit;

DebugKit.AddPage("Cheats", "Coins and levels", page =>
{
    var card = DebugUi.Card(page, "Economy");
    DebugUi.Button(DebugUi.ButtonRow(card), "+1000 coins", () => Wallet.Add(1000), DebugButtonStyle.Primary);
});
```

For an overlay with live values, subclass `DebugModule` and implement `Title`, `BuildContent` and
`RefreshContent`.

`DebugKit.Toast("SAVED", "Slot 2")` shows a short message even while the window is closed.

## Options

| Option | Default | Effect |
|---|---|---|
| `DebugKit.ButtonCorner` | `BottomRight` | Corner of the button (it can be dragged) |
| `DebugKit.ShowButton` | `true` | `false` leaves only the hotkey and `OpenMenu()` |
| `DebugKit.MenuKey` | `F1` | Opens and closes the menu |
| `DebugKit.DefaultZoom` | 1.75 mobile, 1 elsewhere | Initial zoom |
| `DebugKit.SetHidden(true)` | | Hides everything, saved on the device |
| `DebugKit.HideUntilRestart()` | | Hides everything for this run |
| `WAGENHEIMER_NO_DEBUG_OVERLAYS` | | Scripting define: nothing is created |

Overlays exist in the Editor and development builds only, unless one sets `enableInReleaseBuilds`.
