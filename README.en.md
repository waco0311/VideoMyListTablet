# Video MyList Tablet

[日本語](README.md)

A "video my-list" tablet for VRChat worlds.
Players can save up to **5** favorite video URLs, and the list persists across sessions and instances (VRChat Persistence).
From the tablet, a saved video can be **played** or **queued** on the world's video player.

## Supported video players

| Player | Play | Enqueue | Title |
|---|---|---|---|
| VizVid | ✓ | ✓ | ✓ |
| iwaSync3 | ✓ | ✓ (when a Queuelist is linked) | – |
| YamaPlayer | ✓ | ✓ | ✓ |

Installed players are detected automatically. Adapters for players that are not installed are excluded from compilation, so they do not cause errors.

## Requirements

- VRChat SDK Worlds (with Persistence support)
- UdonSharp
- At least one of the supported video players

## Setup

1. Import the `.unitypackage` from Releases (or place this repository anywhere under `Assets/`)
2. Put a video player prefab in your scene
3. Run **Tools > Wacon > Video MyList > Create Tablet**
   - On the first run, it only creates the UdonSharp Program Assets and stops. Run it again after compilation finishes
4. Choose the settings in the window and press "作成" (Create)
   - **Video player**: pick one of the players found in the scene
   - **Appearance**:
     - Layout: landscape / portrait
     - Style: solid / outline (transparent card with a thin border)
     - Corner radius, border width and color
     - Colors: background, row, accent, delete button, text and input field
     - Presets: black/orange, white/orange, white outline/transparent

Two objects are created:

- `VideoMyList Tablet`: a pickup tablet with no physics, so it stays where you let go of it. It contains the player adapter
- `VideoMyList Data (PlayerObject)`: the saved data, with VRCPlayerObject and VRCEnablePersistence

> Do not make the Data object a child of the tablet.

## In-world usage

1. Grab the orange handle under the tablet
2. Paste a video URL. The title field is optional
3. Press **保存** (Save). The video goes into the first empty slot
4. Use the buttons on each row
   - **▶**: play now
   - **＋**: add to the queue (plays right away if the player is stopped)
   - **✕**: delete
   - **Tap the title**: edit (change the URL or title and press 更新 / Update; tap again to cancel)

### Automatic titles

If the title field is left empty, the title is fetched from the video page (`og:title` or `<title>`).

- The "Allow Untrusted URLs" setting must be on
- VRChat allows only one string download every 5 seconds, so titles for several saves are fetched one after another
- Short links such as `youtu.be/...` redirect, so their titles cannot be fetched. Use the `www.youtube.com/watch?v=...` form or type the title yourself
- If no title can be fetched, the video ID or URL is shown instead

## Notes

- The list holds 5 entries. When it is full, delete one before adding another
- The data is synced as a PlayerObject, so other clients technically receive the URLs. The UI only shows your own list
- Playback follows each video player's own rules (lock, permissions, supported URLs)
- Intended for PC

## Adding another player

1. Create an adapter that inherits `VideoMyListPlayerAdapter` and implements `_PlayNow` and `_Enqueue`
2. Wrap the whole file in `#if WACON_MYLIST_XXX`
3. Add one entry to `All` in `Editor/VideoMyListPlayers.cs` (player type name, define symbol, adapter type name, reference field name)

## License

MIT License. See `LICENSE`.
