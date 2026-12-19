using System;
using System.Globalization;
using FluffyClimbers.Economy;
using UnityEngine;
using UnityEngine.UI;

namespace FluffyClimbers.Gameplay
{
    /// <summary>
    /// The Play screen (mandatory Google Play Games sign-in, owner 2026-12-17) and the "choose your save" popup, built in code (docs/35). Pure view: callers pass the actions.
    /// Layout is anchored top (logo) and bottom (Play, the Terms and Privacy line) in canvas units, sized for the 3:4 notched worst case and 130 percent text (CUX-3/5).
    /// </summary>
    public static class LoginScreen
    {
        public const string RootName = "Overlay";        // the layout audit treats a root named Overlay or Popup as modal
        public const string ConflictRootName = "Popup";
        public const string PlayName = "PlayButton", PlayLabel = "Play";
        public const string TermsName = "TermsLink", PrivacyName = "PrivacyLink";
        public const string AgreeText = "By playing you agree to the";
        public const string TermsLabel = "Terms", AndText = "and", PrivacyLabel = "Privacy Policy";

        const float ButtonW = 840f, PlayH = 170f, Gap = 24f;

        /// <summary>Handles to the parts a caller updates after the screen is built.</summary>
        public sealed class LoginView
        {
            public RectTransform Root;
            public Button Play, Terms, Privacy;
            public RectTransform AgreeBox;
            public Text Status;
        }

        /// <summary>Full-screen Play screen: meadow, logo, status line, the Play button and under it "By playing you agree to the Terms and Privacy Policy" with the two links.</summary>
        public static LoginView BuildLogin(Transform canvas, ArtCatalog art, Action onPlay)
        {
            var view = new LoginView();
            RectTransform root = UiKit.Rect(canvas, RootName);
            UiKit.Stretch(root);
            view.Root = root;
            AddMeadow(root, MeadowSprite(art, GameSession.Progress));   // the same painted meadow as the home screen (owner 2026-11-12)
            var block = root.gameObject.AddComponent<Image>();   // nothing under the Play screen can be tapped
            block.color = new Color(0f, 0f, 0f, 0f);
            RectTransform safe = UiKit.SafeArea(root);

            AddHomeLogo(safe);   // same rect as on Home; no hero on the Play screen

            // bottom stack, from the bottom: the agreement box (text over the two link buttons), Play, status
            float y = 20f;
            const float boxW = 880f, pad = 12f, andW = 90f;
            const int font = 36;
            float space = Mathf.Ceil(UiKit.MinSpacingPx);
            float linkH = Mathf.Max(UiKit.MinTouchRef, 110f);
            float textH = UiText.LinesH(font, 1);
            const float rowGap = 16f;   // the drawn glyphs are taller than LinesH at 130 percent text: the line and the link row need air between them
            float boxH = pad + textH + rowGap + linkH + pad;
            RectTransform box = UiKit.Rect(safe, "AgreeBox");   // cream backing: the line must stay readable on the painted meadow
            Theme.CardBacking(box);
            UiKit.Place(box, new Vector2(0.5f, 0f), new Vector2(0f, y), new Vector2(boxW, boxH));
            view.AgreeBox = box;
            Text agree = UiKit.AddText(box, "Agree", AgreeText, font, Theme.Ink, TextAnchor.MiddleCenter);
            DisableOutline(agree);
            UiKit.Place((RectTransform)agree.transform, new Vector2(0.5f, 1f), new Vector2(0f, -pad), new Vector2(boxW - 2f * pad, textH));
            float rest = boxW - 2f * pad - andW - 2f * space;
            float termsW = Mathf.Floor(rest * 0.4f), privacyW = rest - termsW;
            view.Terms = AddLink(box, TermsName, TermsLabel, new Vector2(termsW, linkH), LegalLinks.OpenTerms);
            UiKit.Place((RectTransform)view.Terms.transform, new Vector2(0f, 0f), new Vector2(pad, pad), new Vector2(termsW, linkH));
            view.Terms.GetComponent<A11yLabel>().Text = LegalLinks.TermsA11y;
            Text and = UiKit.AddText(box, "And", AndText, font, Theme.Ink, TextAnchor.MiddleCenter);
            DisableOutline(and);
            UiKit.Place((RectTransform)and.transform, new Vector2(0f, 0f), new Vector2(pad + termsW + space, pad + (linkH - textH) * 0.5f), new Vector2(andW, textH));
            view.Privacy = AddLink(box, PrivacyName, PrivacyLabel, new Vector2(privacyW, linkH), LegalLinks.OpenPrivacy);
            UiKit.Place((RectTransform)view.Privacy.transform, new Vector2(1f, 0f), new Vector2(-pad, pad), new Vector2(privacyW, linkH));
            view.Privacy.GetComponent<A11yLabel>().Text = LegalLinks.PrivacyA11y;
            y += boxH + Gap;

            float playH = Mathf.Max(PlayH, UiKit.MinTouchRef);
            view.Play = UiKit.AddButton(safe, PlayName, PlayLabel, ToyKit.Button(1), Color.white, new Vector2(ButtonW, playH), onPlay, 64);
            UiKit.Place((RectTransform)view.Play.transform, new Vector2(0.5f, 0f), new Vector2(0f, y), new Vector2(ButtonW, playH));
            AddPlayIcon(view.Play, playH);
            y += playH + Gap;

            view.Status = UiKit.AddText(safe, "Status", "", 38, Color.white, TextAnchor.MiddleCenter);   // white with the default outline: readable on the meadow
            UiKit.Place((RectTransform)view.Status.transform, new Vector2(0.5f, 0f), new Vector2(0f, y), new Vector2(ButtonW, UiText.LinesH(38, 2)));
            return view;
        }

