# Approval packet: eight new pop-up icons (popup button redesign, owner 2026-12-19)

Status: PENDING OWNER APPROVAL. Nothing generated, no credits spent. Only free read-only tools were used (`openart_account_get`, `openart_model_list`, `openart_model_cost`, `openart_model_form_get`).

## 1. Purpose
Owner decisions of 2026-12-19 (asked one by one): pop-up buttons that are plain text become sleek icon buttons. Eight icons do not exist yet and the owner chose to WAIT for OpenArt art (no code-drawn stand-ins):
| Icon file (Assets/Resources/Art/Ui) | Used for |
|---|---|
| icon_exit | "Exit game?" (Exit), "Update needed" (Close game) |
| icon_update | "Update needed" (Update) |
| icon_cloud | Settings "Save Progress" (with Saved tick / failed mark states), "Choose your save" (Use Google save) |
| icon_phone | "Choose your save" (Keep this device) |
| icon_shield | Settings Privacy and Privacy choices |
| icon_terms | Settings Terms of use |
| icon_signin | Leaderboard card "Sign in" |
| icon_merge | Merge button (replaces the plus-sign placeholder) |
Until the art is approved and installed, the game keeps today's text buttons (the code falls back to the text when an icon file is missing).

## 2. MCP and tool
OpenArt MCP (connector `73f004bd-92f2-4e13-8abf-f0c13bc6ba8f`), tool `openart_generate_image`, 2 calls (one sheet of four icons each), 1 image per call.

## 3. Model and mode
`byte-plus-seedream-5-lite` (Seedream 5 Lite), mode image2image. Params per call: resolution 2K, aspectRatio 16:9, imageCount 1, autoEnhancePrompt false. Reference (visualReferences), same for both calls: the owner-locked style bible, resource `vVnbzqvg1L5uSFCKydUE` (the same reference as the approved Gameplay icon batch, packet BL6). No other reference, no upload.

## 4. Full prompts, word for word
STYLE LOCK (first sentence of both): "Match the art style of the reference image exactly (outline weight, glossy shading, colour saturation), but draw only the new subjects described here, not the reference's layout or objects."
COMMON BODY: " A horizontal sprite sheet of four separate game-UI icons in one row on a flat solid #808080 background, equally spaced with clear empty grey gaps between them, nothing overlapping, all four exactly the same size, centred vertically, together filling about 90 percent of the image width. Each icon is a single chunky glossy sticker-style symbol with no badge and no frame, a thick dark navy outline, saturated gradient colors, glossy sparkle accents, top-left light, clean vector-like edges, readable at a small size, no text, no letters, no numbers."
SHEET 1 sentence: " From left to right: icon 1, Exit: an open wooden door seen straight on with a bright green arrow pointing out through the doorway, warm brown door with a cream frame. Icon 2, Update: a bold sky-blue downward arrow landing in an open white tray, with two small sparkles. Icon 3, Cloud: a fluffy white and pale blue cloud with a small bright green tick on it. Icon 4, Phone: a rounded modern smartphone seen straight on, with a blank sky-blue screen and one small gold star on the screen."
SHEET 2 sentence: " From left to right: icon 1, Privacy: a glossy royal-blue shield with a white padlock in the centre. Icon 2, Terms: a cream paper document with a folded corner, three plain blue bars for text lines (no readable letters) and a small gold ribbon seal at the bottom. Icon 3, Sign in: a glossy golden key with a round head and two teeth, with one tiny green sparkle. Icon 4, Merge: two glossy round orbs, one pink and one blue, overlapping and joining into one larger glowing golden orb, with small sparkles."
COMMON END: " Thick consistent dark navy outline, solid flat #808080 mid-grey background outside the icons, nothing else in the image."
Each prompt = STYLE LOCK + COMMON BODY + sheet sentence + COMMON END. No competitor game names, no brand logos (the sign-in icon is a generic key, not a Google logo).

## 5. Cost (free quote, `openart_model_cost`, config byte-plus-seedream-5-lite, image2image, 2K, 16:9, imageCount 1)
- 15 credits per job. 2 jobs = **30 credits**.
- Balance now (`openart_account_get`, Plus plan): **350**. Balance after: **320**.
- Other settings cost differently; this quote is for the config above only, the price is finalized at generation time.

## 6. Output handling
1. Both sheets are shown to you and saved under `Art/_candidates/popup_icons/` (outside Assets, not in the build).
2. Grey #808080 keyed out, sliced at the grey gaps into 8 square sprites, checked with `Tools/art_pipeline/qa_art.py` (CUX-9: no grey halos, clean edges, readable at about 96 px), 256 px, installed as `Assets/Resources/Art/Ui/icon_<name>.png` (Sprite).
3. The popup changes are then built with the icons and checked in screenshots at 9:16 and 9:21 and by the CriticalUX layout tests.
4. An icon that fails QA is not installed. A redo of one sheet is a NEW ask (15 credits).

## 7. Alternatives
- Safer: 2 tries per sheet (4 jobs, 60 credits, balance after 290): a second pick per icon if the first fails QA (image models often botch small details such as the tick or the padlock).
- Cheaper: 1 sheet of all eight icons (2x4), 15 credits, balance after 335; icons come out smaller and more likely to merge or distort.
- Free: keep the text buttons for these eight places, or draw simple glyphs in code (the owner chose to wait for OpenArt instead).

---
# RESULT (2026-12-19)
- Owner approved the safer batch: 4 jobs (2 tries per sheet), 60 credits, project Personal Project, model Seedream 5 Lite (byte-plus-seedream-5-lite), reference = style bible. Balance before 350, after 290 (expected, per the quote).
- History ids: sheet 1 try 1 Gxn9PWjMSQ7q1UbZ9ENW, try 2 9Dmf0cUbAyrKJxcCyFWm; sheet 2 try 1 nAoTt897wsbbuynGXXGQ, try 2 86e3ICL3Vs8CgD2fOSBN. All four completed; files in `Art/_candidates/popup_icons/`.
- Owner picks: sheet 1 try 2 (exit door, update arrow in a tray, cloud with tick, phone), sheet 2 try 1 (shield with padlock, terms document with seal, golden key, merge orbs).
- Sliced and keyed with `Tools/art_pipeline/slice_popup_icons.py` (256 px, soft alpha edge), installed as `Assets/Resources/Art/Ui/icon_exit|update|cloud|phone|shield|terms|signin|merge.png`. Checked on white and on dark blue (preview.png in `Art/_candidates/popup_icons/processed/`): clean edges; the sticker rim is a thin pale outline in the art, not a key-colour halo.
