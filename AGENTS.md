# UnityDebugKit

UPM package `com.wagenheimer.debugkit` (the root is the package). It owns all debug-overlay chrome: the
floating button, window, zoom, drag, safe area, hotkeys, hide switches and widgets (`DebugUi`).

- Never add chrome or widget code to another package: add it here and use it from there.
- Consumers reference the asmdef `Wagenheimer.DebugKit` with a version define `WAGENHEIMER_DEBUGKIT` and wrap
  their overlay in `#if WAGENHEIMER_DEBUGKIT`. Never list this package in a `package.json` dependency: Unity
  cannot resolve a Git URL there.
- The public API of `DebugKit`, `DebugModule` and `DebugUi` is used by other repos: changes must stay compatible.
- Every file and folder needs a committed `.meta`.
