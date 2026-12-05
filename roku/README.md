# Faded Streamz for Roku

A Roku version of Faded Streamz, written in BrightScript and SceneGraph (Roku apps can't run .NET or libVLC,
so this is a separate app; the parsing logic is ported from `src/FadedStreamz.Core`).

**Status: first scaffold, not yet run on a Roku.** It compiles and lints clean, and the playlist / Xtream code
passes its tests off-device, but the screens and playback still need trying on a real device.

## What it does so far

- **Setup**: an Xtream Codes login (server, username, password) or an M3U playlist URL. A playlist URL like
  `…/get.php?username=…&password=…` is recognised and loaded through the account's API instead.
- **Browse**: categories on the left (All channels, Favorites, each playlist group, with counts; ⚙ Settings at
  the end), channels with logos on the right. **◀ ▶** switch lists, **OK** plays, **✱** adds or removes a favorite.
- **Play**: full-screen Roku video player. **▲ ▼** change channel within the category, **Back** returns to the list.
- Settings and favorites are kept in the Roku registry.

Not yet: TV guide, Movies and Series (VOD entries in an M3U are skipped for now), search.
Not possible on Roku: DVR recording (apps can't write video to storage) and local playlist files (URLs only).

## Things that work differently from the desktop app

- **Live streams are played as HLS.** Roku can't play the continuous MPEG-TS streams Xtream panels send by
  default, so Xtream channels use `…/live/user/pass/<id>.m3u8`, and M3U entries at `…/live/….ts` are rewritten to
  `.m3u8` (Xtream panels serve both). Other `.ts` streams may not play.
- **Big playlists.** Roku devices have little memory. An Xtream login uses the API (`get_live_streams`), which is
  much smaller than the full M3U. A very large plain M3U (tens of thousands of entries) may be slow or fail.
- **Settings aren't encrypted.** The registry is private to the app, but Roku has nothing like Windows DPAPI.

## Run it on your Roku

1. Turn on developer mode: on the remote press **Home ×3, Up ×2, Right, Left, Right, Left, Right**, accept the
   agreement and set a password. Note the IP address it shows.
2. Install the tooling (Node.js 18 or later): `cd roku` then `npm install`.
3. Either
   - `npm run package`, open `http://<roku-ip>` in a browser, sign in as `rokudev` with your password, and upload
     `out/faded-streamz.zip`; or
   - `npx bsc --deploy --host <roku-ip> --password <password>` to build and install in one step.
4. To see logs and errors while it runs: `telnet <roku-ip> 8085` (or use the BrightScript Language extension for
   VS Code, which also gives breakpoints).

To try it without a provider, serve the sample playlist from your PC (it lists public HLS test streams):
`python -m http.server 8000 --directory samples`, then choose **M3U playlist URL** and enter
`http://<pc-ip>:8000/test-streams.m3u`. (The desktop app's `mock-xtream.py` only has movies and series, which the
Roku version doesn't show yet.)

## Develop

| Command | Does |
|---|---|
| `npm run lint` | Compile-checks every file (BrighterScript) and lints it (bslint) |
| `npm test` | Runs `tests/ParserTests.brs` off-device in the brs interpreter (M3U, Xtream URLs and responses) |
| `npm run package` | Builds `out/faded-streamz.zip` for sideloading |

## Layout

| Path | Contents |
|---|---|
| `manifest` | App title, version, icons, splash screen |
| `source/main.brs` | Entry point: creates the screen and `MainScene` |
| `components/MainScene` | Switches between setup, browsing and the player; loading overlay, channel banner, messages |
| `components/SetupScreen` | Xtream login / M3U URL form with the on-screen keyboard |
| `components/BrowseScreen`, `ChannelListItem` | Categories and channel list |
| `components/tasks/LoadSourceTask` | Downloads and parses on a background thread, builds the category tree |
| `components/lib/` | Shared code: `M3uParser`, `Xtream`, `SourceLoader`, `Catalog`, `Http`, `Settings`, `Util` |
| `tests/` | Off-device tests for `components/lib` |
| `images/` | Icons and splash screens, made from the desktop app's icon |

## Next steps

1. Try it on a device and fix what turns up: the screens, remote keys during playback, very large playlists.
2. TV guide: Xtream's per-channel `get_short_epg` for "now / next", then a grid with Roku's `TimeGrid` component.
3. Movies and Series: Xtream VOD API (`get_vod_streams`, `get_series_info`) in poster rows, with resume.
4. Search with the on-screen keyboard.
