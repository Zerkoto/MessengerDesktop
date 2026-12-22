# MessengerDesktop architecture

A Windows shell around Facebook Messenger. The app opens `https://www.facebook.com/messages/t` in WebView2, keeps the Facebook sign-in profile under `%LOCALAPPDATA%\MessengerDesktop\WebView2`, and shows reels in a second WebView so closing one returns to the same chat without reloading it. An X or Twitter status link opens in a third WebView with its own profile, `%LOCALAPPDATA%\MessengerDesktop\WebView2-X`. A dark pill over the X logo, Esc, Alt+Left, or the mouse back button hides that overlay and leaves the same chat loaded at the same scroll position.

Closing the window hides it to the notification area and leaves the WebViews loaded. A second launch brings that window forward. Exit on the tray menu ends the process.

PR2 is split. PR2a is the .NET 10 retarget and the stack decision below. PR2b adds the settings store, single instance, tray, and Start with Windows. The approved task list is [ROADMAP.md](ROADMAP.md).

## Current modules

| Module | File | Responsibility |
| --- | --- | --- |
| Entry point and chat host | `Program.cs` | WinForms window, maximized start, chat WebView2, reel and X overlay open/close, navigation guards, DevTools history return |
| Page scripts | `Scripts/ChatReel.js`, `Scripts/ChatStatus.js`, `Scripts/XLinkPreview.js`, `Scripts/ReelClose.js`, `Scripts/ReelLayout.js`, loaded by `EmbeddedScripts.cs`. `ChatListWatch.cs` holds the chat-list script | Same document-created scripts as before, plus status clicks and the preview card. Chat WebView gets close + chat + status + preview scripts, and the chat-list watcher. Reel WebView gets close + layout scripts. The X WebView gets `XOverlayScript`. The chat-list watcher is added only to the Facebook chat WebView |
| Reel sound | `ReelSoundScript.cs` | Document-created script that sets the playing reel to half volume on the user's open gesture. Still injected only into the reel WebView |
| Service profile | `ServiceDefinition.cs` | `ServiceDefinition`: name, WebView2 profile folder, home URL, link rules, and tab or overlay. Facebook is a tab on the existing `WebView2` folder and `https://www.facebook.com/messages/t`, so an upgrade keeps the current login. X is an overlay on `WebView2-X` |
| X links | `XLinkCapture.cs` | x.com and twitter.com status URLs, including `/i/web/status/`. `l.facebook.com` `u=` shims are unwrapped. Other X pages and lookalike hosts stay in the chat |
| X previews | `XPreview.cs`, `Scripts/XLinkPreview.js` | The chat page asks the host, over `postMessage`, about a status link card and sends its visible text and image. The host replaces the card only when it is empty: no title or description, a telescope placeholder image, or an English or Bulgarian failure label such as "No preview available" or "Няма наличен преглед". A card that already has a title or description is left alone and is not fetched. The fetch is `https://publish.twitter.com/oembed?url=...&omit_script=1` with `HttpClient`, no cookie jar and no API key, follows the redirect only to `publish.x.com`, and gives up after 4 seconds. Results are cached in memory. The page shows the author, @handle, plain text taken out of the oEmbed HTML, and an x.com label. The HTML is not inserted. A failed lookup leaves Facebook's card. Clicking the new card uses the existing status overlay. The tray item "X link previews" defaults on and is stored in settings |
| Overlay host | `OverlayHost.cs`, `XBackPill.cs`, `OverlayBackPill.cs` | Loading cover, spinner, fade after first paint, 8 second timeout, and Esc, for a service and a URL. On X, a 36px dark-glass pill (black at 70% opacity, fully rounded, soft shadow, white Messenger mark, ← Back to chat) floats over the X logo and scales with DPI. Clicking it, Esc, Alt+Left, or the mouse back button (XButton1) hides the overlay and does not navigate the chat. Reel close and history stay in the reel types. The cover and the pill are separate owned windows because WebView2 paints over ordinary WinForms siblings |
| Load coordinator | `ReelLoadCoordinator.cs` | Whether the cover is visible, fading, or hidden. Generation and epoch drop late WebView2 callbacks. Unit-tested |
| Return tracker | `ReelReturnTracker.cs` | Remembers the chat for the chat → optional share link → reel flow, and whether close may return there |
| History selector | `HistoryEntrySelector.cs` | Picks a nearby back-history entry for that chat so return does not reload the page |
| Reel message | `ReelMessage.cs` | Parses a `messenger-open-reel` web message and checks the target is a reel or share URL |
| Settings store | `SettingsStore.cs` | Typed JSON at `%LOCALAPPDATA%\MessengerDesktop\settings.json`. Save writes a temp file beside it and replaces the real file. A corrupt file is moved to `settings.json.bak` and defaults load. `watchChatListForReactions` defaults to false. `xLinkPreviews` defaults to true |
| Launch arguments | `LaunchArgs.cs` | Recognizes `--minimized` |
| Single instance | `SingleInstance.cs` | Named mutex `Local\MessengerDesktop.SingleInstance` and auto-reset event `Local\MessengerDesktop.Activate`. A second process allows this one to take the foreground, signals the event, and exits |
| Start with Windows | `StartupRegistration.cs`, `WindowsRunKey.cs` | HKCU `Software\Microsoft\Windows\CurrentVersion\Run` value `MessengerDesktop`: quoted exe path plus `--minimized`. On when the settings file is missing. The tray check reads the registry. A value that still points at another path is rewritten |
| Tray | `Program.cs`, `TrayMenu.cs`, `UnreadFlyout.cs`, `FlyoutLayout.cs`, `TraySummary.cs`, `TrayBadgePainter.cs`, `TrayParking.cs` | Native right-click menu (Open Messenger, mute, Watch chat list for reactions (beta), X link previews, Start with Windows, Quit Messenger+) and a left-click unread summary. X link previews is checkable and on by default. The icon badge is messages plus unseen reactions, drawn at the DPI small-icon size. Mark all read clears only that local list. The window X parks the form off-screen. WebView2 is disposed only on Quit |
| Background throttling | `BackgroundThrottling.cs`, `TrayParking.cs` | Browser arguments passed to `CoreWebView2Environment.CreateAsync`, plus an off-screen park so the WebView2 controller stays visible |
| Notification permission | `NotificationOrigins.cs`, wired in `Program.cs` | Auto-grant WebView2 notifications for `https` `facebook.com` and `messenger.com` origins, including subdomains. The same decision is saved on the WebView2 profile for the common origins, and `PermissionRequested` on the page and on iframes answers Allow for those origins. Every other origin is denied. WebView2 leaves Notifications at Default, which denies them and shows no prompt |
| Notification capture | `NotificationRecord.cs`, `NotificationShim.cs`, `NotificationPageMessage.cs`, `Program.cs` | `CoreWebView2.NotificationReceived` (WebView2 SDK 1.0.4314.35) for a non-persistent `Notification()` call, and a document-created shim for that constructor and for `ServiceWorkerRegistration.showNotification`. Persistent `showNotification` calls do not raise `NotificationReceived`. One record: title, body, icon (`IconUri`, otherwise `BadgeUri`), tag, url, service (`facebook` or `messenger`). The WebView2 notification has no URL, so `url` is empty unless the page shim supplies one |
| Toast presenter | `OsToast.cs`, `NotificationToast.cs`, `ToastIdentity.cs`, `NotificationImageCache.cs`, `AppIconCache.cs`, `NotificationDeduper.cs`, `NotificationArguments.cs`, `NotificationNavigation.cs`, `ToastBridge.cs`, `FocusAssist.cs` | Windows Community Toolkit `Microsoft.Toolkit.Uwp.Notifications` 7.1.3 shows an OS toast with silent audio, so Messenger's page sound is the only chime. The title is the sender. The body is the chat-list preview, or "New message", or `Reacted ❤️ to: …`. The image is the sender picture saved under the temp directory, or the app icon. One AppUserModelID, `MessengerDesktop.Messenger`, is set on the process before the toolkit loads, so Action Center has one Messenger group. A reaction and a message use different toast tags, so a message does not replace the reaction. A click restores the window and opens a chat URL from the arguments, otherwise the inbox. If the OS toast cannot be created, the tray balloon uses the same text. Focus Assist, quiet time, busy, full-screen, and presentation mode skip both the toast and the balloon, and mute background chat audio |
| Unread badge | `UnreadTitle.cs`, `TaskbarBadge.cs`, `TraySummary.cs`, `TrayBadgePainter.cs` | Page title `(N)` or `(N+)` is still the taskbar overlay. The tray icon and tooltip use the local summary: unread messages plus reactions not yet seen, drawn at `SM_CXSMICON` for the window DPI (16px at 100%, 24px at 150%). The red `#E81123` circle is about 60% of that icon with a bold white digit, or `9+`. A mute replaces that with a grey dot |
| Reaction watch | `ReactionWatch.cs`, `NotificationPipeline.cs`, `ReactionNotice.cs` | After the first page load, an unread increase with no message toast inside 2 seconds becomes one reaction toast (`Name: Reacted ❤️ to: …`, or "Reacted to your message"). A message toast inside that window suppresses it. Further increases in that window wait, so a burst is one toast. While the window is not in front, the chat-list poll raises the toast instead |
| Chat-list watch | `ChatListWatch.cs`, `TraySummary.cs` | One `MutationObserver` on `[role=navigation] [role=grid]` is the only chat-list DOM read. It always posts unread rows for the flyout and badge. It does not click, focus, or scroll. The reel WebView does not get it |
| Chat-list reactions | `ChatListWatch.cs`, `ChatListReactionWatch`, tray menu | Optional, off by default (`watchChatListForReactions`). The tray item **Watch chat list for reactions (beta)** only flips a flag on the same observer. A newly bold thread link is posted once per href plus preview. The host stores that preview as its own summary row (`Name: Reacted ❤️ to: …`) and counts it like a reaction. A later message in the thread does not remove it. It does not toast on its own. The same rise inside the 2 second window is one count |