        /// <summary>The green play icon at the left of the big Play button (owner 2026-12-19); the word stays, centred in the space right of the icon. No sprite: the plain word button as before.</summary>
        static void AddPlayIcon(Button play, float h)
        {
            Sprite icon = ToyKit.Get("icon_play");
            if (icon == null) return;
            float s = h * 0.62f, left = h * 0.3f;
            Image ic = UiKit.AddImage(play.transform, "PlayIcon", icon, Color.white);
            ic.raycastTarget = false;
            ic.preserveAspect = true;
            UiKit.Place(ic.rectTransform, new Vector2(0f, 0.5f), new Vector2(left, 0f), new Vector2(s, s));
            ic.rectTransform.pivot = new Vector2(0f, 0.5f);
            Text t = play.GetComponentInChildren<Text>();
            if (t != null) ((RectTransform)t.transform).offsetMin = new Vector2(left + s, 0f);   // the word centres in the rest of the button
        }

        static readonly Color LinkInk = new Color(0.07f, 0.30f, 0.68f, 1f);

        /// <summary>A text link: blue underlined words with no plate. The invisible tap area keeps the full touch size (CUX-4).</summary>
        static Button AddLink(Transform parent, string name, string label, Vector2 size, Action onClick)
        {
            Button b = UiKit.AddButton(parent, name, label, UiKit.PillSprite, Color.white, size, onClick, 38);
            b.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0f);
            Text t = b.GetComponentInChildren<Text>();
            if (t != null)
            {
                DisableOutline(t);
                t.color = LinkInk;
                Image line = UiKit.AddImage(t.transform, "Underline", null, LinkInk);
                line.raycastTarget = false;
                float w = Mathf.Min(t.preferredWidth, size.x - 16f);
                UiKit.Place(line.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -UiText.LinesH(38, 1) * 0.42f), new Vector2(w, 4f));
                line.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            }
            return b;
        }

        /// <summary>
        /// Puts the screen into or out of "a sign-in is running". While waiting Play cannot be tapped; a silent sign-in also hides Play and the agreement line (the player is not asked
        /// for anything yet). Out of waiting everything is back and <paramref name="text"/> says why the game did not open.
        /// </summary>
        public static void SetWaiting(LoginView view, bool waiting, bool silent, string text)
        {
            if (view == null || view.Root == null) return;
            bool show = !(waiting && silent);
            view.Play.gameObject.SetActive(show);
            view.Play.interactable = !waiting;
            view.AgreeBox.gameObject.SetActive(show);
            UiKit.SetText(view.Status, text ?? "");
        }

        // ---------------- shared look of Home and Login (owner 2026-11-12) ----------------

        /// <summary>Logo size, reference px. Login and Home use exactly this size and <see cref="LogoAnchorY"/> so the banner never jumps between the two screens.</summary>
        public static readonly Vector2 LogoSize = new Vector2(860f, 352f);
        /// <summary>Vertical anchor of the logo centre inside the safe area (0 bottom, 1 top): slightly above the screen centre, clear of the bottom button stack at 3:4.</summary>
        public const float LogoAnchorY = 0.62f;

        /// <summary>The painted meadow of the latest unlocked region (the Home background); null when there is no art, the caller then gets the dark fallback.</summary>
        public static Sprite MeadowSprite(ArtCatalog art, ProgressService progress)
        {
            if (art == null) return null;
            int latest = progress != null ? Mathf.Clamp(progress.HighestUnlockedRegionIndex(), 1, Mathf.Max(1, GameSession.PlayableRegions)) : 1;
            RegionArt meadow = art.ForRegion(latest) ?? art.ForRegion(1);
            return meadow != null ? meadow.BgFar : null;
        }

        /// <summary>Full-screen cover-fit background (first sibling of <paramref name="root"/>), named "Bg" like on Home.</summary>
        public static Image AddMeadow(RectTransform root, Sprite sprite)
        {
            return UiKit.AddCoverBackground(root, "Bg", sprite, new Color(0.08f, 0.09f, 0.16f, 1f));
        }

        /// <summary>The title banner (logo art with the small Momo on it) at the shared position and size; parent must be a safe-area rect. Falls back to a text title without art.</summary>
        public static RectTransform AddHomeLogo(Transform safeParent)
        {
            Sprite logo = ToyKit.Get("logo");
            if (logo != null)
            {
                Image lg = UiKit.AddImage(safeParent, "Logo", logo, Color.white);
                UiKit.Place(lg.rectTransform, new Vector2(0.5f, LogoAnchorY), Vector2.zero, LogoSize);
                lg.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                lg.raycastTarget = false;
                return lg.rectTransform;
            }
            Text title = UiKit.AddText(safeParent, "Logo", "FLUFFY CLIMBERS\nTOWER JUMP", 90, Color.white, TextAnchor.MiddleCenter, true);
            UiKit.Place((RectTransform)title.transform, new Vector2(0.5f, LogoAnchorY), Vector2.zero, LogoSize);
            ((RectTransform)title.transform).pivot = new Vector2(0.5f, 0.5f);
            return (RectTransform)title.transform;
        }

        // ---------------- choose your save ----------------

        /// <summary>The summary as the card shows it: four short lines (levels, gems, coins, heroes and date) (none can wrap at 130 percent text).</summary>
        public static string SummaryText(SaveSummary s)
        {
            return UiNumber.Full(s.LevelsCleared) + (s.LevelsCleared == 1 ? " level cleared" : " levels cleared") + "\n"
                 + "Gems: " + UiNumber.Full(s.Gems) + "\n"
                 + "Coins: " + UiNumber.Full(s.Coins) + "\n"
                 + UiNumber.Full(s.HeroCopies) + (s.HeroCopies == 1 ? " hero, " : " heroes, ") + SaveSync.LastPlayedShort(s);
        }

        /// <summary>Height a block of text needs: lines times the scaled font size times a generous line factor (measured: Unity's line is about 1.4 times the font size).</summary>
        static float Lh(int font, int lines)
        {
            return UiText.LinesH(font, lines);
        }

        /// <summary>A modal popup with two cards (this device, Google account), each with its summary and its own button. Every height comes from the text size, so it holds at 130 percent.</summary>
        public static RectTransform BuildConflict(Transform canvas, SaveSummary device, SaveSummary google, string googleName, Action keepDevice, Action useGoogle)
        {
            RectTransform root = UiKit.Rect(canvas, ConflictRootName);
            UiKit.Stretch(root);
            var dim = root.gameObject.AddComponent<Image>();
            dim.color = new Color(0.02f, 0.05f, 0.14f, 0.82f);
            RectTransform safe = UiKit.SafeArea(root);

            const float W = 880f, Sp = 16f, Pad = 16f, BtnH = 130f;
            const int HeadFont = 44, TitleFont = 44, BodyFont = 36;
            float headH = Lh(HeadFont, 3) + 8f;
            float choiceH = Mathf.Max(BtnH, UiKit.MinTouchRef);   // the round icon button of a card; its word sits in the strip under it
            float cardH = Pad + Lh(TitleFont, 1) + Lh(BodyFont, 4) + Pad + choiceH + ToyKit.PopupCaptionH + Pad;
            RectTransform block = UiKit.Rect(safe, "Block");
            block.anchorMin = block.anchorMax = new Vector2(0.5f, 0.5f);
            block.pivot = new Vector2(0.5f, 0.5f);
            block.sizeDelta = new Vector2(W, headH + Sp + cardH + Sp + cardH);
            block.anchoredPosition = Vector2.zero;

            Text head = UiKit.AddText(block, "Header", "Which save do you want to keep? The other one is replaced.", HeadFont, Color.white, TextAnchor.MiddleCenter, true);
            UiKit.Place((RectTransform)head.transform, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(W, headH));

            float top = headH + Sp;
            BuildCard(block, "DeviceCard", "This device", device, "Keep this device", top, W, cardH, TitleFont, BodyFont, BtnH, Pad, 0, keepDevice);
            top += cardH + Sp;
            BuildCard(block, "GoogleCard", "Google account", google, "Use Google save", top, W, cardH, TitleFont, BodyFont, BtnH, Pad, 1, useGoogle);
            top += cardH + Sp;
            return root;
        }

        static void BuildCard(RectTransform block, string name, string title, SaveSummary s, string buttonLabel, float top, float w, float h, int titleFont, int bodyFont, float btnH, float pad, int role, Action onPick)
        {
            RectTransform card = UiKit.Rect(block, name);
            card.anchorMin = card.anchorMax = new Vector2(0.5f, 1f);
            card.pivot = new Vector2(0.5f, 1f);
            card.sizeDelta = new Vector2(w, h);
            card.anchoredPosition = new Vector2(0f, -top);
            Theme.CardBacking(card);

            float titleH = Lh(titleFont, 1), bodyH = Lh(bodyFont, 4);
            Text t = UiKit.AddText(card, "Title", title, titleFont, Theme.Ink, TextAnchor.MiddleCenter, true);
            DisableOutline(t);
            UiKit.Place((RectTransform)t.transform, new Vector2(0.5f, 1f), new Vector2(0f, -pad), new Vector2(w - 60f, titleH));

            Text body = UiKit.AddText(card, "Summary", SummaryText(s), bodyFont, Theme.Ink, TextAnchor.UpperCenter);
            DisableOutline(body);
            UiKit.Place((RectTransform)body.transform, new Vector2(0.5f, 1f), new Vector2(0f, -(pad + titleH)), new Vector2(w - 60f, bodyH));

            // Owner 2026-12-19: the two choices are icons with ONE short word under them (phone = this device, cloud = Google save); the button keeps its old name for the tests.
            Sprite icon = role == 1 ? ToyKit.Get("icon_cloud") : ToyKit.Get("icon_phone");
            string word = role == 1 ? "Google save" : "This device";
            PopupIconKit.Add(card, buttonLabel, word, buttonLabel, icon, role == 1 ? 1 : 0, pad + ToyKit.PopupCaptionH, onPick, 0f, Mathf.Max(btnH, UiKit.MinTouchRef), w - 120f);
        }

        static string Shorten(string s, int max)
        {
            return s.Length <= max ? s : s.Substring(0, max - 1) + "...";
        }

        static void DisableOutline(Text t)
        {
            UiText.Plain(t);
        }
    }
}
