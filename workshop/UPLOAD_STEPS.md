# Updating Colony Golf on the Steam Workshop

Colony Golf is already on the Workshop as item [3851581486](https://steamcommunity.com/sharedfiles/filedetails/?id=3851581486). Later releases are updates to that same item, not a new one.

You upload from RimWorld itself. Nothing is uploaded until you click Upload in the game.

## 1. Get the folder ready

1. Copy the `ColonyGolf` folder from this repository (or from a release zip) into RimWorld's `Mods` folder. In Steam: right-click **RimWorld** > **Manage** > **Browse local files**, then open **Mods**.
2. If an older `ColonyGolf` folder is already there, replace its contents, but **keep** `Mods/ColonyGolf/About/PublishedFileId.txt`. That file is how RimWorld updates the existing Workshop item instead of creating a new one. This repository already includes it (`ColonyGolf/About/PublishedFileId.txt`, currently `3851581486`). If a local copy already has that file, leave it in place.
3. You should have `...\RimWorld\Mods\ColonyGolf\About\About.xml` and `...\RimWorld\Mods\ColonyGolf\About\PublishedFileId.txt`.

## 2. Turn on Development mode and upload

1. Start RimWorld. Open **Options** > **General** and turn on **Development mode**.
2. Go to **Mods**, make sure **Colony Golf** is enabled, and click **Save and apply** if you just turned it on. Confirm the game restarts without red errors.
3. In the **Mods** menu, select **Colony Golf** and click **Upload** (it only shows with Development mode on).
4. Check the preview image, name and tags. Click **Upload** and wait. When it finishes, RimWorld offers to open the Workshop page.
5. Add a short change note when the upload window asks for one.

## 3. Workshop description

Steam caps descriptions at 8,000 characters. Paste the text from `workshop/description_steam.txt` into the Workshop page's **Description** box in Steam (or the Steam app), not into RimWorld's in-game uploader. That file is already trimmed to fit.

## 4. Keep PublishedFileId.txt

After every successful upload, leave `About/PublishedFileId.txt` in the mod folder and in this repository. Do not delete it, and do not upload a copy of the mod that is missing it, or Steam may create a second Workshop item.

## If something goes wrong

- **No Upload button:** Development mode isn't on, or Steam isn't running.
- **A new Workshop item appeared instead of an update:** `PublishedFileId.txt` was missing. Stop, restore the file with `3851581486`, and upload again from a folder that includes it.
- **Description wouldn't paste:** it may be over Steam's 8,000 character limit. Use `workshop/description_steam.txt` from this repository.
- **Red errors on start:** check the log (Options > Open log, or the red error button).