`tests/ReelLoad.Tests` compiles `ReelLoadCoordinator.cs` and runs the xUnit reel-load cases. It does not host WebView2. `tests/Lifetime.Tests` compiles the settings, launch, startup, throttling, parking, and toast-identity types. It does not host WinForms, WebView2, or the registry. `tests/Notification.Tests` compiles the notification types above except `OsToast.cs`, `AppIconCache.cs`, and `TaskbarBadge.cs`, plus `TraySummary.cs`, `FlyoutLayout.cs`, `ChatListWatch.cs`, and `HiddenTrayAlerts.cs`. It does not host WinForms, WebView2, or the toast runtime. The toast tests download a picture through a stub handler and print the toast payload. `TrayBadgePainter.cs`, `TrayMenu.cs`, and `UnreadFlyout.cs` are Windows UI and are not in the test project. `tools/TrayShots` renders the flyout and the badge off-screen for the Windows build. `tests/Service.Tests` compiles the service profile, X link, X preview, back-pill, and Focus Assist types. It does not host WinForms or WebView2. The preview tests stub `HttpClient` and do not call the network.

## Background throttling

The close button parks the form off-screen (`TrayParking`). It does not call `Form.Hide()`, minimize the window, or `TrySuspendAsync`. Those paths set the WebView2 controller's `IsVisible` to false. Chromium then suspends the renderer: the chat-list observer can still update the tray, but page notifications and audio do not run until the window is shown again. The browser switches do not override that.

