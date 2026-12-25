# Stopify Web

Angular 21 web client for Stopify. It is a server-rendered (SSR + hydration), zoneless, standalone-component app built from the HTML/CSS mockups in [`mockups/`](./mockups).

Authentication, the catalog (home, search, albums, artists and playlists), Your Library (playlists, saved albums and playlists, followed artists and Liked Songs), playlists (create, edit, delete, add and remove songs), and playback (HLS streaming through the API's playback session, with the Now Playing and Queue panels and lyrics) are connected to the API. The API has no recommendations endpoint, so the home feed is composed from what the user played last and the album, artist and public playlist lists.

## Getting started

```bash
npm install
npm start           # dev server on http://localhost:4200
npm run build       # production build (browser + SSR server)
npm test            # unit tests (Vitest)
npm run serve:ssr:SpotifyClone.Web   # serve the production build on :4000
```

The dev server proxies `/api` and `/hubs` (SignalR, WebSockets included) to `API_PROXY_TARGET` (default `http://localhost:5000`), and `/audio` and `/images` to `STORAGE_PROXY_TARGET` (default `http://localhost:9000`). Docker Compose points them at the `api` and `minio` containers. Server-side rendering calls the API directly at `API_URL`.

In production the SSR server (`npm run serve:ssr:SpotifyClone.Web`) only serves the web app: put a reverse proxy in front that routes `/api` and `/hubs` (with WebSocket upgrades) to the API, and `/audio` and `/images` to the storage. If one of those paths reaches the SSR server anyway, it answers 404 instead of rendering a page.

`docker compose --profile prod up -d --build` (in the repository's root) does all of that: it adds the finished build (`web-prod`) and a Caddy proxy (`deploy/Caddyfile`) on http://localhost:8080. The dev server can't open without a connection, because it has no service worker; this one can. On a phone that needs https: with `TUNNEL_TARGET=proxy:80` the pinggy tunnel leads to it.

## Architecture

```
src/
├── styles/               Design tokens, reset, fonts, scrollbar, breakpoint mixins, menus and dialogs (overlays)
├── styles.scss           Global entry (document-level rules only)
└── app/
    ├── core/             App-wide singletons
    │   ├── api/          API base URL, ProblemDetails → ApiError, paging, media URLs
    │   ├── auth/         AuthStore (session), interceptor, guards
    │   ├── connection/   Connection (can the API be reached?), its interceptor, apiResource
    │   ├── icons/        Font Awesome registry (only the icons we use are bundled)
    │   ├── layout/       LayoutStore (sidebars, panels, scroll) + ViewportService (breakpoints)
    │   ├── notifications/ ToastService
    │   └── playback/     AudioEngine (HLS via hls.js), PlaybackSignals (SignalR), this browser's device id
    ├── data/             Everything the UI reads
    │   ├── api/          Typed API clients (CatalogApi, PlaylistsApi, PlaybackApi), DTOs and DTO → view model mappers
    │   ├── models/       View models, independent of backend DTOs
    │   └── services/     Catalog, Collection, Library, PlaylistEditor, Player, NowPlaying, TrackLookup
    ├── layout/           Application shell (header, library, right panels, player bar, footer, mobile nav)
    ├── features/         Lazy-loaded pages: home, search, playlist, library, auth
    ├── shared/           Reusable UI: media card/shelf, track table, play button, menus, dialogs, filter chip, slider, pipes
    └── testing/          Test helpers
```

Path aliases: `@core/*`, `@data/*`, `@layout/*`, `@features/*`, `@shared/*`.

### Conventions

- **Standalone, OnPush, signals everywhere.** State lives in signal-based services (`LayoutStore`, `PlayerService`, `LibraryService`). Components read it directly.
- **API-shaped data layer.** `CatalogService` returns `Observable`s just like `HttpClient`, and pages consume them through `apiResource`: an `rxResource` that waits for a connection when there's none.
- **Styles ported 1:1 from the mockups.** Each component's `.scss` starts from its mockup stylesheet. ID selectors became BEM classes, and responsive and state rules come after the ported block.
- **Route parameters as inputs** (`withComponentInputBinding`). For example, `PlaylistPage.id` is the `:id` parameter.

## Authentication

- **Session:** `AuthStore` keeps the access token in memory only. The refresh token is the API's HttpOnly `refreshToken` cookie, so a reload restores the session through `POST /auth/refresh` once the app has hydrated. The token is also refreshed a minute before it expires.
- **Requests:** `authInterceptor` adds `Authorization: Bearer …` to `/api/v1/*` calls. On a 401 it refreshes once, shared by every request waiting at that moment (the API rotates refresh tokens), then replays them.
- **Errors:** API failures are converted from ProblemDetails into `ApiError` (`code`, `message`, `errors[]`, plus helpers like `has('Auth.InvalidPassword')`).
- **Routes:** `authGuard` protects signed-in pages such as `/collection`. `guestGuard` sends signed-in users away from `/login` and `/signup`. Redirect targets are restricted to in-app paths.
- **Flows:** sign up with email verification, log in with a password or an SMS code (phone numbers), password reset, and Google sign-in (the API redirects to `/auth-success`).
- **Password policy:** the rules shown on screen mirror the API's ASP.NET Identity options (`features/auth/password-policy.ts`).

## Playback

- **The session lives on the server.** `PlayerService` sends every control to `/me/playback` (play, pause/resume, next/previous, seek, shuffle, repeat) and plays the HLS URL the API returns (`/audio/{asset}/media_0.m3u8`, or `master.m3u8` for Premium). Progress is synced every 10 seconds and before pausing, so a reload restores the last song, paused at the same second.
- **Audio:** `AudioEngine` plays the stream through a detached `<audio>` element. The light build of hls.js is loaded on the first play (it isn't in the main bundle); browsers without Media Source Extensions but with native HLS get the URL directly.
- **Play buttons:** `<button appPlayButton [target]="…">` plays an album, playlist or artist and shows pause while it is playing. Track rows play their album or playlist from that song. An artist plays their latest track's album. Guests are sent to log in.
- **Devices:** each browser has an id (`stopify.deviceId` in localStorage). While signed in, `PlaybackSignals` listens to the Streaming hub (`/hubs/streaming`, SignalR loaded on demand): when playback starts on another device, this one pauses and says so. Skip, seek, shuffle and repeat only work from the active device, so if another device took over, the player resumes here first and retries.
- **Panels:** `NowPlayingService` loads what the right-hand panels show: the album or playlist name, the first artist's bio and avatar, and the queue (`/me/playback/queue`, only while a panel is on screen). A queued song plays the same album or playlist from that song.
- **Lyrics:** `LyricsService` loads the current song's lyrics and knows the line being sung; `app-lyrics-view` shows them everywhere, scrolls along (it waits a few seconds after the user scrolled) and jumps to a line that is clicked. Stopify opens them on `/lyrics`, YouTune in a tab next to Up next, Appel in its right column, and the full screen player in place of the cover. Whoever may edit the song has "Edit lyrics" in its menu: a dialog that takes plain text or LRC (`[01:23.45]` in front of every line). `parseLyrics` turns it into lines, because the API doesn't know LRC.
- **Not yet in the API:** Search has no playback context of its own (the API's `search` context can't be started), so a song from search plays from its album.

## Downloads and listening offline

- **Downloads** (`data/services/downloads`): `Downloads` keeps albums and playlists on the device, for Premium only (`GET /me/downloads/tracks` says where the songs' files are, and until when they may be played). One song at a time, in one tab at a time (Web Locks); what's interrupted goes on later, and a playlist's download follows its changes. `DownloadStore` knows what's here: the pages as they were (IndexedDB) and the songs' files (Cache Storage, `AudioCache`). Logging out deletes everything.
- **Playing them:** `AudioEngine` gives hls.js a loader that reads the files from the cache, online too. Browsers that only have native HLS (iPhones before iOS 17.1) always stream.
- **`Connection`** knows whether the API can be reached: from the browser, and from requests that get no answer. Then it asks `/api/v1/health` until it's back. `apiResource` loads what couldn't be loaded as soon as it is; until then pages say that they're offline, or show the download.
- **The session** goes on: `AuthStore` starts as the user who was logged in last (`session-memory.ts`) and refreshes once it can. Someone who logs out offline is logged out on the server the next time.
- **Playback:** `PlaybackSession` is what `PlayerService` talks to. It's the server's session, or `LocalPlayback` when that can't be reached (or takes longer than 5 seconds): the same queue rules, with the downloaded songs. Back online the server gets the session at the same song and position. Songs that were listened to for 30 seconds are kept (`OfflinePlays`) and sent to `POST /me/playback/history`.
- **Opening the app offline** is the service worker's job (`ngsw-config.json`, production build only). It opens the app from the device, keeps covers, and loads new versions in the background; `AppUpdates` switches to them between two pages when no music plays.
- There's no copy protection: the files in the storage are public, like for streaming.

## Playlists

- **One place for changes.** `PlaylistEditor` creates, edits and deletes playlists and adds or removes songs through `PlaylistsApi`. It refreshes Your Library, bumps the playlist's revision (an open playlist page reloads in place) and reports the result as a toast. Guests are sent to log in.
- **Menus** use the Angular CDK (`@angular/cdk/menu`): right-click or the "…" button, keyboard navigation, submenus and focus return. Each list renders one menu and passes the row as trigger data. A CDK trigger keeps the data it was first opened with, so anything that changes (a playlist's name or visibility, a song's position) is read live: the playlist menu gets a signal, the song menu gets the reorderable list as an input.
  - `app-track-menu`: Add to playlist ▸ (New playlist, yours or ones you collaborate on), Remove from this playlist (yours or collaborative), Move up / Move down (lists you can reorder), Add to queue, Go to artist, Go to album.
  - `app-playlist-menu`: Edit details, Make public/private, Delete. On your playlists in the library and on the playlist page.
- **Reordering:** drag a song with the mouse (CDK drag-drop) or use Move up / Move down in its menu (keyboard, touch screens). The page shows the new order at once. `moveInPlaylist` maps the row to an index in the full list, which can hold songs that no longer load and aren't shown. `PlaylistEditor` sends moves one at a time, in order, and reloads the playlist once they're all answered; after a failure it drops the queued moves and the reload brings back the real order.
- **Dialogs** use `@angular/cdk/dialog`: Edit details (also opened by clicking the title or the cover, like Spotify), Invite collaborators and a delete confirmation. Menu and dialog styles live in `styles/_overlays.scss`, because the overlay renders outside every component.
- **Collaborators:** the owner's Invite button opens a dialog that finds people through search and adds or removes them (`app-collaborators-dialog`, loaded on first use). Collaborators see the playlist in Your Library ("Collaborative", from `GET /playlists?collaboratorIds=`), can add songs to it and reorder them, and remove the songs they added. The playlist page names them under the title.
- **Rules from the API:** new playlists are private and named "My Playlist #N"; names are required (100 characters max) and descriptions are limited to 300; a song can be in a playlist only once; only the owner edits, deletes or manages collaborators; the API doesn't say who added a song, so a collaborator learns they can only remove their own songs when they try another. "Add to queue" needs something playing, because the queue belongs to the playback session.
- **Cover photos:** Edit details takes a JPEG, PNG or WebP (up to 10 MB) and shows it at once. On Save `PlaylistEditor.changeCover` uploads it (`MediaApi`, `POST /media/images`), waits for the API's background job to publish the converted WebP, reads its size from that file (the upload endpoint doesn't return the metadata the cover endpoint needs) and links it (`PUT /playlists/{id}/cover`). Non-square photos are cropped to the square like Spotify.
- **Removing a cover photo:** "Remove photo" in Edit details calls `DELETE /playlists/{id}/cover`, which the API doesn't have yet (it answers 405, and the dialog says removing isn't available yet). Once the endpoint exists it works without changes here.

## Routes

| Path | Page |
| --- | --- |
| `/` | Home |
| `/search` | Browse all categories |
| `/search/:query` | Search results |
| `/playlist/:id` | Playlist / artist page |
| `/collection` | Your Library (signed in only) |
| `/lyrics` | Lyrics of the current song |
| `/signup`, `/login` | Sign up, log in and password reset (signed out only) |
| `/auth-success` | Google sign-in return page |

## Responsive behaviour

| Width | Layout |
| --- | --- |
| ≥ 1280px | Full desktop: library, main view, Now Playing / Queue panel, player bar |
| 1024–1279px | Right panel closed by default |
| 768–1023px | Library collapses to an icon rail, the header gets more compact |
| < 768px | Phone: bottom tab bar, floating mini player, shelves become swipeable |

## Testing

- **Unit tests** (`npm test`): pipes, stores and services, the auth session and interceptor against a mocked HTTP backend, guards, and component behaviour (cards, shelves, header, account menu, library, home, search, collection pages, every auth flow).
- The UI was also checked against the mockups with pixel diffs (0.03–0.17% difference per page at 1920×1080; the remaining pixels are intentional state differences). End-to-end interaction checks and an axe-core accessibility audit (0 violations) were run as well.