The WebView2 environment is created with `BackgroundThrottling.BrowserArguments`, and the controller's memory target is set to normal:

```text
--disable-background-timer-throttling --disable-renderer-backgrounding --disable-backgrounding-occluded-windows --disable-features=CalculateNativeWinOcclusion
```

`disable-background-timer-throttling` keeps `setTimeout` / `setInterval` from slowing down. `disable-renderer-backgrounding` and `disable-backgrounding-occluded-windows` keep the renderer from being treated as a background tab. `CalculateNativeWinOcclusion` is the Chromium check that freezes a window Windows reports as covered. Parking keeps the controller visible so those switches still apply. Exit disposes the tray icon and the WebView2 controls, which ends the WebView processes.

A parked live WebView uses more power than a throttled one. That is the trade for staying signed in. While the window is not in front, a 3 second timer reads the same unread rows (`ChatListWatch.ReadInvocation`). A new row or a changed preview shows one toast and lets Messenger play its own sound, unless notifications are muted. The first read is only a baseline. A page notification for the same thread and the same kind inside 8 seconds is dropped. Each alert is one line in `%LOCALAPPDATA%\MessengerDesktop\logs\trace.log`: the time, `source=page-event` or `source=backup-timer`, and `kind=msg` or `kind=reaction`, plus a thread id. The same file records badge changes (`badge old -> new reason=`), chats marked read (`mark-read key= trigger=`), and scrapes (`scrape rows= keys=`). A name-only row is hashed. The line does not include the message text. A file over about 1 MB is renamed to `trace.old.log` at startup. Opening a chat uses `SourceChanged` (a `pushState` to a new URL, `IsNewDocument` false) and `HistoryChanged`. `NavigationCompleted` does not fire for that in-page move. Encrypted threads (`/messages/e2ee/t/<id>` and `/e2ee/t/<id>`) use the same thread id as the address bar.

## Notification coverage

| Kind | What the app does | Confidence |
| --- | --- | --- |
| Messages | A page notification (`NotificationReceived` or the shim for `showNotification`), or a new unread chat-list row while the window is not in front, becomes one OS toast: sender name, the preview or "New message", and the avatar or the app icon. A message uses its own Action Center tag. Click restores the window and opens a chat URL from the toast arguments, otherwise the inbox | Yes |
| Reactions | Unread count in the page title goes up and no message toast arrives within 2 seconds: one reaction toast (`Reacted ❤️ to: …`, or "Reacted to your message"). The chat-list row is stored when it is seen, and a later message does not replace that toast or that tray row. The optional chat-list watch adds the same kind of row | Best-effort |
| Calls | Not detected | Untested |

The app target framework is `net10.0-windows10.0.17763.0` so the Windows Community Toolkit can call the OS toast APIs. `global.json` still pins the .NET 10 SDK. The process sets its AppUserModelID to `MessengerDesktop.Messenger` before the toolkit loads, and the same id is written under `HKCU\Software\Classes\AppUserModelId` with the display name Messenger and the exe icon. The toolkit otherwise asks the shell for the exe path and rewrites `\` to `/`, which puts toasts in a second Action Center group from the process id. This app does not create a Start menu shortcut. The test projects stay on `net10.0-windows` because they do not call those APIs.

OS toasts are suppressed by Focus Assist. The tray balloon is the fallback when `ToastNotificationManagerCompat` cannot register or show. `FocusAssist.cs` also skips that balloon, and mutes background chat audio, while Focus Assist, quiet time, busy, full-screen, or presentation mode is active. Skype-style pop-ups are not implemented. The design is [popup-notifications-plan.md](popup-notifications-plan.md).

## Planned modules

Not implemented yet. Names match [ROADMAP.md](ROADMAP.md).

| Module | Roadmap | Role |
| --- | --- | --- |
| Instagram tab | PR-IG, T17–T18 | Title-bar tabs and an Instagram Direct service with its own profile |

## ADR-001: Stay on .NET 10, WinForms, and WebView2

- Status: accepted, 2026-10-29.
- Decision: keep WinForms and WebView2. Tests target `net10.0-windows`. The app targets `net10.0-windows10.0.17763.0` so it can call OS toasts. `global.json` still selects the .NET 10 SDK.

.NET 10 is the current LTS release, supported until November 2028 (published end date 14 November 2028). .NET 8 LTS ends 10 November 2026, so it is not the base for this app. .NET 7, the previous target, is already out of support. `global.json` pins SDK `10.0.100` with `rollForward` `latestFeature`, so a machine that still has the .NET 7 SDK does not build this repo with that SDK. CI installs the SDK with `actions/setup-dotnet` and `dotnet-version: 10.0.x`.

Standard Windows 10 22H2 is outside Microsoft's official .NET 10 support list. That list covers Windows 11 and Windows 10 LTSC/Enterprise releases (21H2, 1809, and 1607). WinForms and WebView2 work on standard Windows 10 22H2 in practice. The README still lists Windows 10 or 11.

### Alternatives considered

- WinUI 3 / Windows App SDK. A current native Windows UI stack, and a better fit later for OS toasts (AUMID and App Notifications). It would replace a working WinForms host and the reel overlay for a window whose content is a web page. Not chosen.
- Tauri / Rust. A small webview shell in another language. It would drop the C# reel state machine, the xUnit tests, and the WinForms cover. Not chosen.
- Avalonia. A cross-platform UI toolkit. This app is a Windows WebView2 shell with a WinForms cover window, and Avalonia would mean reimplementing that host. Not chosen.

Revisit the stack when a planned module cannot be done on WinForms + WebView2. The notification presenter calls the Windows Community Toolkit (`Microsoft.Toolkit.Uwp.Notifications` 7.1.3), which posts OS toasts. That is a library addition, not a UI rewrite. The Windows App SDK was the other option and was not required.
